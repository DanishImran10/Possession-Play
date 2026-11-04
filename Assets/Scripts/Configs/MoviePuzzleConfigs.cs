using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/MoviePuzzleConfigs")]
public class MoviePuzzleConfigs : ScriptableObject
{
    public QuantityByCategory[] sizeByCategories;

    public int GetGridSize()
    {
        int totalSize = 0;
        foreach (var element in sizeByCategories)
            totalSize += element.quantity;
        return totalSize;
    }
}


[System.Serializable]
public class QuantityByCategory
{
    public MovieCategory category;
    public int quantity;
}

public enum MovieCategory
{
    Actor,
    Director,
    ReleaseDecade,
    Genre
}
