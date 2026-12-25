using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

public class PuzzleGenerator
{
    // An unlucky start can take very long to backtrack out of, and the server is frozen until it finishes.
    // Starting over after a limited number of steps finds an arrangement almost instantly instead.
    private const int MaxShuffleAttempts = 200;
    private const int MaxStepsPerAttempt = 1000;

    private MovieDataConfigs _dataConfigs;
    private MoviePuzzleConfigs _puzzleConfigs;
    private MoviePuzzleData[] _puzzleData;


    public PuzzleGenerator(MovieDataConfigs movieDataConfigs, MoviePuzzleConfigs moviePuzzleConfigs)
    {
        _dataConfigs = movieDataConfigs;
        _puzzleConfigs = moviePuzzleConfigs;

        _puzzleData = new MoviePuzzleData[_puzzleConfigs.GetGridSize()];
        for (int i = 0; i < _puzzleData.Length; i++)
            _puzzleData[i] = new MoviePuzzleData();
    }

    public MoviePuzzleData[] GeneratePuzzleData()
    {
        int puzzleDataIndex = 0;
        foreach (var element in _puzzleConfigs.CategoryInfoArray)
        {
            List<int> randomIndices = GenerateUniqueRandomIndices(element);

            for (int i = 0; i < element.quantity; i++)
            {
                var dataByCategory = _dataConfigs.GetDataByCategory(element.category);
                var entry = dataByCategory.data[randomIndices[i]];

                _puzzleData[puzzleDataIndex].Initialize(dataByCategory.category, entry.Id, entry.Name);
                puzzleDataIndex++;
            }
        }
        
        if (!TryShufflePuzzleArray(_puzzleData))
            Debug.LogError("No valid puzzle arrangement found! Check the quantities in MoviePuzzleConfigs.");

        return _puzzleData;
    }

    private int GetRandomIndex(MovieCategory category)
    {
        var data = _dataConfigs.GetDataByCategory(category).data;
        return Random.Range(0, data.Length);
    }

    private List<int> GenerateUniqueRandomIndices(CategoryInfo element)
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

    private bool TryShufflePuzzleArray(MoviePuzzleData[] puzzleData)
    {
        for (int i = 0; i < MaxShuffleAttempts; i++)
        {
            if (ShufflePuzzleArray(puzzleData))
                return true;
        }
        return false;
    }

    private bool ShufflePuzzleArray(MoviePuzzleData[] puzzleData)
    {
        int stepsCount = 0;

        int count = puzzleData.Length;

        MoviePuzzleData[] originalData = puzzleData;
        MoviePuzzleData[] shuffledData = new MoviePuzzleData[count];

        // Tracks which original item is assigned to each grid position.
        int[] assignedIndices = new int[count];

        // Items that haven't been assigned yet.
        List<int> remainingIndices = new List<int>(count);

        // Cache category restrictions.
        bool[] allowSameCategoryNeighbors = new bool[count];

        // Cache neighbors for every grid position.
        HashSet<int>[] neighbors = new HashSet<int>[count];

        for (int i = 0; i < count; i++)
        {
            remainingIndices.Add(i);

            allowSameCategoryNeighbors[i] =
                _puzzleConfigs.GetCategoryInfo(originalData[i].category)
                .allowSameCategoryNeighbors;

            neighbors[i] = new HashSet<int>(HexUtilities.FindNeighbors(i));
        }

        // Check whether an item can be placed at a particular position.
        bool IsValidPlacement(int candidateIndex, int position)
        {
            for (int i = 0; i < position; i++)
            {
                bool areNeighbors = neighbors[position].Contains(i);

                if (!areNeighbors)
                    continue;

                int otherIndex = assignedIndices[i];

                bool sameCategory = Equals(
                    originalData[candidateIndex].category,
                    originalData[otherIndex].category
                );

                if (sameCategory &&
                    (!allowSameCategoryNeighbors[candidateIndex] ||
                     !allowSameCategoryNeighbors[otherIndex]))
                {
                    return false;
                }
            }

            return true;
        }

        // Recursively construct a valid arrangement.
        bool TryFillPosition(int position)
        {
            if (position == count)
                return true;

            if (++stepsCount > MaxStepsPerAttempt)
                return false;

            // Randomize candidate selection order.
            int[] candidates = remainingIndices.ToArray();
            ShuffleIndices(candidates);

            // Items of the same category are interchangeable, so if one of them leads to a dead end, the others will too.
            HashSet<MovieCategory> triedCategories = new HashSet<MovieCategory>();

            foreach (int candidateIndex in candidates)
            {
                if (!triedCategories.Add(originalData[candidateIndex].category))
                    continue;

                if (!IsValidPlacement(candidateIndex, position))
                    continue;

                int remainingIndex = remainingIndices.IndexOf(candidateIndex);

                // Place candidate.
                remainingIndices.RemoveAt(remainingIndex);

                assignedIndices[position] = candidateIndex;
                shuffledData[position] = originalData[candidateIndex];

                // Continue with the next position.
                if (TryFillPosition(position + 1))
                    return true;

                // Give up on this attempt entirely once it runs out of steps.
                if (stepsCount > MaxStepsPerAttempt)
                    return false;

                // Backtrack if this arrangement leads to a dead end.
                remainingIndices.Insert(remainingIndex, candidateIndex);
                assignedIndices[position] = -1;
            }

            return false;
        }

        // Attempt to generate a valid arrangement.
        if (!TryFillPosition(0))
            return false;

        // Only modify the original list after finding a valid arrangement.
        Array.Copy(shuffledData, puzzleData, count);

        return true;
    }

    private static void ShuffleIndices(int[] indices)
    {
        for (int i = indices.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);

            (indices[i], indices[j]) = (indices[j], indices[i]);
        }
    }
}


public class MoviePuzzleData : INetworkSerializable
{
    public MovieCategory category;
    public int conditionId;
    public string displayName;

    public MoviePuzzleData() { }

    public void Initialize(MovieCategory _category, int _conditionId, string _displayName)
    {
        category = _category;
        conditionId = _conditionId;
        displayName = _displayName;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref category);
        serializer.SerializeValue(ref conditionId);
        serializer.SerializeValue(ref displayName);
    }
}
