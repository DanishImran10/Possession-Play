using System.Collections.Generic;
using UnityEngine;

public class HexGridView : MonoBehaviour
{
    [SerializeField] private HexTile _hexTilePrefab;

    private int evenRowQuantity = 4;
    private int oddRowQuantity = 5;
    private float xOffset = 1.8f;
    private float zOffset = 1.6f;

    public void GenerateHexTiles(List<HexData> HexDataList)
    {
        for (int i = 0; i < HexDataList.Count; i++)
        {
            HexTile tile = Instantiate(_hexTilePrefab, transform);
            tile.Initialize(HexDataList[i].category, HexDataList[i].displayName);

            (int rowIndex, int columnIndex) = GetCoordinates(i);
            float x = rowIndex % 2 == 0 ? columnIndex * xOffset : columnIndex * xOffset - (xOffset / 2);
            float z = rowIndex * zOffset;
            tile.transform.position = new Vector3(x, 0, z);
        }
    }

    private (int, int) GetCoordinates(int index)
    {
        int rowIndex = 0;
        int columnIndex = 0;
        while (true)
        {
            if (rowIndex % 2 == 0)
                index -= evenRowQuantity;
            else
                index -= oddRowQuantity;

            if (index < 0)
            {
                columnIndex = rowIndex % 2 == 0 ? index + evenRowQuantity : index + oddRowQuantity;
                break;
            }

            rowIndex++;
        }
        return (rowIndex, columnIndex);
    }
}
