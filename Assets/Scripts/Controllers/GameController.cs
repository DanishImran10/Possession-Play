using System;
using System.Collections;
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
    [SerializeField] private GameplayConfigs _gameplayConfigs;
    [SerializeField] private GridController _gridController;
    [SerializeField] private InputController _inputController;
    [SerializeField] private PosterCache _posterCache;
    [SerializeField] private UIController _uIController;
    [SerializeField] private SearchController _searchController;
    private TMDBClient _tMDBClient;
    private PuzzleGenerator _puzzleGenerator;
    private Turn _currentPlayer;
    private PlayerData[] _playersDataArray;
    private bool _hasGameConcluded;
    private Coroutine _timerRoutine;

    public event Action<bool, string[]> onHexSelectedOrDeselected;
    public event Action onTimerChange;
    public event Action onScoreChange;

    private void Awake()
    {
        _playersDataArray = new PlayerData[_gameplayConfigs.numberOfPlayers];
        for (int i = 0; i < _playersDataArray.Length; i++)
        {
            Turn turn = i == 0 ? Turn.Player1 : Turn.Player2;
            _playersDataArray[i] = new PlayerData(turn, turn.ToString(), _gameplayConfigs.eachTurnTimeInSecs);
        }

        _tMDBClient = new TMDBClient(_accessToken);
        _puzzleGenerator = new PuzzleGenerator(_movieDataConfigs, _moviePuzzleConfigs);
        _gridController.Initialize(_puzzleGenerator, _moviePuzzleConfigs, _hexGridConfigs, _hexTileViewConfigs);
        _inputController.Initialize(_camera, this);
        _posterCache.Initialize(_tMDBClient, _movieSearchConfigs);
        _searchController.Initialize(_tMDBClient, _movieSearchConfigs);
        _uIController.Initialize(this, _searchController, _posterCache, _movieSearchConfigs);
    }

    private void Start()
    {
        _currentPlayer = Turn.Player1;
        _gridController.LoadGame(_currentPlayer);
        
        _timerRoutine = StartCoroutine(TurnTimerRoutine());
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
        UpdatePlayerScores();
        ChangePlayerTurn();
    }

    public void UnselectCurrentHex()
    {
        _gridController.UnselectCurrentHex(_currentPlayer);
        onHexSelectedOrDeselected?.Invoke(false, null);
    }

    private void ChangePlayerTurn()
    {
        UnselectCurrentHex();

        //Restore current player's timer
        PlayerData playerData = GetPlayerData(_currentPlayer);
        playerData.timer = _gameplayConfigs.eachTurnTimeInSecs;

        if (_currentPlayer == Turn.Player1)
            _currentPlayer = Turn.Player2;
        else if (_currentPlayer == Turn.Player2)
            _currentPlayer = Turn.Player1;

        //Stop if timer's still running (in case when player completes his turn before time)
        if (_timerRoutine != null)
        {
            StopCoroutine(_timerRoutine);
            _timerRoutine = null;
        }

        if (!_hasGameConcluded)
            _timerRoutine = StartCoroutine(TurnTimerRoutine());
    }

    public PlayerData[] GetPlayersDataArray() => _playersDataArray;

    private PlayerData GetPlayerData(Turn player)
    {
        foreach (var playerData in _playersDataArray)
        {
            if (playerData.player == player)
                return playerData;
        }
        return null;
    }

    private IEnumerator TurnTimerRoutine()
    {
        PlayerData playerData = GetPlayerData(_currentPlayer);
        while (playerData.timer >= 0)
        {
            playerData.timer -= Time.deltaTime;
            onTimerChange?.Invoke();
            yield return null;
        }

        ChangePlayerTurn();
    }

    private void UpdatePlayerScores()
    {
        foreach (var playerData in _playersDataArray)
            playerData.score = _gridController.GetPlayerScore(playerData.player);

        onScoreChange?.Invoke();

        int totalScore = 0;
        foreach (var playerData in _playersDataArray)
            totalScore += playerData.score;

        if (totalScore == _moviePuzzleConfigs.GetGridSize())
            _hasGameConcluded = true;
    }
}

public enum Turn
{
    Player1,
    Player2,
}

public class PlayerData
{
    public Turn player;
    public string name;
    public int score;
    public float timer;

    public PlayerData(Turn turn, string playerName, float time)
    {
        player = turn;
        name = playerName;
        score = 0;
        timer = time;
    }
}