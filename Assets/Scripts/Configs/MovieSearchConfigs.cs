using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/MovieSearchConfigs")]
public class MovieSearchConfigs : ScriptableObject
{
    public int showMovieResultsCount;
    public float inputDebounceTime;
    public string moviePosterSizeFormat;
    [Min(1)] public int posterCacheMaxMemoryInMB;
    public int showTileOptionsCount;
}
