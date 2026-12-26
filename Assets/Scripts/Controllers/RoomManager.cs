using UnityEngine;

#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
#endif

// Lets friends find each other with a code. The room only brings the players together,
// the game server is still allocated by the Matchmaker once the room is full.
public class RoomManager : MonoBehaviour
{
    [SerializeField] private AuthenticationManager _authenticationManager;
    [SerializeField] private GameplayConfigs _gameplayConfigs;

#if !UNITY_SERVER
    private const string RoomName = "Private Room";

    // The Lobby service allows one read per second, and hides rooms that had no heartbeat for 30 seconds
    private const float PollIntervalInSecs = 2f;
    private const float HeartbeatIntervalInSecs = 15f;
    private const int MaxFailedPolls = 5;

    private CancellationTokenSource _roomCts;
    private bool _isMatchFound;

    public string RoomId { get; private set; }
    public string RoomCode { get; private set; }

    public event Action<RoomStatus> OnStatusChanged;

    public Task CreateRoomAsync()
    {
        return RunRoomAsync(RoomStatus.Creating, () => LobbyService.Instance.CreateLobbyAsync(
            RoomName,
            _gameplayConfigs.numberOfPlayers,
            new CreateLobbyOptions { IsPrivate = true }
        ));
    }

    public Task JoinRoomAsync(string roomCode)
    {
        return RunRoomAsync(RoomStatus.Joining, () => LobbyService.Instance.JoinLobbyByCodeAsync(roomCode));
    }

    public void LeaveRoom()
    {
        // The running room task removes the player from the room once it gets cancelled
        CancellationTokenSource roomCts = _roomCts;
        _roomCts = null;
        roomCts?.Cancel();
    }

    // Players leave the room when the Gameplay scene loads, which should not count as abandoning the friend
    public void SetMatchFound() => _isMatchFound = true;

    private async Task RunRoomAsync(RoomStatus openingStatus, Func<Task<Lobby>> openRoom)
    {
        if (_roomCts != null)
        {
            Debug.LogWarning("Already in a room.");
            return;
        }

        using var roomCts = new CancellationTokenSource();
        CancellationToken token = roomCts.Token;
        _roomCts = roomCts;
        _isMatchFound = false;

        Lobby room = null;
        RoomStatus closingStatus = RoomStatus.Failed;

        try
        {
            OnStatusChanged?.Invoke(openingStatus);

            await _authenticationManager.EnsureAuthenticatedAsync();
            token.ThrowIfCancellationRequested();

            await LeavePreviousRoomsAsync();
            token.ThrowIfCancellationRequested();

            room = await openRoom();
            token.ThrowIfCancellationRequested();

            RoomId = room.Id;
            RoomCode = room.LobbyCode;
            Debug.Log($"Entered room: {RoomId}");

            await MonitorRoomAsync(room, token);
            closingStatus = RoomStatus.FriendLeft;
        }
        catch (OperationCanceledException)
        {
            Debug.Log("Left the room.");
        }
        catch (Exception e)
        {
            closingStatus = GetFailedStatus(e);
            if (closingStatus == RoomStatus.Failed)
                Debug.LogError($"Room error: {e}");
        }

        bool hasLeftByChoice = token.IsCancellationRequested;
        if (_roomCts == roomCts)
            _roomCts = null;

        if (!hasLeftByChoice)
            OnStatusChanged?.Invoke(closingStatus);

        if (room != null)
            await RemoveFromRoomAsync(room.Id);
    }

    // Runs for as long as the player is in the room, and returns when the friend leaves it
    private async Task MonitorRoomAsync(Lobby room, CancellationToken token)
    {
        string playerId = AuthenticationService.Instance.PlayerId;
        float lastHeartbeatTime = Time.realtimeSinceStartup;
        int failedPolls = 0;
        bool isReady = false;

        while (true)
        {
            bool isFull = room.Players.Count >= _gameplayConfigs.numberOfPlayers;

            if (isFull && !isReady)
            {
                isReady = true;
                OnStatusChanged?.Invoke(RoomStatus.Ready);
            }
            else if (!isFull && isReady && !_isMatchFound)
                return;
            else if (!isReady)
                OnStatusChanged?.Invoke(RoomStatus.WaitingForFriend);

            // Task.Delay needs threads, which web builds don't have
            await Awaitable.WaitForSecondsAsync(PollIntervalInSecs, token);

            // Nothing left to watch, just stay in the room until the Gameplay scene loads
            if (_isMatchFound)
                continue;

            try
            {
                if (room.HostId == playerId && Time.realtimeSinceStartup - lastHeartbeatTime > HeartbeatIntervalInSecs)
                {
                    lastHeartbeatTime = Time.realtimeSinceStartup;
                    await LobbyService.Instance.SendHeartbeatPingAsync(room.Id);
                }

                room = await LobbyService.Instance.GetLobbyAsync(room.Id);
                failedPolls = 0;
            }
            catch (LobbyServiceException e)
            {
                // A short connection problem should not close the room
                if (IsRoomMissing(e) || ++failedPolls >= MaxFailedPolls)
                    throw;

                Debug.LogWarning($"Room refresh failed: {e.Reason}");
            }

            token.ThrowIfCancellationRequested();
        }
    }

    // Rooms can be left behind if the game was closed while being in one
    private async Task LeavePreviousRoomsAsync()
    {
        List<string> joinedRoomIds = await LobbyService.Instance.GetJoinedLobbiesAsync();

        foreach (string roomId in joinedRoomIds)
            await RemoveFromRoomAsync(roomId);
    }

    private async Task RemoveFromRoomAsync(string roomId)
    {
        try
        {
            // The room gets deleted by the service when its last player leaves
            await LobbyService.Instance.RemovePlayerAsync(roomId, AuthenticationService.Instance.PlayerId);
        }
        catch (LobbyServiceException e)
        {
            Debug.LogWarning($"Could not leave room {roomId}: {e.Reason}");
        }
    }

    private static bool IsRoomMissing(LobbyServiceException exception)
    {
        return exception.Reason is LobbyExceptionReason.LobbyNotFound
            or LobbyExceptionReason.EntityNotFound
            or LobbyExceptionReason.Forbidden;
    }

    private static RoomStatus GetFailedStatus(Exception exception)
    {
        if (exception is not LobbyServiceException lobbyException)
            return RoomStatus.Failed;

        switch (lobbyException.Reason)
        {
            case LobbyExceptionReason.LobbyFull:
                return RoomStatus.Full;
            case LobbyExceptionReason.LobbyNotFound:
            case LobbyExceptionReason.EntityNotFound:
            case LobbyExceptionReason.InvalidJoinCode:
            case LobbyExceptionReason.ValidationError:
                return RoomStatus.NotFound;
            default:
                return RoomStatus.Failed;
        }
    }

    private void OnDestroy() => LeaveRoom();
#endif
}

public enum RoomStatus
{
    Creating,
    WaitingForFriend,
    Joining,
    Ready,
    FriendLeft,
    NotFound,
    Full,
    Failed,
}
