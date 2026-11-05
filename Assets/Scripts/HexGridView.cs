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

            (int rowIndex, int columnIndex) = HexUtilities.GetCoordinates(i);
            float x = rowIndex % 2 == 0 ? columnIndex * _hexGridConfigs.xOffset : columnIndex * _hexGridConfigs.xOffset - (_hexGridConfigs.xOffset / 2);
            float z = rowIndex * _hexGridConfigs.zOffset;
            tile.transform.position = new Vector3(x, 0, z);
        }
    }
}
