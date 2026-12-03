using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MovieDataConfigs))]
public class MovieDataConfigsEditor : Editor
{
    private const string ImportedImagesFolder = "Assets/ImportedPeople";

    private Dictionary<MovieCategory, Dictionary<int, EntrySnapshot>>
        _previousEntries;

    private class EntrySnapshot
    {
        public int Id;
        public string Name;
        public string ImagePath;
        public Sprite ProfileImage;
    }

    private void OnEnable()
    {
        _previousEntries = CaptureEntries();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Unity draws everything, including your custom PropertyDrawer
        DrawDefaultInspector();

        serializedObject.ApplyModifiedProperties();

        // Detect removals after all serialized changes are applied
        DetectRemovedEntries();
    }

    private Dictionary<MovieCategory, Dictionary<int, EntrySnapshot>>
        CaptureEntries()
    {
        var snapshot =
            new Dictionary<MovieCategory, Dictionary<int, EntrySnapshot>>();

        MovieDataConfigs config = (MovieDataConfigs)target;

        if (config.DataByCategoryArray == null)
            return snapshot;

        foreach (DataByCategory categoryData in config.DataByCategoryArray)
        {
            if (categoryData == null || categoryData.data == null)
                continue;

            var entries = new Dictionary<int, EntrySnapshot>();

            foreach (MovieDataEntry entry in categoryData.data)
            {
                if (entry == null)
                    continue;

                entries[entry.Id] = new EntrySnapshot
                {
                    Id = entry.Id,
                    Name = entry.Name,
                    ImagePath = entry.ImagePath,
                    ProfileImage = entry.ProfileImage
                };
            }

            snapshot[categoryData.category] = entries;
        }

        return snapshot;
    }

    private void DetectRemovedEntries()
    {
        var currentEntries = CaptureEntries();

        foreach (var categoryGroup in _previousEntries)
        {
            MovieCategory category = categoryGroup.Key;

            foreach (var previousEntry in categoryGroup.Value)
            {
                int id = previousEntry.Key;

                bool stillExists =
                    currentEntries.TryGetValue(category, out var entries)
                    && entries.ContainsKey(id);

                if (!stillExists)
                {
                    EntrySnapshot removed = previousEntry.Value;

                    OnEntryRemoved(
                        category,
                        removed.Id,
                        removed.Name,
                        removed.ImagePath,
                        removed.ProfileImage
                    );
                }
            }
        }

        // Update snapshot for the next Inspector update
        _previousEntries = currentEntries;
    }

    private void OnEntryRemoved(
        MovieCategory category,
        int id,
        string name,
        string imagePath,
        Sprite profileImage)
    {
        Debug.Log(
            $"Removed entry: {category}, Name: {name} | ID: {id}"
        );

        if (category == MovieCategory.Actor || category == MovieCategory.Director)
            AssetDatabase.DeleteAsset(imagePath);
    }
}