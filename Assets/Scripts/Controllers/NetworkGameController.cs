using UnityEngine.UI;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class NetworkGameController : MonoBehaviour
{
    [SerializeField] private Button _startServer;
    [SerializeField] private Button _startHost;
    [SerializeField] private Button _startClient;

    private int numberOfPlayers = 2;

    private void Start()
    {
        _startServer.onClick.AddListener(() =>
            NetworkManager.Singleton.StartServer());
        _startHost.onClick.AddListener(() =>
            NetworkManager.Singleton.StartHost());
        _startClient.onClick.AddListener(() =>
            NetworkManager.Singleton.StartClient());

        NetworkManager.Singleton.OnClientConnectedCallback += (ulong clientId) =>
        {
            Debug.Log($"Client {clientId} connected!");

            if (!NetworkManager.Singleton.IsServer)
                return;

            if (NetworkManager.Singleton.ConnectedClients.Count == numberOfPlayers)
                NetworkManager.Singleton.SceneManager.LoadScene("Gameplay", LoadSceneMode.Single);
        };

        NetworkManager.Singleton.OnClientDisconnectCallback += (ulong clientId) =>
        {
            Debug.Log($"Client {clientId} disconnected!");
        };
    }

}
