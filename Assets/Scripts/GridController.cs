using System.Collections.Generic;
using UnityEngine;

public class GridController : MonoBehaviour
{
    [SerializeField] private HexGridView _hexGridView;

    private PuzzleGenerator _puzzleGenerator;
    private HexGridData _gridData;

    public void Initialize(PuzzleGenerator puzzleGenerator)
    {
        _puzzleGenerator = puzzleGenerator;

        _gridData = new();
    }

    public void LoadGame()
    {
        List<MoviePuzzleData> puzzleData = _puzzleGenerator.GeneratePuzzleData();
        List<HexData> hexData = _gridData.GenerateHexData(puzzleData);
        _hexGridView.GenerateHexTiles(hexData);
    }
}
