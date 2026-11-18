using System;
using System.Collections.Generic;
using Unity.Netcode;

public class HexGridData
{
    private HexData[] _hexDataArray;
    private int _currentlySelectedHex = -1;

    public HexData[] GenerateHexData(MoviePuzzleData[] puzzleData)
    {
        _hexDataArray = new HexData[puzzleData.Length];

        for (int i = 0; i < puzzleData.Length; i++)
        {
            var cell = puzzleData[i];
            var hexData = new HexData(cell.category, cell.conditionId, cell.displayName, i);
            _hexDataArray[i] = hexData;
        }

        EstablishNeighbors();
        return _hexDataArray;
    }

    private void EstablishNeighbors()
    {
        for (int i = 0; i < _hexDataArray.Length; i++)
        {
            List<int> neighborIndices = HexUtilities.FindNeighbors(i);

            _hexDataArray[i].NeighborHexes = new HexData[neighborIndices.Count];
            for (int j = 0; j < neighborIndices.Count; j++)
                _hexDataArray[i].NeighborHexes[j] = _hexDataArray[neighborIndices[j]];
        }
    }

    //Called by clients to sync their model's state with the server
    public List<int> UpdateHexDataModel(NetworkHexData[] networkHexDataArray)
    {
        List<int> updatedHexIndices = new List<int>(networkHexDataArray.Length);
        int selectedHexIndex = -1;
        for (int i = 0; i < networkHexDataArray.Length; i++)
        {
            int hexIndex = networkHexDataArray[i].hexIndex;
            _hexDataArray[hexIndex].isSelected = networkHexDataArray[i].isSelected;
            _hexDataArray[hexIndex].hexOwner = networkHexDataArray[i].hexOwner;
            updatedHexIndices.Add(hexIndex);

            //Cache the index if a tile is selected
            if (_hexDataArray[hexIndex].isSelected)
                selectedHexIndex = hexIndex;
        }

        _currentlySelectedHex = selectedHexIndex;
        return updatedHexIndices;
    }

    public HexData GetSelectedHex() => _currentlySelectedHex != -1 ? _hexDataArray[_currentlySelectedHex] : null;
    private HexData GetHex(int index) => index != -1 ? _hexDataArray[index] : null;

    public bool TrySelectHex(int index, out List<HexData> changedHexes)
    {
        if (_hexDataArray[index].hexOwner != HexOwner.Neutral)
        {
            changedHexes = null;
            return false;
        }

        changedHexes = new();

        int unselectedHexIndex = UnselectHex();
        if (unselectedHexIndex != -1)
            changedHexes.Add(_hexDataArray[unselectedHexIndex]);

        _currentlySelectedHex = index;
        GetSelectedHex().isSelected = true;
        changedHexes.Add(_hexDataArray[_currentlySelectedHex]);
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

    public HexData UnselectCurrentHex()
    {
        int unselectHexIndex = UnselectHex();
        return GetHex(unselectHexIndex);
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
            SetHexOwner(_hexDataArray[hexIndex], currentPlayer);
    }

    private void SetHexOwner(HexData hexData, Turn currentPlayer)
    {
        hexData.hexOwner = currentPlayer == Turn.Player1 ? HexOwner.Player1 : HexOwner.Player2;
    }

    public int GetPlayerScore(Turn player)
    {
        int score = 0;
        foreach (var hex in _hexDataArray)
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

public struct NetworkHexData : INetworkSerializeByMemcpy
{
    public int hexIndex;
    public bool isSelected;
    public HexOwner hexOwner;

    public NetworkHexData(HexData hexData)
    {
        hexIndex = hexData.hexIndex;
        isSelected = hexData.isSelected;
        hexOwner = hexData.hexOwner;
    }
}

public enum HexOwner
{
    Neutral,
    Player1,
    Player2,
}