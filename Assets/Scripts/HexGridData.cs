using System.Collections.Generic;

public class HexGridData
{
    public List<HexData> HexDataList;

    public List<HexData> GenerateHexData(List<MoviePuzzleData> puzzleData)
    {
        HexDataList = new List<HexData>(puzzleData.Count);

        for (int i = 0; i < puzzleData.Count; i++)
        {
            var cell = puzzleData[i];
            var hexData = new HexData(cell.category, cell.conditionId, cell.displayName, i);
            HexDataList.Add(hexData);
        }

        return HexDataList;
    }
}

public class HexData
{
    public MovieCategory category;
    public int conditionId;
    public string displayName;
    public int hexIndex;
    public HexData[] NeighborHexes;

    public HexData(MovieCategory _category, int _conditionId, string _displayName, int _hexIndex, HexData[] _NeighborHexes=null)
    {
        category = _category;
        conditionId = _conditionId;
        displayName = _displayName;
        hexIndex = _hexIndex;
        NeighborHexes = _NeighborHexes;
    }
}