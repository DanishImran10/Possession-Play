using System.Collections.Generic;

public static class ListExtensions
{
    /// <summary>
    /// Shuffles a list in-place using the Fisher-Yates algorithm.
    /// </summary>
    public static void Shuffle<T>(this IList<T> list)
    {
        int n = list.Count;
        while (n > 1)
        {
            n--;
            // UnityEngine.Random.Range is inclusive for min, exclusive for max
            int k = UnityEngine.Random.Range(0, n + 1);

            // Modern C# tuple swap syntax (allocates no memory)
            (list[k], list[n]) = (list[n], list[k]);
        }
    }
}