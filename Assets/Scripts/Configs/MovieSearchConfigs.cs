using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/MovieSearchConfigs")]
public class MovieSearchConfigs : ScriptableObject
{
    public int showResultsCount;
    public float inputDebounceTime;
    public string moviePosterSizeFormat;
}
