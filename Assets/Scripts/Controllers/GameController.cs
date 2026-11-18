using System;
using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class GameController : NetworkBehaviour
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
    private NetworkList<PlayerData> _playersDataList = new();
    private bool _hasGameConcluded;
    private Coroutine _timerRoutine;
    private int _readyClientsCount;

    public event Action<bool, string[]> onHexSelectedOrDeselected;
    public event Action<NetworkList<PlayerData>> onTimerChange;
    public event Action<NetworkList<PlayerData>> onScoreChange;

    protected override void OnInSceneObjectsSpawned()
    {
        base.OnInSceneObjectsSpawned();

        if (IsServer)
        {
            InitializePlayerData();
            _puzzleGenerator = new PuzzleGenerator(_movieDataConfigs, _moviePuzzleConfigs);
        }

        _tMDBClient = new TMDBClient(_accessToken);
        _gridController.Initialize(_puzzleGenerator, _moviePuzzleConfigs, _hexGridConfigs, _hexTileViewConfigs);

        if (IsClient)
        {
            _inputController.Initialize(_camera, this);
            _posterCache.Initialize(_tMDBClient, _movieSearchConfigs);
            _searchController.Initialize(_tMDBClient, _movieSearchConfigs);
            _uIController.Initialize(this, _searchController, _posterCache, _movieSearchConfigs);
        }

        _playersDataList.OnListChanged += _playersDataList_OnListChanged;

        if (IsClient)
            PingReadyStatusServerRpc();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void PingReadyStatusServerRpc(RpcParams rpcParams = default)
    {
        var clientId = rpcParams.Receive.SenderClientId;
        foreach (var id in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (id == clientId)
            {
                _readyClientsCount++;
                
                if (_readyClientsCount == NetworkManager.Singleton.ConnectedClientsList.Count)
                    LoadGame();

                return;
            }
        }
    }

    private void LoadGame()
    {
        if (IsServer)
            _currentPlayer = Turn.Player1;
        
        _gridController.LoadGame(_currentPlayer);

        if (IsServer)
            _timerRoutine = StartCoroutine(TurnTimerRoutine());
    }

    private void InitializePlayerData()
    {
        for (int i = 0; i < _gameplayConfigs.numberOfPlayers; i++)
        {
            Turn turn = i == 0 ? Turn.Player1 : Turn.Player2;
            PlayerData playerData = new PlayerData(turn, turn.ToString(), 0, _gameplayConfigs.eachTurnTimeInSecs);
            _playersDataList.Add(playerData);
        }
    }    

    private void _playersDataList_OnListChanged(NetworkListEvent<PlayerData> changeEvent)
    {
        if (!IsClient)
            return;

        PlayerData prevValue = changeEvent.PreviousValue;
        PlayerData currentValue = changeEvent.Value;

        if (prevValue.score != currentValue.score)
            onScoreChange?.Invoke(_playersDataList);
        if (prevValue.timer != currentValue.timer)
            onTimerChange?.Invoke(_playersDataList);
    }

    public void InputClickReceived(Vector3 position)
    {
        _gridController.TrySelectingTile(position, _currentPlayer.Value, (isHexSelected) =>
        {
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
        });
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
        int playerDataIndex = GetPlayerDataIndex(_currentPlayer);
        _playersDataList[playerDataIndex] = _playersDataList[playerDataIndex].UpdateTimer(_gameplayConfigs.eachTurnTimeInSecs);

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

    public NetworkList<PlayerData> GetPlayersDataList() => _playersDataList;

    private int GetPlayerDataIndex(Turn player)
    {
        for (int i = 0; i < _playersDataList.Count; i++)
        {
            if (_playersDataList[i].player == player)
                return i;
        }
        return -1;
    }

    private IEnumerator TurnTimerRoutine()
    {
        int playerDataIndex = GetPlayerDataIndex(_currentPlayer);
        while (_playersDataList[playerDataIndex].timer >= 0)
        {
            float timer = _playersDataList[playerDataIndex].timer - Time.deltaTime;
            _playersDataList[playerDataIndex] = _playersDataList[playerDataIndex].UpdateTimer(timer);
            yield return null;
        }

        ChangePlayerTurn();
    }

    private void UpdatePlayerScores()
    {
        for (int i = 0; i < _playersDataList.Count; i++)
        {
            int score = _gridController.GetPlayerScore(_playersDataList[i].player);
            _playersDataList[i] = _playersDataList[i].UpdateScore(score);
        }

        int totalScore = 0;
        foreach (var playerData in _playersDataList)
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

public struct PlayerData : IEquatable<PlayerData>, INetworkSerializeByMemcpy
{
    public Turn player;
    public FixedString32Bytes name;
    public int score;
    public float timer;

    public PlayerData(Turn turn, string playerName, int playerScore, float time)
    {
        player = turn;
        name = playerName;
        score = playerScore;
        timer = time;
    }

    public bool Equals(PlayerData other)
    {
        return player == other.player && name == other.name 
            && score == other.score && timer == other.timer;
    }

    public PlayerData UpdateScore(int score)
    {
        PlayerData data = new PlayerData(this.player, this.name.ToString(), score, this.timer);
        return data;
    }

    public PlayerData UpdateTimer(float timer)
    {
        PlayerData data = new PlayerData(this.player, this.name.ToString(), this.score, timer);
        return data;
    }
}