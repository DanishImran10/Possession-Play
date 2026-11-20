using System.Collections.Generic;
using UnityEngine;

public class HexGridView : MonoBehaviour
{
    [SerializeField] private HexTile _hexTilePrefab;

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
            HexTile tile = Instantiate(_hexTilePrefab, transform);
            tile.Bind(HexDataArray[i], _tileConfigs);
            tile.transform.position = HexUtilities.GetHexGridPosition(i);
            _hexTilesArray[i] = tile;
        }
    }

    public void RefreshSelectState(int index, bool status, Turn currentPlayer)
    {
        _hexTilesArray[index].RefreshState(status, currentPlayer);
    }

    public void RefreshGridView(List<int> hexes, Turn currentPlayer)
    {
        if (hexes != null)
        {
            foreach (var ind in hexes)
                _hexTilesArray[ind].Refresh(currentPlayer);
        }
    }
}
