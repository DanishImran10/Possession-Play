using System.Collections.Generic;
using UnityEngine;

public class HexGridView : MonoBehaviour
{
    [SerializeField] private HexTile _hexTilePrefab;

    private HexGridConfigs _hexGridConfigs;

    public void Initialize(HexGridConfigs hexGridConfigs)
    {
        _hexGridConfigs = hexGridConfigs;
    }

    public void GenerateHexTiles(List<HexData> HexDataList)
    {
        for (int i = 0; i < HexDataList.Count; i++)
        {
            HexTile tile = Instantiate(_hexTilePrefab, transform);
            tile.Initialize(HexDataList[i].category, HexDataList[i].displayName);
            tile.transform.position = HexUtilities.GetHexGridPosition(i);
        }
    }
}
