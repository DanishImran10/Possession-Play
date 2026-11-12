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
    [SerializeField] private PosterCache _posterCache;
    [SerializeField] private UIController _uIController;
    [SerializeField] private SearchController _searchController;
    private TMDBClient _tMDBClient;
    private PuzzleGenerator _puzzleGenerator;
    private Turn _currentPlayer;

    public event Action<bool, string[]> onHexSelectedOrDeselected;

    private void Awake()
    {
        _tMDBClient = new TMDBClient(_accessToken);
        _puzzleGenerator = new PuzzleGenerator(_movieDataConfigs, _moviePuzzleConfigs);
        _gridController.Initialize(_puzzleGenerator, _moviePuzzleConfigs, _hexGridConfigs, _hexTileViewConfigs);
        _inputController.Initialize(_camera, this);
        _posterCache.Initialize(_tMDBClient, _movieSearchConfigs);
        _searchController.Initialize(_tMDBClient, _movieSearchConfigs);
        _uIController.Initialize(this, _searchController, _posterCache, _movieSearchConfigs);
    }

    private async void Start()
    {
        _currentPlayer = Turn.Player1;
        _gridController.LoadGame(_currentPlayer);
    }

    public void InputClickReceived(Vector3 position)
    {
        bool isHexSelected = _gridController.TrySelectingTile(position, _currentPlayer);

        string[] conditions = null;
        if (isHexSelected)
        {
            HexData currentHex = _gridController.GetSelectedHex();
            HexData[] neighbors = currentHex.NeighborHexes;
            int neighborsCount = neighbors.Length;
            
            conditions = new string[neighborsCount + 1];
            conditions[0] = currentHex.displayName;
            for (int i = 1; i < conditions.Length; i++)
                conditions[i] = neighbors[i - 1].displayName;
        }
        onHexSelectedOrDeselected?.Invoke(isHexSelected, conditions);
    }

    public void ValidateMovieSelection(MovieData movieData)
    {
        _gridController.ClaimHexes(movieData, _currentPlayer);
        UnselectCurrentHex();
        ChangePlayerTurn();
    }

    public void UnselectCurrentHex()
    {
        _gridController.UnselectCurrentHex(_currentPlayer);
        onHexSelectedOrDeselected?.Invoke(false, null);
    }

    private void ChangePlayerTurn()
    {
        if (_currentPlayer == Turn.Player1)
            _currentPlayer = Turn.Player2;
        else if (_currentPlayer == Turn.Player2)
            _currentPlayer = Turn.Player1;
    }
}

public enum Turn
{
    Player1,
    Player2,
}