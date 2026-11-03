using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/MoviePuzzleConfigs")]
public class MoviePuzzleConfigs : ScriptableObject
{
    public MoviePersonData[] Actors;
    public MoviePersonData[] Directors;
    public MovieGenreData[] Genres;
    public int[] ReleaseDecades;
}

[System.Serializable]
public class MoviePersonData
{
    public int Id;
    public string Name;
}

[System.Serializable]
public class MovieGenreData
{
    public int Id;
    public string Name;
}
