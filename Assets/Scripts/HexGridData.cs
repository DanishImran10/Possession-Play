using System.Collections.Generic;

public class HexGridData
{
    public List<HexData> HexDataList;

    private HexGridConfigs _gridConfigs;

    public HexGridData(HexGridConfigs hexGridConfigs)
    {
        _gridConfigs = hexGridConfigs;
    }

    public List<HexData> GenerateHexData(List<MoviePuzzleData> puzzleData)
    {
        HexDataList = new List<HexData>(puzzleData.Count);

        for (int i = 0; i < puzzleData.Count; i++)
        {
            var cell = puzzleData[i];
            var hexData = new HexData(cell.category, cell.conditionId, cell.displayName, i);
            HexDataList.Add(hexData);
        }

        EstablishNeighbors();
        return HexDataList;
    }

    private void EstablishNeighbors()
    {
        for (int i = 0; i < HexDataList.Count; i++)
        {
            List<int> neighborIndices = HexUtilities.FindNeighbors(i);

            HexDataList[i].NeighborHexes = new HexData[neighborIndices.Count];
            for (int j = 0; j < neighborIndices.Count; j++)
                HexDataList[i].NeighborHexes[j] = HexDataList[neighborIndices[j]];
        }
    }
}

public class HexData
{
    public MovieCategory category;
    public int conditionId;
    public string displayName;
    public int hexIndex;
    public HexOwner hexOwner;
    public HexData[] NeighborHexes;

    public HexData(MovieCategory _category, int _conditionId, string _displayName, int _hexIndex)
    {
        category = _category;
        conditionId = _conditionId;
        displayName = _displayName;
        hexIndex = _hexIndex;
        hexOwner = HexOwner.Neutral;
        NeighborHexes = null;
    }
}

public enum HexOwner
{
    Neutral,
    Player1,
    Player2,
}