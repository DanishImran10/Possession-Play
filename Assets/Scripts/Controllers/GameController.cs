using System;
using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class GameController : NetworkBehaviour
{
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
    private NetworkList<ClientPlayer> _clientPlayerIdsList = new();
    private NetworkList<PlayerData> _playersDataList = new();
    private NetworkVariable<Turn> _currentPlayer = new(Turn.Player1);
    private bool _hasGameConcluded;
    private Coroutine _timerRoutine;
    private int _readyClientsCount;

    public event Action<bool, string[]> onHexSelectedOrDeselected;
    public event Action<NetworkList<PlayerData>> onTimerChange;
    public event Action<NetworkList<PlayerData>> onScoreChange;
    public event Action<Turn, bool> onTurnChange;
    public event Action onClaimFailure;
    public event Action onTurnMissed;

    protected override void OnInSceneObjectsSpawned()
    {
        base.OnInSceneObjectsSpawned();

        if (IsServer)
        {
            AssignPlayerIdsToClients();
            InitializePlayerData();
            _puzzleGenerator = new PuzzleGenerator(_movieDataConfigs, _moviePuzzleConfigs);
        }

        _gridController.Initialize(_puzzleGenerator, _posterCache, _moviePuzzleConfigs, _hexGridConfigs, _hexTileViewConfigs, _movieDataConfigs);

        if (IsClient)
        {
            _tMDBClient = new TMDBClient(RemoteConfigController.Instance.GetRemoteConfigValue<string>("TMDB_API_KEY", ""));

            _inputController.Initialize(_camera, this);
            _posterCache.Initialize(_tMDBClient, _movieSearchConfigs);
            _searchController.Initialize(_tMDBClient, _movieSearchConfigs);
            _uIController.Initialize(this, _searchController, _posterCache, _movieSearchConfigs, _hexGridConfigs);

            OnTurnChange();
        }

        _currentPlayer.OnValueChanged += CurrentPlayer_OnValueChanged;
        _playersDataList.OnListChanged += PlayersDataList_OnListChanged;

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
        _gridController.LoadGame(_currentPlayer.Value);

        if (IsServer)
            _timerRoutine = StartCoroutine(TurnTimerRoutine());
    }

    private void AssignPlayerIdsToClients()
    {
        int _playerIdCount = 0;
        foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            Turn player = (Turn)_playerIdCount;
            _playerIdCount++;
            _clientPlayerIdsList.Add(new ClientPlayer(clientId, player));
        }
    }

    private void InitializePlayerData()
    {
        foreach (var clientPlayer in _clientPlayerIdsList)
        {
            PlayerData playerData = new PlayerData(clientPlayer.player, clientPlayer.player.ToString(), 0, _gameplayConfigs.eachTurnTimeInSecs);
            _playersDataList.Add(playerData);
        }
    }    

    private void CurrentPlayer_OnValueChanged(Turn previousValue, Turn newValue)
    {
        if (!IsClient)
            return;

        //If local client's turn just ended
        if (_clientPlayerIdsList[GetClientPlayerIndex(NetworkManager.Singleton.LocalClientId)].player == previousValue)
            UnselectCurrentTile(previousValue);

        OnTurnChange();
    }

    private void PlayersDataList_OnListChanged(NetworkListEvent<PlayerData> changeEvent)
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
        if (!IsPlayerTurn(NetworkManager.Singleton.LocalClientId))      //Client-side validation (weak security)
            return;

        bool isTileSelected = _gridController.TrySelectingTile(position, _currentPlayer.Value);
        
        string[] conditions = null;
        if (isTileSelected)
        {
            HexData currentHex = _gridController.GetSelectedHex();
            HexData[] neighbors = currentHex.NeighborHexes;
            int neighborsCount = neighbors.Length;

            conditions = new string[neighborsCount + 1];
            conditions[0] = currentHex.name;
            for (int i = 1; i < conditions.Length; i++)
                conditions[i] = neighbors[i - 1].name;
        }

        onHexSelectedOrDeselected?.Invoke(isTileSelected, conditions);
    }

    private void UnselectCurrentTile(Turn player)
    {
        _gridController.UnselectCurrentTile(player);
        onHexSelectedOrDeselected?.Invoke(false, null);
    }

    public void ValidateMovieSelection(MovieData movieData)
    {
        int selectedHexIndex = _gridController.GetSelectedHex().hexIndex;
        NetworkMovieData networkMovieData = new NetworkMovieData(movieData);
        ValidateMovieServerRpc(selectedHexIndex, networkMovieData);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ValidateMovieServerRpc(int selectedHexIndex, NetworkMovieData networkMovieData, RpcParams rpcParams = default)
    {
        if (!IsPlayerTurn(rpcParams.Receive.SenderClientId))
            return;

        MovieData movieData = new MovieData(networkMovieData);
        _gridController.ClaimHexes(selectedHexIndex, movieData, _currentPlayer.Value, (bool isClaimSuccessful) =>
        {
            if (!isClaimSuccessful)
                OnClaimFailClientRpc(RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));

            UpdatePlayerScores();
            ChangePlayerTurn();
        });
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void OnClaimFailClientRpc(RpcParams rpcParams)
    {
        onClaimFailure?.Invoke();
    }

    private void ChangePlayerTurn()
    {
        //Restore current player's timer
        int playerDataIndex = GetPlayerDataIndex(_currentPlayer.Value);
        _playersDataList[playerDataIndex] = _playersDataList[playerDataIndex].UpdateTimer(_gameplayConfigs.eachTurnTimeInSecs);

        if (_currentPlayer.Value == Turn.Player1)
            _currentPlayer.Value = Turn.Player2;
        else if (_currentPlayer.Value == Turn.Player2)
            _currentPlayer.Value = Turn.Player1;

        //Stop if timer's still running (in case when player completes his turn before time)
        if (_timerRoutine != null)
        {
            StopCoroutine(_timerRoutine);
            _timerRoutine = null;
        }

        if (!_hasGameConcluded)
            _timerRoutine = StartCoroutine(TurnTimerRoutine());
    }

    private void OnTurnChange()
    {
        if (!IsClient)
            return;

        onTurnChange?.Invoke(_currentPlayer.Value, IsPlayerTurn(NetworkManager.Singleton.LocalClientId));
    }

    private bool IsPlayerTurn(ulong clientId)
    {
        int index = GetClientPlayerIndex(clientId);
        return index != -1 && _currentPlayer.Value == _clientPlayerIdsList[index].player;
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

    private int GetClientPlayerIndex(ulong clientId)
    {
        for (int i = 0; i < _clientPlayerIdsList.Count; i++)
        {
            if (_clientPlayerIdsList[i].clientId == clientId) 
                return i;
        }
        return -1;
    }

    private ulong GetCurrentPlayerClientId()
    {
        for (int i = 0; i < _clientPlayerIdsList.Count; i++)
        {
            if (_clientPlayerIdsList[i].player == _currentPlayer.Value)
                return _clientPlayerIdsList[i].clientId;
        }
        return 0;
    }

    private IEnumerator TurnTimerRoutine()
    {
        int playerDataIndex = GetPlayerDataIndex(_currentPlayer.Value);
        while (_playersDataList[playerDataIndex].timer >= 0)
        {
            float timer = _playersDataList[playerDataIndex].timer - Time.deltaTime;
            _playersDataList[playerDataIndex] = _playersDataList[playerDataIndex].UpdateTimer(timer);
            yield return null;
        }

        ulong currentPlayerClientId = GetCurrentPlayerClientId();
        OnTurnMissedClientRpc(RpcTarget.Single(currentPlayerClientId, RpcTargetUse.Temp));

        ChangePlayerTurn();
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void OnTurnMissedClientRpc(RpcParams rpcParams)
    {
        onTurnMissed?.Invoke();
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

    public void UnselectTile() => UnselectCurrentTile(_currentPlayer.Value);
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

public struct ClientPlayer : IEquatable<ClientPlayer>, INetworkSerializeByMemcpy
{
    public ulong clientId;
    public Turn player;

    public ClientPlayer(ulong cId, Turn pId)
    {
        clientId = cId;
        player = pId;
    }

    public bool Equals(ClientPlayer other)
    {
        return clientId == other.clientId && player == other.player;
    }
}