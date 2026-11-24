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

    private void Start()
    {
        _startServer.onClick.AddListener(() =>
            NetworkManager.Singleton.StartServer());

        _startHost.onClick.AddListener(() =>
        {
#if UNITY_EDITOR
            NetworkManager.Singleton.NetworkConfig.NetworkTransport = _runAsSinglePlayer ? _singlePlayerTransport : _unityTransport;
#else
            NetworkManager.Singleton.NetworkConfig.NetworkTransport = _unityTransport;
#endif
            NetworkManager.Singleton.StartHost();
        });

        _startClient.onClick.AddListener(() =>
            NetworkManager.Singleton.StartClient());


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
        NetworkManager.Singleton.SceneManager.LoadScene("Gameplay", LoadSceneMode.Single);
    }
}
