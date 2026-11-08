using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class SearchController : MonoBehaviour
{
    [SerializeField] private TMP_InputField _searchField;
    [SerializeField] private MovieTile _movieTilePrefab;
    [SerializeField] private Transform _movieTilesParent;

    private TMDBClient _tMDBClient;
    private PosterCache _posterCache;
    private MovieSearchConfigs _searchConfigs;
    private MovieTile[] _movieTilesArray;
    private Coroutine _debouncingRoutine;
    private int _searchVersion;             //To always ensure showing up-to-date search results

    public void Initialize(TMDBClient tMDBClient, PosterCache posterCache, MovieSearchConfigs searchConfigs)
    {
        _searchField.onValueChanged.AddListener(OnValueChanged);

        _tMDBClient = tMDBClient;
        _posterCache = posterCache;
        _searchConfigs = searchConfigs;

        GenerateMovieTiles();
    }

    private void GenerateMovieTiles()
    {
        _movieTilesArray = new MovieTile[_searchConfigs.showResultsCount];
        for (int i = 0; i < _movieTilesArray.Length; i++)
        {
            MovieTile tile = Instantiate(_movieTilePrefab, _movieTilesParent);
            tile.Bind(this, _posterCache);
            SetActiveMovieTile(tile, false);
            _movieTilesArray[i] = tile;
        }
    }

    private void OnValueChanged(string input)
    {
        int currentVersion = ++_searchVersion;

        if (_debouncingRoutine != null)             //Restart the timer, if input received while debouncing
        {
            StopCoroutine(_debouncingRoutine);
            _debouncingRoutine = null;
        }

        if (string.IsNullOrWhiteSpace(input))       //Clean Up + Don't allow empty queries
        {
            DeactivateAllMovieTiles();
            return;
        }

        _debouncingRoutine = StartCoroutine(RunDebouncingTimer(input, currentVersion));
    }

    private IEnumerator RunDebouncingTimer(string input, int version)
    {
        yield return new WaitForSeconds(_searchConfigs.inputDebounceTime);

        _debouncingRoutine = null;

        SearchMovies(input, version);
    }

    private async void SearchMovies(string query, int version)
    {
        MovieSearchResult[] searchResult = await _tMDBClient.SearchMoviesAsync(query);

        if (version != _searchVersion)      //In case this api call returns older search data
            return;

        DeactivateAllMovieTiles();

        if (searchResult == null)
            return;

        int displayResultCount = Math.Min(_movieTilesArray.Length, searchResult.Length);
        for (int i = 0; i < displayResultCount; i++)
        {
            var movieSearchResult = searchResult[i];
            _movieTilesArray[i].Refresh(movieSearchResult.id, movieSearchResult.title, movieSearchResult.poster_path);
            SetActiveMovieTile(_movieTilesArray[i], true);
        }
    }

    public void MovieClicked(int movieId)
    {
        FetchMovie(movieId);
    }

    private async void FetchMovie(int movieId)
    {
        MovieData movieData = await _tMDBClient.GetMovieAsync(movieId);
        Debug.Log($"{movieData.Title}");
    }

    private void DeactivateAllMovieTiles()
    {
        foreach (MovieTile tile in _movieTilesArray)
            SetActiveMovieTile(tile, false);
    }

    private void SetActiveMovieTile(MovieTile tile, bool state) => tile.gameObject.SetActive(state);  
}
