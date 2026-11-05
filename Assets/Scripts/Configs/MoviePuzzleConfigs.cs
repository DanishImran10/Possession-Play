using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/MoviePuzzleConfigs")]
public class MoviePuzzleConfigs : ScriptableObject
{
    public CategoryInfo[] CategoryInfoArray;

    public int GetGridSize()
    {
        int totalSize = 0;
        foreach (var element in CategoryInfoArray)
            totalSize += element.quantity;
        return totalSize;
    }

    public CategoryInfo GetCategoryInfo(MovieCategory category)
    {
        foreach (var element in CategoryInfoArray)
        {
            if (element.category == category)
                return element;
        }
        return null;
    }
}


[System.Serializable]
public class CategoryInfo
{
    public MovieCategory category;
    public int quantity;
    public bool allowSameCategoryNeighbors;
}
