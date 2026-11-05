using System.Collections.Generic;
using UnityEngine;

public class PuzzleGenerator
{
    private MovieDataConfigs _dataConfigs;
    private MoviePuzzleConfigs _puzzleConfigs;

    public PuzzleGenerator(MovieDataConfigs movieDataConfigs, MoviePuzzleConfigs moviePuzzleConfigs)
    {
        _dataConfigs = movieDataConfigs;
        _puzzleConfigs = moviePuzzleConfigs;
    }

    public List<MoviePuzzleData> GeneratePuzzleData()
    {
        List<MoviePuzzleData> puzzleData = new List<MoviePuzzleData>(_puzzleConfigs.GetGridSize());

        foreach (var element in _puzzleConfigs.sizeByCategories)
        {
            List<int> randomIndices = GenerateUniqueRandomIndices(element);

            for (int i = 0; i < element.quantity; i++)
            {
                var dataByCategory = _dataConfigs.GetDataByCategory(element.category);
                var entry = dataByCategory.data[randomIndices[i]];
                var cell = new MoviePuzzleData(dataByCategory.category, entry.Id, entry.Name);
                puzzleData.Add(cell);
            }
        }
        
        puzzleData.Shuffle();
        return puzzleData;
    }

    private int GetRandomIndex(MovieCategory category)
    {
        var data = _dataConfigs.GetDataByCategory(category).data;
        return Random.Range(0, data.Length);
    }

    private List<int> GenerateUniqueRandomIndices(QuantityByCategory element)
    {
        List<int> randomIndices = new List<int>(element.quantity);
        for (int i = 0; i < element.quantity; i++)
        {
            while (true)
            {
                int index = GetRandomIndex(element.category);
                if (!randomIndices.Contains(index))
                {
                    randomIndices.Add(index);
                    break;
                }
            }
        }
        return randomIndices;
    }
}


public class MoviePuzzleData
{
    public MovieCategory category;
    public int conditionId;
    public string displayName;

    public MoviePuzzleData(MovieCategory _category, int _conditionId, string _displayName)
    {
        category = _category;
        conditionId = _conditionId;
        displayName = _displayName;
    }
}
