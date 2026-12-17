#if UNITY_SERVER
using UnityEngine;
using Unity.Netcode;
#endif

public static class ServerLifecycleController
{
#if UNITY_SERVER
    private static bool _isShuttingDown;

    public static void OnServerShutdown()
    {
        if (!_isShuttingDown)
            ShutdownServer();
    }

    private static void ShutdownServer()
    {
        _isShuttingDown = true;

        var networkManager = NetworkManager.Singleton;
        if (networkManager != null && networkManager.IsListening)
            networkManager.Shutdown();

        Application.Quit();
    }
#endif
}