using System.Collections.Generic;
using System.Diagnostics;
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

    public static (int row, int col) GetCoordinates(int index)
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

    public static int GetHexesInRow(int index)
    {
        (int row, int col) = GetCoordinates(index);
        return row % 2 == 0 ? _hexGridConfigs.evenRowQuantity : _hexGridConfigs.oddRowQuantity;
    }

    public static int GetHexesInColumn(int index)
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
