using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

public class SearchController : MonoBehaviour
{
    private TMDBClient _tMDBClient;
    private MovieSearchConfigs _searchConfigs;
    private Coroutine _debouncingRoutine;
    private int _searchVersion;             //To always ensure showing up-to-date search results

    public event Action onInvalidInput;
    public event Action<MovieSearchResult[]> onSearchResultsReceived;

    public void Initialize(TMDBClient tMDBClient, MovieSearchConfigs searchConfigs)
    {
        _tMDBClient = tMDBClient;
        _searchConfigs = searchConfigs;
    }

    public void OnSearchFieldValueChanged(string input)
    {
        int currentVersion = ++_searchVersion;

        if (_debouncingRoutine != null)             //Restart the timer, if input received while debouncing
        {
            StopCoroutine(_debouncingRoutine);
            _debouncingRoutine = null;
        }

        if (string.IsNullOrWhiteSpace(input))       //Clean Up + Don't allow empty queries
        {
            onInvalidInput?.Invoke();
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

        onInvalidInput?.Invoke();

        if (searchResult == null)
            return;

        onSearchResultsReceived?.Invoke(searchResult);
    }

    public async Task<MovieData> FetchMovie(int movieId)
    {
        MovieData movieData = await _tMDBClient.GetMovieAsync(movieId);
        return movieData;
    }
}
