using System.Collections.Generic;
using UnityEngine;

public static class HexUtilities
{
    private static HexGridConfigs _hexGridConfigs;
    private static MoviePuzzleConfigs _puzzleConfigs;

    public static void Initialize(HexGridConfigs hexGridConfigs, MoviePuzzleConfigs moviePuzzleConfigs)
    {
        _hexGridConfigs = hexGridConfigs;
        _puzzleConfigs = moviePuzzleConfigs;
    }

    private static (int row, int col) GetCoordinates(int index)
    {
        int rowIndex = 0;
        int columnIndex = 0;
        while (true)
        {
            if (rowIndex % 2 == 0)
                index -= _hexGridConfigs.evenRowQuantity;
            else
                index -= _hexGridConfigs.oddRowQuantity;

            if (index < 0)
            {
                columnIndex = rowIndex % 2 == 0 ? index + _hexGridConfigs.evenRowQuantity : index + _hexGridConfigs.oddRowQuantity;
                break;
            }

            rowIndex++;
        }
        return (rowIndex, columnIndex);
    }

    private static int GetIndex(int row, int col)
    {
        int index = 0;
        for (int i = 0; i < row; i++)
        {
            if (i % 2 == 0)
                index += _hexGridConfigs.evenRowQuantity;
            else
                index += _hexGridConfigs.oddRowQuantity;
        }
        return index += col;
    }

    public static Vector3 GetHexGridPosition(int index)
    {
        (int rowIndex, int columnIndex) = HexUtilities.GetCoordinates(index);
        float x = rowIndex % 2 == 0 ? columnIndex * _hexGridConfigs.xOffset : columnIndex * _hexGridConfigs.xOffset - (_hexGridConfigs.xOffset / 2);
        float z = rowIndex * _hexGridConfigs.zOffset;
        return new Vector3(x, 0, z);
    }

    public static int GetHexArrayIndex(Vector3 position, out bool isValidPosition)
    {
        int rowIndex = Mathf.RoundToInt(position.z / _hexGridConfigs.zOffset);
        int columnIndex = rowIndex % 2 == 0 ? Mathf.RoundToInt(position.x / _hexGridConfigs.xOffset) : 
            Mathf.RoundToInt((position.x + _hexGridConfigs.xOffset / 2) / _hexGridConfigs.xOffset);

        isValidPosition = !(rowIndex < 0 || rowIndex > GetHexesInColumn(columnIndex) - 1 || columnIndex < 0 || columnIndex > GetHexesInRow(rowIndex) - 1);
        return GetIndex(rowIndex, columnIndex);
    }

    private static int GetHexesInRow(int index)
    {
        (int row, int col) = GetCoordinates(index);
        return row % 2 == 0 ? _hexGridConfigs.evenRowQuantity : _hexGridConfigs.oddRowQuantity;
    }

    private static int GetHexesInColumn(int index)      //index is being received for symmetry purposes; its irrelevant for the calculation
    {
        int gridSize = _puzzleConfigs.GetGridSize();
        int colHexes = 0;
        bool isOdd = false;
        while (gridSize > 0)
        {
            if (isOdd)
                gridSize -= _hexGridConfigs.oddRowQuantity;
            else
                gridSize -= _hexGridConfigs.evenRowQuantity;

            colHexes++;
            isOdd = !isOdd;
        }
        return colHexes;
    }

    public static List<int> FindNeighbors(int hexIndex)
    {
        List<int> neighborIndices = new();

        (int row, int col) = GetCoordinates(hexIndex);

        //Left-Right Neighbors
        if (col > 0)
            neighborIndices.Add(hexIndex - 1);
        if (col < GetHexesInRow(hexIndex) - 1)
            neighborIndices.Add(hexIndex + 1);

        //Up-Down Neighbors (Varies in Case of Even/Odd Row)
        if (row % 2 == 0)                     //In case of even look out for boundary edge cases
        {
            if (row > 0)
            {
                neighborIndices.Add(hexIndex - _hexGridConfigs.evenRowQuantity);
                neighborIndices.Add(hexIndex - _hexGridConfigs.oddRowQuantity);
            }

            if (row < GetHexesInColumn(hexIndex) - 1)
            {
                neighborIndices.Add(hexIndex + _hexGridConfigs.evenRowQuantity);
                neighborIndices.Add(hexIndex + _hexGridConfigs.oddRowQuantity);
            }
        }
        else                               //In case of odd column position also matters 
        {
            if (row > 0)
            {
                if (col > 0 && col < GetHexesInRow(hexIndex) - 1)
                {
                    neighborIndices.Add(hexIndex - _hexGridConfigs.evenRowQuantity);
                    neighborIndices.Add(hexIndex - _hexGridConfigs.oddRowQuantity);
                }
                else if (col == 0)
                    neighborIndices.Add(hexIndex - _hexGridConfigs.evenRowQuantity);
                else if (col == GetHexesInRow(hexIndex) - 1)
                    neighborIndices.Add(hexIndex - _hexGridConfigs.oddRowQuantity);
            }

            if (row < GetHexesInColumn(hexIndex) - 1)
            {
                if (col > 0 && col < GetHexesInRow(hexIndex) - 1)
                {
                    neighborIndices.Add(hexIndex + _hexGridConfigs.evenRowQuantity);
                    neighborIndices.Add(hexIndex + _hexGridConfigs.oddRowQuantity);
                }
                else if (col == 0)
                    neighborIndices.Add(hexIndex + _hexGridConfigs.oddRowQuantity);
                else if (col == GetHexesInRow(hexIndex) - 1)
                    neighborIndices.Add(hexIndex + _hexGridConfigs.evenRowQuantity);
            }
        }

        return neighborIndices;
    }
}
