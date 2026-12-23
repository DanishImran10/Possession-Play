using System;
using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameController : NetworkBehaviour
{
    private const string LobbySceneName = "Lobby";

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
    private bool _isReturningToLobby;
    private Coroutine _timerRoutine;
    private int _readyClientsCount;

    public event Action<bool, string[]> onHexSelectedOrDeselected;
    public event Action<NetworkList<PlayerData>> onTimerChange;
    public event Action<NetworkList<PlayerData>> onScoreChange;
    public event Action<Turn, bool> onTurnChange;
    public event Action onClaimFailure;
    public event Action onTurnMissed;
    public event Action onGameConclusion;
    public event Action onRoomAbandoned;
    public event Action<PlayerState> onRematchStatusChange;
    public event Action onRematch;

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
            _uIController.Initialize(this, _searchController, _posterCache, _movieSearchConfigs, _hexGridConfigs, _moviePuzzleConfigs);

            OnTurnChange();
        }

        _currentPlayer.OnValueChanged += CurrentPlayer_OnValueChanged;
        _playersDataList.OnListChanged += PlayersDataList_OnListChanged;

        if (IsClient)
            PingReadyStatus();
    }

    private void PingReadyStatus()
    {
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

                int clientPlayerDataIndex = GetPlayerDataIndex(clientId);
                _playersDataList[clientPlayerDataIndex] = _playersDataList[clientPlayerDataIndex].UpdatePlayerState(PlayerState.Playing);
                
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
            PlayerData playerData = new PlayerData(clientPlayer.player, clientPlayer.player.ToString(), 0, 
                _gameplayConfigs.eachTurnTimeInSecs, PlayerState.Initializing);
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

        if (prevValue.playerState != currentValue.playerState)
        {
            //If local client's state changed
            if (_clientPlayerIdsList[GetClientPlayerIndex(NetworkManager.Singleton.LocalClientId)].player == prevValue.player)
            {
                if (currentValue.playerState == PlayerState.Rematching || currentValue.playerState == PlayerState.Waiting)
                    RematchStatusChanged();
            }
        }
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
    public void UnselectTile() => UnselectCurrentTile(_currentPlayer.Value);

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

    private int GetPlayerDataIndex(ulong clientId)
    {
        int clientPlayerIndex = GetClientPlayerIndex(clientId);
        Turn player = _clientPlayerIdsList[clientPlayerIndex].player;
        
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
        {
            _hasGameConcluded = true;

            for (int i = 0; i < _playersDataList.Count; i++)
                _playersDataList[i].UpdatePlayerState(PlayerState.Waiting);

            OnGameConcludedClientRpc();
        }
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void OnGameConcludedClientRpc()
    {
        onGameConclusion?.Invoke();
    }

    public void ReturnToLobby()
    {
        if (_isReturningToLobby)
            return;

        if (NetworkManager.Singleton.IsListening)
            ReturnToLobbyServerRpc();
        else
            ReturnToLobbyScene();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ReturnToLobbyServerRpc(RpcParams rpcParams = default)
    {
        // Validate if the match has ended
        if (!_hasGameConcluded)
            return;

        int returningClientPlayerDataIndex = GetPlayerDataIndex(rpcParams.Receive.SenderClientId);
        _playersDataList[returningClientPlayerDataIndex] = _playersDataList[returningClientPlayerDataIndex].UpdatePlayerState(PlayerState.Lobbying);

        // Sent as an RPC because a NetworkList change waits for the next network tick,
        // by which time the host has already unloaded this scene (or the server has shut down)
        PlayerReturnedToLobbyClientRpc(rpcParams.Receive.SenderClientId);
#if UNITY_SERVER
        ServerLifecycleController.OnServerShutdown();
#endif
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void PlayerReturnedToLobbyClientRpc(ulong returningClientId)
    {
        if (returningClientId == NetworkManager.Singleton.LocalClientId)
            ReturnToLobbyScene();
        else
            RoomAbandonedByOtherClient();
    }

    private void ReturnToLobbyScene()
    {
        if (_isReturningToLobby)
            return;

        _isReturningToLobby = true;
        StartCoroutine(ReturnToLobbySceneRoutine());
    }

    private IEnumerator ReturnToLobbySceneRoutine()
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        if (networkManager != null)
        {
            // Shutdown completes at the end of the frame, after the queued RPCs have been sent to the other client
            networkManager.Shutdown();
            yield return new WaitWhile(() => networkManager != null && networkManager.IsListening);

            // The lobby scene has its own NetworkManager, so the persistent one must not outlive this scene
            if (networkManager != null)
                Destroy(networkManager.gameObject);
        }

        SceneManager.LoadScene(LobbySceneName);
    }

    private void RoomAbandonedByOtherClient()
    {
        onRoomAbandoned?.Invoke();
    }

    public void ProposeOrCancelRematch()
    {
        RematchRequestServerRpc();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RematchRequestServerRpc(RpcParams rpcParams = default)
    {
        // Validate if the match has ended
        if (!_hasGameConcluded)
            return;

        int clientPlayerDataIndex = GetPlayerDataIndex(rpcParams.Receive.SenderClientId);

        // Toggle Rematching Status
        if (_playersDataList[clientPlayerDataIndex].playerState == PlayerState.Rematching)
            _playersDataList[clientPlayerDataIndex] = _playersDataList[clientPlayerDataIndex].UpdatePlayerState(PlayerState.Waiting);
        else
        {
            _playersDataList[clientPlayerDataIndex] = _playersDataList[clientPlayerDataIndex].UpdatePlayerState(PlayerState.Rematching);
            TryStartRematch();
        }
    }

    private void RematchStatusChanged()
    {
        ulong clientId = NetworkManager.Singleton.LocalClientId;
        PlayerState currentState = _playersDataList[GetPlayerDataIndex(clientId)].playerState;

        onRematchStatusChange?.Invoke(currentState);
    }

    private bool TryStartRematch()
    {
        foreach (var playerData in _playersDataList)
        {
            if (playerData.playerState != PlayerState.Rematching)
                return false;
        }

        StartRematch();
        return true;
    }

    private void StartRematch()
    {
        ServerCleanup();
        StartRematchClientRpc();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void StartRematchClientRpc()
    {
        Cleanup();
        
        onRematch?.Invoke();
        PingReadyStatus();
    }

    private void Cleanup()
    {
        _gridController.Cleanup();
    }

    private void ServerCleanup()
    {
        Cleanup();

        for (int i = 0; i < _playersDataList.Count; i++)
        {
            _playersDataList[i].UpdateScore(0);
            _playersDataList[i].UpdateTimer(_gameplayConfigs.eachTurnTimeInSecs);
            _playersDataList[i].UpdatePlayerState(PlayerState.Initializing);
        }

        _readyClientsCount = 0;
        _hasGameConcluded = false;

        _currentPlayer.Value = Turn.Player1;
    }
}

public enum Turn
{
    Player1,
    Player2,
}

public enum PlayerState
{
    Initializing,
    Playing,
    Waiting,
    Lobbying,
    Rematching,
}

public struct PlayerData : IEquatable<PlayerData>, INetworkSerializeByMemcpy
{
    public Turn player;
    public FixedString32Bytes name;
    public int score;
    public float timer;
    public PlayerState playerState;

    public PlayerData(Turn turn, string playerName, int playerScore, float time, PlayerState state)
    {
        player = turn;
        name = playerName;
        score = playerScore;
        timer = time;
        playerState = state;
    }

    public bool Equals(PlayerData other)
    {
        return player == other.player && name == other.name 
            && score == other.score && timer == other.timer
            && playerState == other.playerState;
    }

    public PlayerData UpdateScore(int score)
    {
        PlayerData data = new PlayerData(this.player, this.name.ToString(), score, this.timer, this.playerState);
        return data;
    }

    public PlayerData UpdateTimer(float timer)
    {
        PlayerData data = new PlayerData(this.player, this.name.ToString(), this.score, timer, this.playerState);
        return data;
    }

    public PlayerData UpdatePlayerState(PlayerState state)
    {
        PlayerData data = new PlayerData(this.player, this.name.ToString(), this.score, this.timer, state);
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