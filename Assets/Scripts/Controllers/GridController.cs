using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class GridController : NetworkBehaviour
{
    [SerializeField] private HexGridView _hexGridView;

    private PuzzleGenerator _puzzleGenerator;
    private HexGridData _gridData;
    private int _currentlySelectedHexIndex = -1;


    public void Initialize(PuzzleGenerator puzzleGenerator, PosterCache posterCache, MoviePuzzleConfigs moviePuzzleConfigs, 
        HexGridConfigs hexGridConfigs, HexTileViewConfigs hexTileViewConfigs, MovieDataConfigs movieDataConfigs)
    {
        if (IsServer)
            _puzzleGenerator = puzzleGenerator;

        int gridSize = moviePuzzleConfigs.GetGridSize();

        HexUtilities.Initialize(hexGridConfigs, moviePuzzleConfigs);
        _gridData = new HexGridData(gridSize);

        if (IsClient)
        {
            SpriteResolver.Initialize(movieDataConfigs);
            _hexGridView.Initialize(hexTileViewConfigs, posterCache, gridSize);
        }
    }

    public void LoadGame(Turn currentPlayer)
    {
        if (IsServer)
        {
            Debug.Log("All clients are ready. Generating puzzle...");
            MoviePuzzleData[] puzzleData = _puzzleGenerator.GeneratePuzzleData();
            Debug.Log("Puzzle generated. Sending it to clients.");
            StorePuzzleDataRpc(puzzleData);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void StorePuzzleDataRpc(MoviePuzzleData[] puzzleData)
    {
        HexData[] hexData = _gridData.GenerateHexData(puzzleData);

        if (IsClient)
            _hexGridView.GenerateHexTiles(hexData);
    }


    private NetworkHexData[] GenerateNetworkHexData(List<HexData> changedHexes)
    {
        NetworkHexData[] networkHexDataArray = new NetworkHexData[changedHexes.Count];
        for (int i = 0; i < networkHexDataArray.Length; i++)
            networkHexDataArray[i] = new NetworkHexData(changedHexes[i]);
        return networkHexDataArray;
    }


    public bool TrySelectingTile(Vector3 position, Turn currentPlayer)
    {
        int index = HexUtilities.GetHexArrayIndex(position, out bool isValidInput);
        if (!isValidInput)
            return false;

        HexData selectedHex = _gridData.GetHex(index);
        if (selectedHex == null || selectedHex.hexOwner != HexOwner.Neutral)
            return false;

        UnselectCurrentTile(currentPlayer);

        _currentlySelectedHexIndex = index;
        _hexGridView.RefreshSelectState(selectedHex, true, currentPlayer);
        return true;
    }

    public void UnselectCurrentTile(Turn currentPlayer)
    {
        if (_currentlySelectedHexIndex == -1)
            return;

        int previouslySelectedHexIndex = _currentlySelectedHexIndex;
        _currentlySelectedHexIndex = -1;
        
        _hexGridView.RefreshSelectState(_gridData.GetHex(previouslySelectedHexIndex), false, currentPlayer);
    }


    public void ClaimHexes(int selectedHexIndex, MovieData movieData, Turn currentPlayer, Action<bool> onComplete)
    {
        HexData selectedHex = _gridData.GetHex(selectedHexIndex);

        if (selectedHex == null || selectedHex.hexOwner != HexOwner.Neutral)    //Server validation
            return;

        List<HexData> successfulClaims = new();
        NetworkHexData[] networkHexDataArray = null;
        if (_gridData.CanClaimHex(selectedHex, movieData, currentPlayer))
        {
            successfulClaims.Add(selectedHex);
            foreach (var hex in selectedHex.NeighborHexes)
            {
                if (_gridData.CanClaimHex(hex, movieData, currentPlayer))
                    successfulClaims.Add(hex);
            }
            _gridData.ClaimHexes(successfulClaims, currentPlayer);

            networkHexDataArray = GenerateNetworkHexData(successfulClaims);
            ClaimHexesClientRpc(networkHexDataArray, currentPlayer, new NetworkMovieData(movieData));
        }
        else
        {
            OnClaimFailClientRpc(selectedHexIndex);
        }

        onComplete.Invoke(successfulClaims.Count != 0);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ClaimHexesClientRpc(NetworkHexData[] networkHexDataArray, Turn currentPlayer, NetworkMovieData networkMovieData)
    {
        List<int> changedHexes = _gridData.UpdateHexDataModel(networkHexDataArray);
        _hexGridView.OnTilesClaimSuccess(changedHexes, currentPlayer, new MovieData(networkMovieData));
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void OnClaimFailClientRpc(int selectedHexIndex)
    {
        _hexGridView.OnTileClaimFailed(selectedHexIndex);
    }


    public HexData GetSelectedHex() => _gridData.GetHex(_currentlySelectedHexIndex);
    public int GetPlayerScore(Turn player) => _gridData.GetPlayerScore(player);


    public void Cleanup()
    {
        if (IsClient)
            _hexGridView.Cleanup();
    }
}
