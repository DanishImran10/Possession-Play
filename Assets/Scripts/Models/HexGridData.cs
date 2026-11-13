using System;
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

    public HexData GetSelectedHex()
    {
        if (_currentlySelectedHex != -1)
            return _HexDataList[_currentlySelectedHex];
        return null;
    }

    public bool TrySelectHex(int index, out List<int> changedHexes)
    {
        if (_HexDataList[index].hexOwner != HexOwner.Neutral)
        {
            changedHexes = null;
            return false;
        }

        changedHexes = new();

        int unselectedHexIndex = UnselectHex();
        if (unselectedHexIndex != -1)
            changedHexes.Add(unselectedHexIndex);

        _currentlySelectedHex = index;
        GetSelectedHex().isSelected = true;
        changedHexes.Add(_currentlySelectedHex);
        return true;
    }

    private int UnselectHex()
    {
        int hexIndex = -1;
        if (_currentlySelectedHex != -1)
        {
            hexIndex = _currentlySelectedHex;
            GetSelectedHex().isSelected = false;
            _currentlySelectedHex = -1;
        }
        return hexIndex;
    }

    public int UnselectCurrentHex()
    {
        int unselectHexIndex = UnselectHex();
        return unselectHexIndex;
    }

    public bool CanClaimHex(HexData hex, MovieData movieData, Turn currentPlayer)
    {
        if (hex.hexOwner.ToString() == currentPlayer.ToString())        //If the player already owns the hex...
            return false;

        switch (hex.category)
        {
            default:
            case MovieCategory.Actor:
                foreach (var actor in movieData.Cast)
                {
                    if (actor.Id == hex.conditionId)
                        return true;
                }
                return false;
            case MovieCategory.Director:
                foreach (var director in movieData.Directors)
                {
                    if (director.Id == hex.conditionId)
                        return true;
                }
                return false;
            case MovieCategory.Genre:
                foreach (var genre in movieData.Genres)
                {
                    if (genre.Id == hex.conditionId)
                        return true;
                }
                return false;
            case MovieCategory.ReleaseDecade:
                string[] dateSplitString = movieData.ReleaseDate.Split('-');
                int releaseYear = Int32.Parse(dateSplitString[0]);
                return releaseYear >= hex.conditionId && releaseYear < hex.conditionId + 10;        //Within the Decade
        }
    }

    public void ClaimHexes(List<int> hexes, Turn currentPlayer)
    {
        foreach (int hexIndex in hexes)
            SetHexOwner(_HexDataList[hexIndex], currentPlayer);
    }

    private void SetHexOwner(HexData hexData, Turn currentPlayer)
    {
        hexData.hexOwner = currentPlayer == Turn.Player1 ? HexOwner.Player1 : HexOwner.Player2;
    }

    public int GetPlayerScore(Turn player)
    {
        int score = 0;
        foreach (var hex in _HexDataList)
        {
            if (hex.hexOwner.ToString() == player.ToString())
                score++;
        }
        return score;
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