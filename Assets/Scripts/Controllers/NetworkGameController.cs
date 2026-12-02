using UnityEngine.UI;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using Unity.Netcode.Transports.UTP;
using Unity.Netcode.Transports.SinglePlayer;

public class NetworkGameController : MonoBehaviour
{
    [SerializeField] private Button _startServer;
    [SerializeField] private Button _startHost;
    [SerializeField] private Button _startClient;
    [SerializeField] private GameplayConfigs _gameplayConfigs;
    [SerializeField] private UnityTransport _unityTransport;
    [SerializeField] private SinglePlayerTransport _singlePlayerTransport;

#if UNITY_EDITOR
    [SerializeField] private bool _runAsSinglePlayer;
#endif

    private bool _isGameplaySceneLoading;

    private void Start()
    {
#if UNITY_SERVER
        RunServer();
#else
        InitializeButtons();
#endif

        NetworkManager.Singleton.OnClientConnectedCallback += (ulong clientId) =>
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
        };

        NetworkManager.Singleton.OnClientDisconnectCallback += (ulong clientId) =>
        {
            Debug.Log($"Client {clientId} disconnected!");
        };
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
        _startServer.onClick.AddListener(() => RunServer());
        _startHost.onClick.AddListener(() => RunHost());
        _startClient.onClick.AddListener(() => RunClient());
    }

    private void RunServer()
    {
        SetNetworkTransport(_unityTransport);
        NetworkManager.Singleton.StartServer();
    }

    private void RunHost()
    {
#if UNITY_EDITOR
        SetNetworkTransport(_runAsSinglePlayer ? _singlePlayerTransport : _unityTransport);
#else
        SetNetworkTransport(_unityTransport);
#endif
        NetworkManager.Singleton.StartHost();
    }

    private void RunClient()
    {
        SetNetworkTransport(_unityTransport);
        NetworkManager.Singleton.StartClient();
    }
}
