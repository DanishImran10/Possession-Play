using Unity.Netcode;
using Unity.Netcode.Transports.SinglePlayer;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class NetworkGameController : MonoBehaviour
{
    [SerializeField] private Button _startServer;
    [SerializeField] private Button _startHost;
    [SerializeField] private Button _startClient;
    [SerializeField] private Button _findMatch;
    [SerializeField] private Button _cancelMatch;
    [SerializeField] private GameplayConfigs _gameplayConfigs;
    [SerializeField] private UnityTransport _unityTransport;
    [SerializeField] private SinglePlayerTransport _singlePlayerTransport;

#if !UNITY_SERVER
    [SerializeField] private MatchmakingManager _matchmakingManager;
#endif

#if UNITY_EDITOR
    [SerializeField] private bool _runAsSinglePlayer;
#endif

    private bool _isGameplaySceneLoading;

    private void Start()
    {
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

#if !UNITY_SERVER
        InitializeButtons();
#endif
    }

    public bool StartDedicatedServer(int serverListeningPort)
    {
        if (serverListeningPort < 1 || serverListeningPort > ushort.MaxValue)
        {
            Debug.LogError($"Invalid server port: {serverListeningPort}");
            return false;
        }

        // The server listens on all available network interfaces.
        _unityTransport.SetConnectionData(
            "0.0.0.0",
            (ushort)serverListeningPort,
            "0.0.0.0"
        );

        if (!TryRunServer())
        {
            Debug.LogError("Failed to start dedicated server!");
            return false;
        }

        Debug.Log($"Dedicated server started on port {serverListeningPort}");

        return true;
    }

    public bool ConnectToServer(string ip, ushort port)
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("NetworkManager not found.");
            return false;
        }

        if (NetworkManager.Singleton.IsListening)
        {
            Debug.LogWarning("NetworkManager is already listening.");
            return false;
        }

        _unityTransport.SetConnectionData(ip, port);
        
        Debug.Log($"Connecting to {ip}:{port}");

        return TryRunClient();
    }

    private void LoadGameplayScene()
    {
        if (_isGameplaySceneLoading)
            return;

        _isGameplaySceneLoading = true;
        NetworkManager.Singleton.SceneManager.LoadScene("Gameplay", LoadSceneMode.Single);
    }

    private void SetNetworkTransport(NetworkTransport transport)
    {
        NetworkManager.Singleton.NetworkConfig.NetworkTransport = transport; 
    }

    private void InitializeButtons()
    {
        _startServer.onClick.AddListener(() => TryRunServer());
        _startHost.onClick.AddListener(() => TryRunHost());
        _startClient.onClick.AddListener(() => TryRunClient());

#if !UNITY_SERVER
        _findMatch.onClick.AddListener(async() => await _matchmakingManager.StartMatchmakingAsync());
        _cancelMatch.onClick.AddListener(async () => await _matchmakingManager.CancelMatchmakingAsync());
#endif
    }

    private bool TryRunServer()
    {
        SetNetworkTransport(_unityTransport);
        if (!NetworkManager.Singleton.StartServer())
        {
            Debug.LogError("Failed to start server!");
            return false;
        }
        return true;
    }

    private bool TryRunHost()
    {
#if UNITY_EDITOR
        SetNetworkTransport(_runAsSinglePlayer ? _singlePlayerTransport : _unityTransport);
#else
        SetNetworkTransport(_unityTransport);
#endif
        if (!NetworkManager.Singleton.StartHost())
        {
            Debug.LogError("Failed to start host!");
            return false;
        }
        return true;
    }

    private bool TryRunClient()
    {
        SetNetworkTransport(_unityTransport);
        if (!NetworkManager.Singleton.StartClient())
        {
            Debug.LogError("Failed to start client!");
            return false;
        }
        return true;
    }

    private void OnClientConnected(ulong clientId)
    {
        Debug.Log($"Client {clientId} connected!");

        if (!NetworkManager.Singleton.IsServer)
            return;

#if UNITY_EDITOR
        if (_runAsSinglePlayer)
        {
            LoadGameplayScene();
            return;
        }
#endif

        if (NetworkManager.Singleton.ConnectedClients.Count == _gameplayConfigs.numberOfPlayers)
            LoadGameplayScene();
    }

    private void OnClientDisconnected(ulong clientId)
    {
        Debug.Log($"Client {clientId} disconnected!");
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }
    }
}
