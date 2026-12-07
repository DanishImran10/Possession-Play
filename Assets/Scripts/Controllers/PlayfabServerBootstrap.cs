
using UnityEngine;

#if UNITY_SERVER && ENABLE_PLAYFABSERVER_API
using System;
using PlayFab;
using PlayFab.MultiplayerAgent.Model;
using Unity.Netcode;
#endif

[DefaultExecutionOrder(100)]
public class PlayFabServerBootstrap : MonoBehaviour
{
    private const string GamePortName = "GameServer";

    [SerializeField]
    private NetworkGameController _networkGameController;

#if UNITY_SERVER && ENABLE_PLAYFABSERVER_API

    private void Start()
    {
        // Subscribe before initializing the GSDK.
        PlayFabMultiplayerAgentAPI.OnServerActiveCallback += OnServerActive;
        PlayFabMultiplayerAgentAPI.OnShutDownCallback += OnServerShutdown;
        PlayFabMultiplayerAgentAPI.OnAgentErrorCallback += OnAgentError;

        try
        {
            // Initialize the PlayFab GSDK.
            PlayFabMultiplayerAgentAPI.Start();

            // Retrieve the connection information supplied by PlayFab.
            GameServerConnectionInfo connectionInfo =
                PlayFabMultiplayerAgentAPI.GetGameServerConnectionInfo();

            if (connectionInfo?.GamePortsConfiguration == null)
                throw new Exception("No game port configuration received from PlayFab.");

            // Find our configured UDP port.
            GamePort gamePort = null;

            foreach (GamePort port in connectionInfo.GamePortsConfiguration)
            {
                if (string.Equals(
                    port.Name,
                    GamePortName,
                    StringComparison.OrdinalIgnoreCase))
                {
                    gamePort = port;
                    break;
                }
            }

            if (gamePort == null)
                throw new Exception($"PlayFab port '{GamePortName}' was not found.");

            // Start NGO using the allocated server listening port.
            if (!_networkGameController.StartDedicatedServer(
                gamePort.ServerListeningPort))
            {
                throw new Exception("NGO dedicated server failed to start.");
            }

            // Tell PlayFab that the server is ready for allocation.
            PlayFabMultiplayerAgentAPI.ReadyForPlayers();

            Debug.Log(
                $"PlayFab server ready. Listening on UDP port " +
                $"{gamePort.ServerListeningPort}. " +
                $"External port: {gamePort.ClientConnectionPort}"
            );
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }

            Application.Quit();
        }
    }

    private void OnServerActive()
    {
        Debug.Log("PlayFab has allocated this server to a session.");

        // We'll handle the allocated match/player information here
        // when we integrate Matchmaker.
    }

    private void OnServerShutdown()
    {
        Debug.LogWarning("PlayFab requested server shutdown.");

        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        Application.Quit();
    }

    private void OnAgentError(string error)
    {
        Debug.LogError($"PlayFab agent communication error: {error}");
    }

    private void OnDestroy()
    {
        PlayFabMultiplayerAgentAPI.OnServerActiveCallback -= OnServerActive;
        PlayFabMultiplayerAgentAPI.OnShutDownCallback -= OnServerShutdown;
        PlayFabMultiplayerAgentAPI.OnAgentErrorCallback -= OnAgentError;
    }
#endif
}
