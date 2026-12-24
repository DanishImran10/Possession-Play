using System;
using System.Collections.Generic;
using Unity.Netcode;

public class HexGridData
{
    private HexData[] _hexDataArray;

    public HexGridData(int gridSize)
    {
        _hexDataArray = new HexData[gridSize];

        for (int i = 0; i < _hexDataArray.Length; i++)
            _hexDataArray[i] = new HexData();

        EstablishNeighbors();
    }

    public HexData[] GenerateHexData(MoviePuzzleData[] puzzleData)
    {
        for (int i = 0; i < puzzleData.Length; i++)
        {
            var cell = puzzleData[i];
            _hexDataArray[i].Initialize(cell.category, cell.conditionId, cell.displayName, i);
        }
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
        for (int i = 0; i < networkHexDataArray.Length; i++)
        {
            int hexIndex = networkHexDataArray[i].hexIndex;
            _hexDataArray[hexIndex].hexOwner = networkHexDataArray[i].hexOwner;
            updatedHexIndices.Add(hexIndex);
        }
        return updatedHexIndices;
    }

    public HexData GetHex(int index) => index >= 0 && index < _hexDataArray.Length ? _hexDataArray[index] : null;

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
                // TMDB has movies without a release date
                if (string.IsNullOrEmpty(movieData.ReleaseDate) || !Int32.TryParse(movieData.ReleaseDate.Split('-')[0], out int releaseYear))
                    return false;
                return releaseYear >= hex.conditionId && releaseYear < hex.conditionId + 10;        //Within the Decade
        }
    }

    public void ClaimHexes(List<HexData> hexes, Turn currentPlayer)
    {
        foreach (var hex in hexes)
            SetHexOwner(hex, currentPlayer);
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
    public string name;
    public int hexIndex;
    public HexOwner hexOwner;
    public HexData[] NeighborHexes;

    public void Initialize(MovieCategory _category, int _conditionId, string _name, int _hexIndex)
    {
        category = _category;
        conditionId = _conditionId;
        name = _name;
        hexIndex = _hexIndex;
        hexOwner = HexOwner.Neutral;
    }
}

public struct NetworkHexData : INetworkSerializeByMemcpy
{
    public int hexIndex;
    public HexOwner hexOwner;

    public NetworkHexData(HexData hexData)
    {
        hexIndex = hexData.hexIndex;
        hexOwner = hexData.hexOwner;
    }
}

public enum HexOwner
{
    Neutral,
    Player1,
    Player2,
}