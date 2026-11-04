using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

public class TMDBPersonImporterWindow : EditorWindow
{
    private const string BaseUrl = "https://api.themoviedb.org/3";

    private enum ImportCategory
    {
        Actors,
        Directors
    }

    [SerializeField] private MovieDataConfigs _targetAsset;
    [SerializeField] private ImportCategory _category;

    // This is deliberately not serialized or stored in the ScriptableObject.
    private string _accessToken;
    private string _namesInput = string.Empty;
    private readonly List<PersonSearchEntry> _searchEntries = new();
    private Vector2 _windowScrollPosition;
    private bool _isFetching;
    private string _statusMessage;

    [MenuItem("Tools/Possession/TMDB Person Importer")]
    private static void OpenWindow()
    {
        GetWindow<TMDBPersonImporterWindow>("TMDB Person Importer");
    }

    private void OnGUI()
    {
        _windowScrollPosition = EditorGUILayout.BeginScrollView(
            _windowScrollPosition
        );

        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField(
            "TMDB Person Importer",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Search TMDB for actors or directors, review the matching people, " +
            "and import their names and TMDB IDs into your MoviePuzzleConfigs asset.",
            MessageType.Info
        );

        EditorGUILayout.Space(8);

        _targetAsset = (MovieDataConfigs)EditorGUILayout.ObjectField(
            "Target Config",
            _targetAsset,
            typeof(MovieDataConfigs),
            false
        );

        _category = (ImportCategory)EditorGUILayout.EnumPopup(
            "Import Category",
            _category
        );

        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField("TMDB Read Access Token", EditorStyles.boldLabel);

        _accessToken = EditorGUILayout.PasswordField(
            _accessToken
        );

        EditorGUILayout.HelpBox(
            "Your token is only held in this EditorWindow while it is open. " +
            "It is not written into the ScriptableObject.",
            MessageType.None
        );

        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField(
            "Person Names (one per line)",
            EditorStyles.boldLabel
        );

        _namesInput = EditorGUILayout.TextArea(
            _namesInput,
            GUILayout.MinHeight(120)
        );

        EditorGUILayout.Space(8);

        using (new EditorGUI.DisabledScope(
                   _isFetching ||
                   _targetAsset == null ||
                   string.IsNullOrWhiteSpace(_accessToken) ||
                   string.IsNullOrWhiteSpace(_namesInput)))
        {
            if (GUILayout.Button("Fetch People From TMDB", GUILayout.Height(30)))
            {
                FetchPeople();
            }
        }

        if (_isFetching)
        {
            EditorGUILayout.HelpBox(
                "Fetching people from TMDB...",
                MessageType.Info
            );
        }

        if (!string.IsNullOrEmpty(_statusMessage))
        {
            EditorGUILayout.HelpBox(
                _statusMessage,
                MessageType.None
            );
        }

        DrawSearchResults();

        EditorGUILayout.EndScrollView();
    }

    private void DrawSearchResults()
    {
        if (_searchEntries.Count == 0)
            return;

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField(
            $"Search Results ({_searchEntries.Count})",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Review each match before importing. The selected candidate's " +
            "TMDB ID and name will be stored in your ScriptableObject.",
            MessageType.Info
        );


        foreach (PersonSearchEntry entry in _searchEntries)
        {
            DrawSearchEntry(entry);
        }

        EditorGUILayout.Space(8);

        using (new EditorGUI.DisabledScope(_targetAsset == null))
        {
            if (GUILayout.Button(
                    "Append Selected People",
                    GUILayout.Height(30)))
            {
                ImportSelectedPeople(append: true);
            }

            if (GUILayout.Button(
                    "Replace Category With Selected People",
                    GUILayout.Height(30)))
            {
                bool confirmed = EditorUtility.DisplayDialog(
                    "Replace Existing Data?",
                    $"This will replace all existing {_category} in the asset " +
                    "with the currently selected search results.\n\nContinue?",
                    "Replace",
                    "Cancel"
                );

                if (confirmed)
                {
                    ImportSelectedPeople(append: false);
                }
            }
        }
    }

    private void DrawSearchEntry(PersonSearchEntry entry)
    {
        EditorGUILayout.BeginVertical("box");

        EditorGUILayout.LabelField(
            entry.SearchName,
            EditorStyles.boldLabel
        );

        if (entry.Results == null || entry.Results.Length == 0)
        {
            EditorGUILayout.LabelField(
                "No matching people found.",
                EditorStyles.miniLabel
            );
        }
        else
        {
            string[] options = entry.Results
                .Select(BuildCandidateLabel)
                .ToArray();

            entry.SelectedIndex = EditorGUILayout.Popup(
                "Selected Match",
                Mathf.Clamp(entry.SelectedIndex, 0, options.Length - 1),
                options
            );

            TMDBPersonSearchResult selected =
                entry.Results[entry.SelectedIndex];

            EditorGUILayout.LabelField(
                $"TMDB ID: {selected.id}"
            );

            string knownFor = GetKnownForTitles(selected);

            if (!string.IsNullOrEmpty(knownFor))
            {
                EditorGUILayout.LabelField(
                    $"Known For: {knownFor}",
                    EditorStyles.wordWrappedMiniLabel
                );
            }
        }

        EditorGUILayout.EndVertical();
    }

    private async void FetchPeople()
    {
        if (_isFetching)
            return;

        _isFetching = true;
        _searchEntries.Clear();
        _statusMessage = string.Empty;

        try
        {
            string[] names = _namesInput
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(name => name.Trim())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];

                _statusMessage =
                    $"Searching {i + 1}/{names.Length}: {name}";

                Repaint();

                TMDBPersonSearchResult[] results =
                    await SearchPeopleAsync(name);

                // Filter out results that don't match the expected department.
                string expectedDepartment =
                    _category == ImportCategory.Actors
                        ? "Acting"
                        : "Directing";

                results = results
                    .Where(person =>
                        string.Equals(
                            person.known_for_department,
                            expectedDepartment,
                            StringComparison.OrdinalIgnoreCase
                        ))
                    .ToArray();

                _searchEntries.Add(
                    new PersonSearchEntry
                    {
                        SearchName = name,
                        Results = results,
                        SelectedIndex = 0
                    }
                );

                Repaint();
            }

            int foundCount = _searchEntries.Count(
                entry => entry.Results.Length > 0
            );

            _statusMessage =
                $"Finished. Found matches for {foundCount} of {names.Length} names.";
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            _statusMessage = $"Error: {exception.Message}";
        }
        finally
        {
            _isFetching = false;
            Repaint();
        }
    }

    private async Task<TMDBPersonSearchResult[]> SearchPeopleAsync(string name)
    {
        string encodedName = UnityWebRequest.EscapeURL(name);

        string url =
            $"{BaseUrl}/search/person?query={encodedName}&include_adult=false&language=en-US";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader(
                "Authorization",
                $"Bearer {_accessToken}"
            );

            request.SetRequestHeader(
                "accept",
                "application/json"
            );

            await SendRequestAsync(request);

            if (request.result != UnityWebRequest.Result.Success)
            {
                throw new Exception(
                    $"TMDB request failed for '{name}'. " +
                    $"HTTP Status: {request.responseCode}. " +
                    $"Error: {request.error}\n" +
                    $"Response: {request.downloadHandler.text}"
                );
            }

            TMDBPersonSearchResponse response =
                JsonUtility.FromJson<TMDBPersonSearchResponse>(
                    request.downloadHandler.text
                );

            if (response == null || response.results == null)
                return Array.Empty<TMDBPersonSearchResult>();

            return response.results;
        }
    }

    private static Task SendRequestAsync(UnityWebRequest request)
    {
        var completionSource = new TaskCompletionSource<bool>();

        UnityWebRequestAsyncOperation operation = request.SendWebRequest();

        operation.completed += _ =>
        {
            completionSource.TrySetResult(true);
        };

        if (operation.isDone)
        {
            completionSource.TrySetResult(true);
        }

        return completionSource.Task;
    }

    private static string BuildCandidateLabel(TMDBPersonSearchResult person)
    {
        string department = string.IsNullOrEmpty(person.known_for_department)
            ? "Unknown Department"
            : person.known_for_department;

        return $"{person.name} ({department}) — ID: {person.id}";
    }

    private static string GetKnownForTitles(TMDBPersonSearchResult person)
    {
        if (person.known_for == null)
            return string.Empty;

        return string.Join(
            ", ",
            person.known_for
                .Select(item =>
                    !string.IsNullOrEmpty(item.title)
                        ? item.title
                        : item.name
                )
                .Where(title => !string.IsNullOrEmpty(title))
        );
    }

    private void ImportSelectedPeople(bool append)
    {
        if (_targetAsset == null)
            return;

        List<MovieDataEntry> importedPeople = new();

        foreach (PersonSearchEntry entry in _searchEntries)
        {
            if (entry.Results == null || entry.Results.Length == 0)
                continue;

            int selectedIndex = Mathf.Clamp(
                entry.SelectedIndex,
                0,
                entry.Results.Length - 1
            );

            TMDBPersonSearchResult selected =
                entry.Results[selectedIndex];

            importedPeople.Add(
                new MovieDataEntry
                {
                    Id = selected.id,
                    Name = selected.name
                }
            );
        }

        if (importedPeople.Count == 0)
        {
            _statusMessage = "No people selected for import.";
            return;
        }

        Undo.RecordObject(
            _targetAsset,
            "Import TMDB People"
        );

        MovieDataEntry[] existingPeople =
            _category == ImportCategory.Actors
                ? _targetAsset.GetDataByCategory(MovieCategory.Actor).data
                : _targetAsset.GetDataByCategory(MovieCategory.Director).data;

        List<MovieDataEntry> finalPeople = append
            ? new List<MovieDataEntry>(existingPeople ?? Array.Empty<MovieDataEntry>())
            : new List<MovieDataEntry>();

        // Avoid importing the same TMDB person more than once.
        HashSet<int> existingIds = new(
            finalPeople.Select(person => person.Id)
        );

        foreach (MovieDataEntry person in importedPeople)
        {
            if (existingIds.Add(person.Id))
            {
                finalPeople.Add(person);
            }
        }

        if (_category == ImportCategory.Actors)
        {
            _targetAsset.GetDataByCategory(MovieCategory.Actor).data = finalPeople.ToArray();
        }
        else
        {
            _targetAsset.GetDataByCategory(MovieCategory.Director).data = finalPeople.ToArray();
        }

        EditorUtility.SetDirty(_targetAsset);
        AssetDatabase.SaveAssets();

        _statusMessage =
            $"Imported {finalPeople.Count} people into {_category}. " +
            $"New entries added: {finalPeople.Count - (append ? existingPeople?.Length ?? 0 : 0)}.";

        Debug.Log(
            $"TMDB Importer: Updated {_category} in {_targetAsset.name}."
        );
    }

    private class PersonSearchEntry
    {
        public string SearchName;
        public TMDBPersonSearchResult[] Results;
        public int SelectedIndex;
    }

    // TMDB response DTOs

    [Serializable]
    private class TMDBPersonSearchResponse
    {
        public int page;
        public TMDBPersonSearchResult[] results;
        public int total_pages;
        public int total_results;
    }

    [Serializable]
    private class TMDBPersonSearchResult
    {
        public int id;
        public string name;
        public string known_for_department;
        public TMDBKnownForItem[] known_for;
    }

    [Serializable]
    private class TMDBKnownForItem
    {
        public string title;
        public string name;
        public string media_type;
    }
}