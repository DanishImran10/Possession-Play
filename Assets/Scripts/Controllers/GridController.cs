using System.Collections.Generic;
using UnityEngine;

public class GridController : MonoBehaviour
{
    [SerializeField] private HexGridView _hexGridView;

    private PuzzleGenerator _puzzleGenerator;
    private HexGridData _gridData;

    public void Initialize(PuzzleGenerator puzzleGenerator, MoviePuzzleConfigs moviePuzzleConfigs, HexGridConfigs hexGridConfigs, 
        HexTileViewConfigs hexTileViewConfigs)
    {
        _puzzleGenerator = puzzleGenerator;

        HexUtilities.Initialize(hexGridConfigs, moviePuzzleConfigs);
        _gridData = new HexGridData();
        _hexGridView.Initialize(hexTileViewConfigs);
    }

    public void LoadGame(Turn currentPlayer)
    {
        List<MoviePuzzleData> puzzleData = _puzzleGenerator.GeneratePuzzleData();
        List<HexData> hexData = _gridData.GenerateHexData(puzzleData);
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

    public void ClaimHexes(List<int> hexes, Turn currentPlayer)
    {
        _gridData.ClaimHexes(hexes, currentPlayer);
        _hexGridView.RefreshGridView(hexes, currentPlayer);
    }

    public void UnselectCurrentHex(Turn currentPlayer)
    {
        List<int> hexes = _gridData.UnselectCurrentHex();
        _hexGridView.RefreshGridView(hexes, currentPlayer);
    }
}
