using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/MovieSearchConfigs")]
public class MovieSearchConfigs : ScriptableObject
{
    public int showResultsCount;
    public float inputDebounceTime;
    public string moviePosterSizeFormat;
    
    [Min(1)] 
    public int maxMemoryMB;
    public int tileOptionsCount;
}
