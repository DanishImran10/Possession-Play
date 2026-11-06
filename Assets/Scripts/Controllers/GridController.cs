using System.Collections.Generic;
using UnityEngine;

public class GridController : MonoBehaviour
{
    [SerializeField] private HexGridView _hexGridView;

    private PuzzleGenerator _puzzleGenerator;
    private HexGridData _gridData;

    public void Initialize(PuzzleGenerator puzzleGenerator, MoviePuzzleConfigs moviePuzzleConfigs, HexGridConfigs hexGridConfigs)
    {
        _puzzleGenerator = puzzleGenerator;

        HexUtilities.Initialize(hexGridConfigs, moviePuzzleConfigs);
        _gridData = new HexGridData();
        _hexGridView.Initialize(hexGridConfigs);
    }

    public void LoadGame()
    {
        List<MoviePuzzleData> puzzleData = _puzzleGenerator.GeneratePuzzleData();
        List<HexData> hexData = _gridData.GenerateHexData(puzzleData);
        _hexGridView.GenerateHexTiles(hexData);
    }

    public void TrySelectingTile(Vector3 pos)
    {
        int index = HexUtilities.GetHexArrayIndex(pos, out bool isValidInput);
        if (!isValidInput)
            return;
    }
}
