using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/MovieDataConfigs")]
public class MovieDataConfigs : ScriptableObject
{
    public DataByCategory[] DataByCategoryArray;

    public DataByCategory GetDataByCategory(MovieCategory category)
    {
        for (int i = 0; i < DataByCategoryArray.Length; i++)
        {
            if (category == DataByCategoryArray[i].category)
                return DataByCategoryArray[i];
        }
        return null;
    }
}

public enum MovieCategory
{
    Actor,
    Director,
    Genre,
    ReleaseDecade,
}

[System.Serializable]
public class DataByCategory
{
    public MovieCategory category;
    public MovieDataEntry[] data;
}

[System.Serializable]
public class MovieDataEntry
{
    public int Id;
    public string Name;
    public Sprite ProfileImage;
    public string ImagePath;
}
