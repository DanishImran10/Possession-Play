using System.Collections.Generic;
using UnityEngine;

public class HexGridView : MonoBehaviour
{
    [SerializeField] private HexTilePrefab[] _hexTilePrefabsArray;

    private HexTile[] _hexTilesArray;
    private HexTileViewConfigs _tileConfigs;
    private PosterCache _posterCache;

    public void Initialize(HexTileViewConfigs hexTileViewConfigs, PosterCache posterCache, int arraySize)
    {
        _tileConfigs = hexTileViewConfigs;
        _posterCache = posterCache;

        _hexTilesArray = new HexTile[arraySize];
    }

    public void GenerateHexTiles(HexData[] HexDataArray)
    {
        for (int i = 0; i < HexDataArray.Length; i++)
        {
            HexData data = HexDataArray[i];
            HexTile tile = Instantiate(GetPrefab(data.category), transform);
            tile.transform.position = HexUtilities.GetHexGridPosition(i);
            tile.Bind(data, _tileConfigs, _posterCache);
            _hexTilesArray[i] = tile;
        }
    }

    public void RefreshSelectState(HexData selectedHex, bool status, Turn currentPlayer)
    {
        HexTile selectedTile = _hexTilesArray[selectedHex.hexIndex];
        selectedTile.RefreshState(status, currentPlayer);
        selectedTile.RefreshTint(status, currentPlayer);

        foreach (HexData neighborHex in selectedHex.NeighborHexes)
            _hexTilesArray[neighborHex.hexIndex].RefreshTint(status, currentPlayer);
    }

    public void OnTilesClaimSuccess(List<int> changedHexes, Turn currentPlayer, MovieData movieData)
    {
        if (changedHexes != null)
        {
            _hexTilesArray[changedHexes[0]].PlayOverlayAnimation(movieData.Title, movieData.PosterPath, () =>
            {
                foreach (var ind in changedHexes)
                    _hexTilesArray[ind].Refresh(currentPlayer);
            });
        }
    }

    public void OnTileClaimFailed(int selectedHex)
    {
        _hexTilesArray[selectedHex].PlayTileClaimFailedAnimation();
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

    public void Cleanup()
    {
        for (int i = _hexTilesArray.Length - 1; i >= 0; i--)
            Destroy(_hexTilesArray[i].gameObject);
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
