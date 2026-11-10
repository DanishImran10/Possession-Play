using System.Collections.Generic;
using UnityEngine;

public class HexGridView : MonoBehaviour
{
    [SerializeField] private HexTile _hexTilePrefab;

    private List<HexTile> _hexTiles = new();
    private HexTileViewConfigs _tileConfigs;

    public void Initialize(HexTileViewConfigs hexTileViewConfigs)
    {
        _tileConfigs = hexTileViewConfigs;
    }

    public void GenerateHexTiles(List<HexData> HexDataList)
    {
        for (int i = 0; i < HexDataList.Count; i++)
        {
            HexTile tile = Instantiate(_hexTilePrefab, transform);
            tile.Bind(HexDataList[i], _tileConfigs);
            tile.transform.position = HexUtilities.GetHexGridPosition(i);
            _hexTiles.Add(tile);
        }
    }

    public void RefreshGridView(List<int> hexes, Turn currentPlayer)
    {
        if (hexes != null)
        {
            foreach (var ind in hexes)
                _hexTiles[ind].Refresh(currentPlayer);
        }
    }
}
