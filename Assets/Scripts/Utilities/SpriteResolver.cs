using System.Collections.Generic;
using UnityEngine;

public static class SpriteResolver
{
    private static readonly Dictionary<(MovieCategory, int), Sprite> _spritesDictionary = new();
    private static MovieDataConfigs _configs;

    public static void Initialize(MovieDataConfigs configs)
    {
        _configs = configs;

        RegisterSprites(MovieCategory.Actor);
        RegisterSprites(MovieCategory.Director);
        RegisterSprites(MovieCategory.Genre);
        RegisterSprites(MovieCategory.ReleaseDecade);
    }

    private static void RegisterSprites(MovieCategory category)
    {
        MovieDataEntry[] entries = _configs.GetDataByCategory(category).data;
        if (entries == null)
            return;

        foreach (MovieDataEntry entry in entries)
        {
            if (entry.ProfileImage == null)
                continue;

            _spritesDictionary[(category, entry.Id)] = entry.ProfileImage;
        }
    }

    public static bool TryGetSprite((MovieCategory category, int id) key, out Sprite sprite)
    {
        if (_spritesDictionary.TryGetValue((key.category, key.id), out sprite))
            return true;

        sprite = null;
        return false;
    }
}