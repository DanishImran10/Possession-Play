using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class GridController : NetworkBehaviour
{
    [SerializeField] private HexGridView _hexGridView;

    private PuzzleGenerator _puzzleGenerator;
    private HexGridData _gridData;

    public void Initialize(PuzzleGenerator puzzleGenerator, MoviePuzzleConfigs moviePuzzleConfigs, HexGridConfigs hexGridConfigs, 
        HexTileViewConfigs hexTileViewConfigs)
    {
        if (IsServer)
            _puzzleGenerator = puzzleGenerator;

        HexUtilities.Initialize(hexGridConfigs, moviePuzzleConfigs);
        _gridData = new HexGridData();

        if (IsClient)
            _hexGridView.Initialize(hexTileViewConfigs);
    }

    public void LoadGame(Turn currentPlayer)
    {
        if (IsServer)
        {
            MoviePuzzleData[] puzzleData = _puzzleGenerator.GeneratePuzzleData();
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

    public bool TrySelectingTile(Vector3 pos, Turn currentPlayer)
    {
        int index = HexUtilities.GetHexArrayIndex(pos, out bool isValidInput);
        if (!isValidInput)
            return false;

        bool canSelect = _gridData.TrySelectHex(index, out List<int> changedHexes);
        if (!canSelect)
            return false;

        _hexGridView.RefreshGridView(changedHexes, currentPlayer);
        return true;
    }

    public HexData GetSelectedHex() => _gridData.GetSelectedHex();

    public void ClaimHexes(MovieData movieData, Turn currentPlayer)
    {
        List<int> successfulClaims = new();
        HexData selectedHex = _gridData.GetSelectedHex();
        if (selectedHex == null)
            return;

        if (_gridData.CanClaimHex(selectedHex, movieData, currentPlayer))
        {
            successfulClaims.Add(selectedHex.hexIndex);
            foreach (var hex in selectedHex.NeighborHexes)
            {
                if (_gridData.CanClaimHex(hex, movieData, currentPlayer))
                    successfulClaims.Add(hex.hexIndex);
            }
            _gridData.ClaimHexes(successfulClaims, currentPlayer);
            _hexGridView.RefreshGridView(successfulClaims, currentPlayer);
        }
    }

    public void UnselectCurrentHex(Turn currentPlayer)
    {
        int unselectedHexIndex = _gridData.UnselectCurrentHex();
        if (unselectedHexIndex != - 1)
            _hexGridView.RefreshGridView(new List<int>(){ unselectedHexIndex }, currentPlayer);
    }

    public int GetPlayerScore(Turn player) => _gridData.GetPlayerScore(player);
}
