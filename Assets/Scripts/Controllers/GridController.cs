using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class GridController : NetworkBehaviour
{
    [SerializeField] private HexGridView _hexGridView;

    private PuzzleGenerator _puzzleGenerator;
    private HexGridData _gridData;
    private Action<bool> _onSelectionAttemptComplete;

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

    public void TrySelectingTile(Vector3 pos, Turn currentPlayer, Action<bool> onComplete)
    {
        int index = HexUtilities.GetHexArrayIndex(pos, out bool isValidInput);
        if (!isValidInput)
        {
            onComplete?.Invoke(isValidInput);
            return;
        }

        _onSelectionAttemptComplete = onComplete;
        SelectTileServerRpc(index, currentPlayer);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SelectTileServerRpc(int index, Turn currentPlayer, RpcParams rpcParams = default)
    {
        bool canSelect = _gridData.TrySelectHex(index, out List<HexData> changedHexes);

        NetworkHexData[] networkHexDataArray = null;

        if (canSelect)
        {
            networkHexDataArray = new NetworkHexData[changedHexes.Count];
            for (int i = 0; i < networkHexDataArray.Length; i++)
                networkHexDataArray[i] = new NetworkHexData(changedHexes[i]);
        }

        TileSelectionResultClientRpc(canSelect, networkHexDataArray, currentPlayer, RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void TileSelectionResultClientRpc(bool status, NetworkHexData[] networkHexDataArray, Turn currentPlayer, RpcParams rpcParams)
    {
        if (status)
        {
            List<int> updatedHexIndices = _gridData.UpdateHexDataModel(networkHexDataArray);
            _hexGridView.RefreshGridView(updatedHexIndices, currentPlayer);
        }

        _onSelectionAttemptComplete?.Invoke(status);
        _onSelectionAttemptComplete = null;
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
