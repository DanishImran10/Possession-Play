using System;
using UnityEngine;

public class LobbyController : MonoBehaviour
{
    [SerializeField] private MatchmakingManager _matchmakingManager;
    [SerializeField] private NetworkGameController _networkGameController;
    [SerializeField] private LobbyUIController _lobbyUIController;

    private MatchmakingStatus _currentStatus = MatchmakingStatus.Cancelled;

    public event Action<MatchmakingStatus> onMatchmakingStatusChange;

    private void Start()
    {
#if !UNITY_SERVER
        _lobbyUIController.Initialize(this);

        _matchmakingManager.OnStatusChanged += MatchmakingStatusChanged;
        _networkGameController.onServerConnectionLost += ServerConnectionLost;
#endif
    }

    public void FindMatch()
    {
#if !UNITY_SERVER
        _ = _matchmakingManager.StartMatchmakingAsync();
#endif
    }

    public void CancelMatch()
    {
#if !UNITY_SERVER
        if (_matchmakingManager.IsSearching)
        {
            _ = _matchmakingManager.CancelMatchmakingAsync();
            return;
        }

        // A match was already found, so there is no ticket left to cancel. Leave the server instead
        MatchmakingStatusChanged(MatchmakingStatus.Cancelled);
        _networkGameController.DisconnectFromServer();
#endif
    }

    private void MatchmakingStatusChanged(MatchmakingStatus status)
    {
        _currentStatus = status;
        onMatchmakingStatusChange?.Invoke(status);
    }

    private void ServerConnectionLost()
    {
        // Ignore the disconnection caused by the player cancelling
        if (_currentStatus == MatchmakingStatus.Connecting)
            MatchmakingStatusChanged(MatchmakingStatus.Failed);
    }

    private void OnDestroy()
    {
#if !UNITY_SERVER
        if (_matchmakingManager != null)
            _matchmakingManager.OnStatusChanged -= MatchmakingStatusChanged;
        if (_networkGameController != null)
            _networkGameController.onServerConnectionLost -= ServerConnectionLost;
#endif
    }
}
