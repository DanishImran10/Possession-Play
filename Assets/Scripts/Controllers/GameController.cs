using System;
using System.Threading.Tasks;
using UnityEngine;

public class GameController : MonoBehaviour
{
    [SerializeField] private string _accessToken;
    [SerializeField] private Camera _camera;
    [SerializeField] private MovieDataConfigs _movieDataConfigs;
    [SerializeField] private MoviePuzzleConfigs _moviePuzzleConfigs;
    [SerializeField] private HexGridConfigs _hexGridConfigs;
    [SerializeField] private HexTileViewConfigs _hexTileViewConfigs;
    [SerializeField] private MovieSearchConfigs _movieSearchConfigs;
    [SerializeField] private GridController _gridController;
    [SerializeField] private InputController _inputController;
    [SerializeField] private SearchController _searchController;
    [SerializeField] private PosterCache _posterCache;
    private TMDBClient _tmdbClient;
    private PuzzleGenerator _puzzleGenerator;
    private Turn _currentPlayer;

    private void Awake()
    {
        _currentPlayer = Turn.Player1;
        _tmdbClient = new TMDBClient(_accessToken);
        _puzzleGenerator = new PuzzleGenerator(_movieDataConfigs, _moviePuzzleConfigs);
        _gridController.Initialize(_puzzleGenerator, _moviePuzzleConfigs, _hexGridConfigs, _hexTileViewConfigs);
        _inputController.Initialize(_camera, this);
        _searchController.Initialize(_tmdbClient, _posterCache, _movieSearchConfigs);
        _posterCache.Initialize(_tmdbClient, _movieSearchConfigs);
    }

    private async void Start()
    {
        _gridController.LoadGame(_currentPlayer);

        //try
        //{
        //    await TestMovieAsync();
        //}
        //catch (Exception exception)
        //{
        //    Debug.LogException(exception);
        //}
    }

    public void InputClickReceived(Vector3 position)
    {
        if (_gridController.TrySelectingTile(position, _currentPlayer))
            ChangePlayerTurn();
    }

    private void ChangePlayerTurn()
    {
        if (_currentPlayer == Turn.Player1)
            _currentPlayer = Turn.Player2;
        else if (_currentPlayer == Turn.Player2)
            _currentPlayer = Turn.Player1;
    }

    private async Task TestMovieAsync()
    {
        MovieSearchResult[] results =
            await _tmdbClient.SearchMoviesAsync("Inception");

        if (results.Length == 0)
        {
            Debug.Log("No movies found.");
            return;
        }

        foreach (MovieSearchResult result in results)
        {
            Debug.Log(
                $"ID: {result.id}"
            );
        }

        MovieData movie =
            await _tmdbClient.GetMovieAsync(results[0].id);

        Debug.Log($"Title: {movie.Title}");
        Debug.Log($"Release date: {movie.ReleaseDate}");

        Debug.Log("Directors:");

        foreach (MoviePerson director in movie.Directors)
        {
            Debug.Log($"- {director.Name}");
        }

        Debug.Log("Cast:");

        foreach (MoviePerson actor in movie.Cast)
        {
            Debug.Log($"- {actor.Name}");
        }

        Debug.Log("Genres:");

        foreach (string genre in movie.Genres)
        {
            Debug.Log($"- {genre}");
        }
    }
}

public enum Turn
{
    Player1,
    Player2,
}