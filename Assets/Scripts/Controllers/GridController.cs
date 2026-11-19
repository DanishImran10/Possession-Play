using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class GridController : NetworkBehaviour
{
    [SerializeField] private HexGridView _hexGridView;

    private GameController _gameController;
    private PuzzleGenerator _puzzleGenerator;
    private HexGridData _gridData;

    public void Initialize(GameController gameController, PuzzleGenerator puzzleGenerator, MoviePuzzleConfigs moviePuzzleConfigs, 
        HexGridConfigs hexGridConfigs, HexTileViewConfigs hexTileViewConfigs)
    {
        _gameController = gameController;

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


    private NetworkHexData[] GenerateNetworkHexData(List<HexData> changedHexes)
    {
        NetworkHexData[] networkHexDataArray = new NetworkHexData[changedHexes.Count];
        for (int i = 0; i < networkHexDataArray.Length; i++)
            networkHexDataArray[i] = new NetworkHexData(changedHexes[i]);
        return networkHexDataArray;
    }


    public void TrySelectingTile(Vector3 pos)
    {
        int index = HexUtilities.GetHexArrayIndex(pos, out bool isValidInput);
        if (!isValidInput)
            return;

        SelectTileServerRpc(index);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SelectTileServerRpc(int index, RpcParams rpcParams = default)
    {
        if (!_gameController.IsPlayerTurn(rpcParams.Receive.SenderClientId))
            return;

        bool canSelect = _gridData.TrySelectHex(index, out List<HexData> changedHexes);

        NetworkHexData[] networkHexDataArray = null;

        if (canSelect)
            networkHexDataArray = GenerateNetworkHexData(changedHexes);

        TileSelectionResultClientRpc(canSelect, networkHexDataArray, RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void TileSelectionResultClientRpc(bool status, NetworkHexData[] networkHexDataArray, RpcParams rpcParams)
    {
        if (status)
        {
            List<int> updatedHexIndices = _gridData.UpdateHexDataModel(networkHexDataArray);
            _hexGridView.RefreshGridView(updatedHexIndices, _gameController.GetCurrentPlayer());
        }

        _gameController.OnTileSelectionComplete(status);
    }


    public void UnselectCurrentHex(ulong clientId)
    {
        UnselectCurrentHexServerRpc(clientId);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void UnselectCurrentHexServerRpc(ulong clientId)
    {
        HexData unselectedHex = _gridData.UnselectCurrentHex();
        if (unselectedHex != null)
        {
            NetworkHexData[] networkHexDataArray = GenerateNetworkHexData(new List<HexData>(1) { unselectedHex });
            UnselectHexClientRpc(networkHexDataArray, RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void UnselectHexClientRpc(NetworkHexData[] networkHexDataArray, RpcParams rpcParams)
    {
        List<int> changedHexes = _gridData.UpdateHexDataModel(networkHexDataArray);
        _hexGridView.RefreshGridView(changedHexes, _gameController.GetCurrentPlayer());

        _gameController.OnTileUnselection();
    }


    public void ClaimHexes(MovieData movieData, Turn currentPlayer, Action onComplete)
    {
        List<HexData> successfulClaims = new();
        HexData selectedHex = _gridData.GetSelectedHex();
        if (selectedHex == null)
            return;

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
            ClaimHexesClientRpc(networkHexDataArray, currentPlayer);
        }

        onComplete.Invoke();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ClaimHexesClientRpc(NetworkHexData[] networkHexDataArray, Turn currentPlayer)
    {
        List<int> changedHexes = _gridData.UpdateHexDataModel(networkHexDataArray);
        _hexGridView.RefreshGridView(changedHexes, currentPlayer);
    }


    public HexData GetSelectedHex() => _gridData.GetSelectedHex();
    public int GetPlayerScore(Turn player) => _gridData.GetPlayerScore(player);
}
