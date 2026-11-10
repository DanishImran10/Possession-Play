using System.Collections.Generic;

public class HexGridData
{
    private List<HexData> _HexDataList;
    private int _currentlySelectedHex = -1;

    public List<HexData> GenerateHexData(List<MoviePuzzleData> puzzleData)
    {
        _HexDataList = new List<HexData>(puzzleData.Count);

        for (int i = 0; i < puzzleData.Count; i++)
        {
            var cell = puzzleData[i];
            var hexData = new HexData(cell.category, cell.conditionId, cell.displayName, i);
            _HexDataList.Add(hexData);
        }

        EstablishNeighbors();
        return _HexDataList;
    }

    private void EstablishNeighbors()
    {
        for (int i = 0; i < _HexDataList.Count; i++)
        {
            List<int> neighborIndices = HexUtilities.FindNeighbors(i);

            _HexDataList[i].NeighborHexes = new HexData[neighborIndices.Count];
            for (int j = 0; j < neighborIndices.Count; j++)
                _HexDataList[i].NeighborHexes[j] = _HexDataList[neighborIndices[j]];
        }
    }

    public HexData GetSelectedHex() => _HexDataList[_currentlySelectedHex];

    public List<int> SelectHex(int index)
    {
        if (_HexDataList[index].hexOwner != HexOwner.Neutral)
            return null;

        List<int> changedHexes = new();

        if (_currentlySelectedHex != -1)
        {
            changedHexes.Add(_currentlySelectedHex);
            UnselectHex();
        }

        _currentlySelectedHex = index;
        GetSelectedHex().isSelected = true;
        changedHexes.Add(_currentlySelectedHex);

        return changedHexes;
    }

    private void UnselectHex()
    {
        GetSelectedHex().isSelected = false;
        _currentlySelectedHex = -1;
    }

    public void ClaimHexes(List<int> hexes, Turn currentPlayer)
    {
        foreach (int hexIndex in hexes)
            SetHexOwner(_HexDataList[hexIndex], currentPlayer);

        UnselectHex();
    }

    private void SetHexOwner(HexData hexData, Turn currentPlayer)
    {
        hexData.hexOwner = currentPlayer == Turn.Player1 ? HexOwner.Player1 : HexOwner.Player2;
    }
}

public class HexData
{
    public MovieCategory category;
    public int conditionId;
    public string displayName;
    public int hexIndex;
    public bool isSelected;
    public HexOwner hexOwner;
    public HexData[] NeighborHexes;

    public HexData(MovieCategory _category, int _conditionId, string _displayName, int _hexIndex)
    {
        category = _category;
        conditionId = _conditionId;
        displayName = _displayName;
        hexIndex = _hexIndex;
        isSelected = false;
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