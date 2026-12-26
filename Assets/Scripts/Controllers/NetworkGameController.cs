using System;
using Unity.Netcode;
using Unity.Netcode.Transports.SinglePlayer;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class NetworkGameController : MonoBehaviour
{
    private const string GameplaySceneName = "Gameplay";
    private const ushort SecureProxyPort = 443;

    [Header("Debug Buttons (optional, only used by the Matchmaking scene)")]
    [SerializeField] private Button _startServer;
    [SerializeField] private Button _startHost;
    [SerializeField] private Button _startClient;
    [SerializeField] private Button _findMatch;
    [SerializeField] private Button _cancelMatch;

    [Header("References")]
    [SerializeField] private GameplayConfigs _gameplayConfigs;
    [SerializeField] private UnityTransport _unityTransport;
    [SerializeField] private SinglePlayerTransport _singlePlayerTransport;
    [SerializeField] private MatchmakingManager _matchmakingManager;

    [Header("Web Client")]
    [Tooltip("Host name only, e.g. possession-play-proxy.my-name.workers.dev. Used when the game is played on an https page.")]
    [SerializeField] private string _secureProxyHost;

#if UNITY_EDITOR
    [SerializeField] private bool _runAsSinglePlayer;
#endif

    private bool _isGameplaySceneLoading;

    public event Action onServerConnectionLost;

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

        // Nothing is rendered on the server, so running faster than the network tick only wastes its CPU
        Application.targetFrameRate = (int)NetworkManager.Singleton.NetworkConfig.TickRate;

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

    public bool ConnectToServer(string ip, ushort port, string sessionId)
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

        // Browsers only allow secure connections from https pages, which the game server can't accept on its own
        if (IsRunningOnSecurePage())
        {
            if (!TrySetSecureProxyConnection(ip, sessionId))
                return false;
        }
        else
        {
            _unityTransport.UseEncryption = false;
            _unityTransport.SetConnectionData(ip, port);

            Debug.Log($"Connecting to {ip}:{port}");
        }

        return TryRunClient();
    }

    // The URL is empty everywhere except in web builds
    private static bool IsRunningOnSecurePage()
    {
        return Application.absoluteURL.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    // The proxy finds the game server on its own by using the PlayFab session id in the path
    private bool TrySetSecureProxyConnection(string ip, string sessionId)
    {
        if (string.IsNullOrWhiteSpace(_secureProxyHost))
        {
            Debug.LogError("Secure proxy host is not set, can't connect from an https page.");
            return false;
        }

        if (!Guid.TryParse(sessionId, out _))
        {
            Debug.LogError($"Invalid session id: {sessionId}");
            return false;
        }

        string host = _secureProxyHost.Trim();

        // The transport needs a valid IP here, but the browser connects to the host name given in the client secrets
        _unityTransport.SetConnectionData(ip, SecureProxyPort);
        _unityTransport.ConnectionData.WebSocketPath = $"/{sessionId}";
        _unityTransport.UseEncryption = true;
        _unityTransport.SetClientSecrets(host);

        Debug.Log($"Connecting to wss://{host}/{sessionId}");

        return true;
    }

    public void DisconnectFromServer()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();
    }

    private void LoadGameplayScene()
    {
        if (_isGameplaySceneLoading)
            return;

        _isGameplaySceneLoading = true;
        NetworkManager.Singleton.SceneManager.LoadScene(GameplaySceneName, LoadSceneMode.Single);
    }

    private void SetNetworkTransport(NetworkTransport transport)
    {
        NetworkManager.Singleton.NetworkConfig.NetworkTransport = transport; 
    }

    private void InitializeButtons()
    {
        if (_startServer != null)
            _startServer.onClick.AddListener(() => TryRunServer());
        if (_startHost != null)
            _startHost.onClick.AddListener(() => TryRunHost());
        if (_startClient != null)
            _startClient.onClick.AddListener(() => TryRunClient());

#if !UNITY_SERVER
        if (_findMatch != null)
            _findMatch.onClick.AddListener(async() => await _matchmakingManager.StartMatchmakingAsync());
        if (_cancelMatch != null)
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

        if (!NetworkManager.Singleton.IsServer)
            onServerConnectionLost?.Invoke();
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
