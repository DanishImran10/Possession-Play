using System.Collections.Generic;
using UnityEngine;

public class HexGridView : MonoBehaviour
{
    [SerializeField] private HexTilePrefab[] _hexTilePrefabsArray;

    private HexTile[] _hexTilesArray;
    private HexTileViewConfigs _tileConfigs;

    public void Initialize(HexTileViewConfigs hexTileViewConfigs)
    {
        _tileConfigs = hexTileViewConfigs;
    }

    public void GenerateHexTiles(HexData[] HexDataArray)
    {
        _hexTilesArray = new HexTile[HexDataArray.Length];
        for (int i = 0; i < HexDataArray.Length; i++)
        {
            HexData data = HexDataArray[i];
            HexTile tile = Instantiate(GetPrefab(data.category), transform);
            tile.transform.position = HexUtilities.GetHexGridPosition(i);
            tile.Bind(data, _tileConfigs);
            _hexTilesArray[i] = tile;
        }
    }

    public void RefreshSelectState(int index, bool status, Turn currentPlayer)
    {
        _hexTilesArray[index].RefreshState(status, currentPlayer);
    }

    public void RefreshGridView(List<int> hexes, Turn currentPlayer, bool status)
    {
        if (hexes != null)
        {
            if (status)
            {
                foreach (var ind in hexes)
                    _hexTilesArray[ind].Refresh(currentPlayer);
            }
            else
            {
                foreach (var ind in hexes)
                    _hexTilesArray[ind].PlayTileClaimFailedAnimation();
            }
        }
    }

    private HexTile GetPrefab(MovieCategory category) => GetTilePrefabByCategory(category).tilePrefab;

    private HexTilePrefab GetTilePrefabByCategory(MovieCategory category)
    {
        bool hasPortrait = category == MovieCategory.Actor || category == MovieCategory.Director;
        return hasPortrait ? GetTilePrefabByType(TileType.Portrait) : GetTilePrefabByType(TileType.Simple);
    }

    private HexTilePrefab GetTilePrefabByType(TileType tileType)
    {
        foreach (var prefab in _hexTilePrefabsArray)
        {
            if (prefab.tileType == tileType)
                return prefab;
        }
        return null;
    }
}

[System.Serializable]
public class HexTilePrefab
{
    public TileType tileType;
    public HexTile tilePrefab;
}

public enum TileType
{
    Simple,
    Portrait,
}
