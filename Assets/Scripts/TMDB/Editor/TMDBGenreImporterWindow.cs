
using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

public class TMDBGenreImporterWindow : EditorWindow
{
    private const string GenreEndpoint =
        "https://api.themoviedb.org/3/genre/movie/list?language=en-US";

    [SerializeField] private MovieDataConfigs _targetAsset;

    private string _accessToken;
    private TMDBGenre[] _fetchedGenres = Array.Empty<TMDBGenre>();

    private Vector2 _windowScrollPosition;

    private bool _isFetching;
    private string _statusMessage;

    [MenuItem("Tools/Possession/TMDB Genre Importer")]
    private static void OpenWindow()
    {
        GetWindow<TMDBGenreImporterWindow>("TMDB Genre Importer");
    }

    private void OnGUI()
    {
        _windowScrollPosition = EditorGUILayout.BeginScrollView(
            _windowScrollPosition
        );

        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField(
            "TMDB Genre Importer",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Fetch the complete movie genre list from TMDB " +
            "and import it into your MoviePuzzleConfigs asset.",
            MessageType.Info
        );

        EditorGUILayout.Space(8);

        _targetAsset = (MovieDataConfigs)EditorGUILayout.ObjectField(
            "Target Config",
            _targetAsset,
            typeof(MovieDataConfigs),
            false
        );

        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField(
            "TMDB Read Access Token",
            EditorStyles.boldLabel
        );

        _accessToken = EditorGUILayout.PasswordField(_accessToken);

        EditorGUILayout.HelpBox(
            "Your token is only held in this EditorWindow while it is open. " +
            "It is not written into the ScriptableObject.",
            MessageType.None
        );

        EditorGUILayout.Space(8);

        using (new EditorGUI.DisabledScope(
                   _isFetching ||
                   _targetAsset == null ||
                   string.IsNullOrWhiteSpace(_accessToken)))
        {
            if (GUILayout.Button(
                    "Fetch Genres From TMDB",
                    GUILayout.Height(30)))
            {
                FetchGenres();
            }
        }

        if (_isFetching)
        {
            EditorGUILayout.HelpBox(
                "Fetching genres from TMDB...",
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

        DrawFetchedGenres();

        EditorGUILayout.EndScrollView();
    }

    private void DrawFetchedGenres()
    {
        if (_fetchedGenres == null || _fetchedGenres.Length == 0)
            return;

        EditorGUILayout.Space(12);

        EditorGUILayout.LabelField(
            $"Fetched Genres ({_fetchedGenres.Length})",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space(4);

        foreach (TMDBGenre genre in _fetchedGenres)
        {
            EditorGUILayout.BeginHorizontal("box");

            EditorGUILayout.LabelField(
                genre.Name,
                GUILayout.ExpandWidth(true)
            );

            EditorGUILayout.LabelField(
                $"ID: {genre.Id}",
                GUILayout.Width(80)
            );

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space(8);

        using (new EditorGUI.DisabledScope(
                   _targetAsset == null ||
                   _isFetching))
        {
            if (GUILayout.Button(
                    "Import Genres Into ScriptableObject",
                    GUILayout.Height(30)))
            {
                ImportGenres();
            }
        }
    }

    private async void FetchGenres()
    {
        if (_isFetching)
            return;

        _isFetching = true;
        _fetchedGenres = Array.Empty<TMDBGenre>();
        _statusMessage = string.Empty;

        try
        {
            _fetchedGenres = await GetGenresAsync();

            _statusMessage =
                $"Successfully fetched {_fetchedGenres.Length} genres.";
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            _statusMessage =
                $"Failed to fetch genres: {exception.Message}";
        }
        finally
        {
            _isFetching = false;
            Repaint();
        }
    }

    private async Task<TMDBGenre[]> GetGenresAsync()
    {
        using (UnityWebRequest request = UnityWebRequest.Get(GenreEndpoint))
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
                    $"TMDB request failed. " +
                    $"HTTP Status: {request.responseCode}. " +
                    $"Error: {request.error}\n" +
                    $"Response: {request.downloadHandler.text}"
                );
            }

            TMDBGenreListResponse response =
                JsonUtility.FromJson<TMDBGenreListResponse>(
                    request.downloadHandler.text
                );

            if (response == null || response.genres == null)
            {
                throw new Exception(
                    "TMDB returned an invalid genre response."
                );
            }

            return response.genres;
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

    private void ImportGenres()
    {
        if (_targetAsset == null || _fetchedGenres.Length == 0)
            return;

        bool confirmed = EditorUtility.DisplayDialog(
            "Import Genres",
            "This will replace the existing Genres array in your " +
            "MoviePuzzleConfigs asset.\n\nContinue?",
            "Import",
            "Cancel"
        );

        if (!confirmed)
            return;

        Undo.RecordObject(
            _targetAsset,
            "Import TMDB Genres"
        );

        MovieDataEntry[] importedGenres =
            new MovieDataEntry[_fetchedGenres.Length];

        for (int i = 0; i < _fetchedGenres.Length; i++)
        {
            importedGenres[i] = new MovieDataEntry
            {
                Id = _fetchedGenres[i].Id,
                Name = _fetchedGenres[i].Name
            };
        }

        _targetAsset.GetDataByCategory(MovieCategory.Genre).data = importedGenres;

        EditorUtility.SetDirty(_targetAsset);
        AssetDatabase.SaveAssets();

        _statusMessage =
            $"Successfully imported {importedGenres.Length} genres " +
            $"into {_targetAsset.name}.";

        Debug.Log(
            $"TMDB Genre Importer: Imported {importedGenres.Length} genres " +
            $"into {_targetAsset.name}."
        );
    }

    // TMDB response DTOs

    [Serializable]
    private class TMDBGenreListResponse
    {
        public TMDBGenre[] genres;
    }

    [Serializable]
    private class TMDBGenre
    {
        public int id;
        public string name;

        public int Id => id;
        public string Name => name;
    }
}
