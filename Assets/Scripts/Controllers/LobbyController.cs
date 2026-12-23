using System;
using UnityEngine;

public class LobbyController : MonoBehaviour
{
    [SerializeField] private MatchmakingManager _matchmakingManager;
    [SerializeField] private RoomManager _roomManager;
    [SerializeField] private NetworkGameController _networkGameController;
    [SerializeField] private LobbyUIController _lobbyUIController;

    private MatchmakingStatus _currentStatus = MatchmakingStatus.Cancelled;

    private bool _hasFriendLeft;

    public event Action<MatchmakingStatus> onMatchmakingStatusChange;
    public event Action<RoomStatus> onRoomStatusChange;

    private void Start()
    {
#if !UNITY_SERVER
        _lobbyUIController.Initialize(this);

        _matchmakingManager.OnStatusChanged += MatchmakingStatusChanged;
        _roomManager.OnStatusChanged += RoomStatusChanged;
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

    public void CreateRoom()
    {
#if !UNITY_SERVER
        _ = _roomManager.CreateRoomAsync();
#endif
    }

    public void JoinRoom(string roomCode)
    {
#if !UNITY_SERVER
        _ = _roomManager.JoinRoomAsync(roomCode);
#endif
    }

    public void LeaveRoom()
    {
#if !UNITY_SERVER
        _roomManager.LeaveRoom();
#endif
    }

    public string GetRoomCode()
    {
#if !UNITY_SERVER
        return _roomManager.RoomCode;
#else
        return null;
#endif
    }

    private void MatchmakingStatusChanged(MatchmakingStatus status)
    {
        // The player is already being told that the friend left, which is what cancelled the matchmaking
        if (_hasFriendLeft)
        {
            _hasFriendLeft = status != MatchmakingStatus.Cancelled && status != MatchmakingStatus.Failed;
            return;
        }

        _currentStatus = status;

#if !UNITY_SERVER
        if (status == MatchmakingStatus.Connecting)
            _roomManager.SetMatchFound();
        else if (status == MatchmakingStatus.Cancelled || status == MatchmakingStatus.Failed)
            _roomManager.LeaveRoom();
#endif

        onMatchmakingStatusChange?.Invoke(status);
    }

#if !UNITY_SERVER
    private void RoomStatusChanged(RoomStatus status)
    {
        switch (status)
        {
            case RoomStatus.Ready:
                _ = _matchmakingManager.StartMatchmakingAsync(_roomManager.RoomId);
                break;
            case RoomStatus.FriendLeft:
                FriendLeftRoom();
                break;
            default:
                // The room is gone, so the friend can not be matched anymore
                if (_matchmakingManager.IsSearching)
                    FriendLeftRoom();
                else
                    onRoomStatusChange?.Invoke(status);
                break;
        }
    }

    private void FriendLeftRoom()
    {
        MatchmakingStatusChanged(MatchmakingStatus.FriendLeft);

        if (!_matchmakingManager.IsSearching)
            return;

        _hasFriendLeft = true;
        _ = _matchmakingManager.CancelMatchmakingAsync();
    }
#endif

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
        if (_roomManager != null)
            _roomManager.OnStatusChanged -= RoomStatusChanged;
        if (_networkGameController != null)
            _networkGameController.onServerConnectionLost -= ServerConnectionLost;
#endif
    }
}
