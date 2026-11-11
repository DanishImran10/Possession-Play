using System;
using System.Collections.Generic;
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
    [SerializeField] private UIController _uIController;
    private TMDBClient _tmdbClient;
    private PuzzleGenerator _puzzleGenerator;
    private Turn _currentPlayer;

    private void Awake()
    {
        _tmdbClient = new TMDBClient(_accessToken);
        _puzzleGenerator = new PuzzleGenerator(_movieDataConfigs, _moviePuzzleConfigs);
        _gridController.Initialize(_puzzleGenerator, _moviePuzzleConfigs, _hexGridConfigs, _hexTileViewConfigs);
        _inputController.Initialize(_camera, this);
        _posterCache.Initialize(_tmdbClient, _movieSearchConfigs);
        _searchController.Initialize(this, _tmdbClient, _posterCache, _movieSearchConfigs);
        _uIController.Initialize(this);
    }

    private async void Start()
    {
        _currentPlayer = Turn.Player1;
        _gridController.LoadGame(_currentPlayer);
    }

    public void InputClickReceived(Vector3 position)
    {
        if (_gridController.TrySelectingTile(position, _currentPlayer))
        {
            ToggleSearchPanel(true);
        }
        else
            ToggleSearchPanel(false);
    }

    public void ValidateMovieSelection(MovieData movieData)
    {
        ToggleSearchPanel(false);

        List<int> successfulClaims = new();
        HexData selectedHex = _gridController.GetSelectedHex();

        if (CanClaimHex(selectedHex, movieData))
        {
            successfulClaims.Add(selectedHex.hexIndex);
            foreach (var hex in selectedHex.NeighborHexes)
            {
                if (CanClaimHex(hex, movieData))
                    successfulClaims.Add(hex.hexIndex);
            }
            _gridController.ClaimHexes(successfulClaims, _currentPlayer);
        }

        _gridController.UnselectCurrentHex(_currentPlayer);
        ChangePlayerTurn();
    }

    private bool CanClaimHex(HexData hex, MovieData movieData)
    {
        switch (hex.category)
        {
            default:
            case MovieCategory.Actor:
                foreach (var actor in movieData.Cast)
                {
                    if (actor.Id == hex.conditionId)
                        return true;
                }
                return false;
            case MovieCategory.Director:
                foreach (var director in movieData.Directors)
                {
                    if (director.Id == hex.conditionId)
                        return true;
                }
                return false;
            case MovieCategory.Genre:
                foreach (var genre in movieData.Genres)
                {
                    if (genre.Id == hex.conditionId)
                        return true;
                }
                return false;
            case MovieCategory.ReleaseDecade:
                string[] dateSplitString = movieData.ReleaseDate.Split('-');
                int releaseYear = Int32.Parse(dateSplitString[0]);
                return releaseYear >= hex.conditionId && releaseYear < hex.conditionId + 10;        //Within the Decade
        }
    }

    private void ChangePlayerTurn()
    {
        if (_currentPlayer == Turn.Player1)
            _currentPlayer = Turn.Player2;
        else if (_currentPlayer == Turn.Player2)
            _currentPlayer = Turn.Player1;
    }

    public void CloseSearchPanel()
    {
        _gridController.UnselectCurrentHex(_currentPlayer);
        ToggleSearchPanel(false);
    }

    public void ToggleSearchPanel(bool state)
    {
        _uIController.SetActiveSearchPanel(state);

        if (!state)
        {
            _searchController.CleanupSearch();
        }
    }
}

public enum Turn
{
    Player1,
    Player2,
}