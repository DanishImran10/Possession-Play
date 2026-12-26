using UnityEngine;

#if !UNITY_SERVER
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Networking;
using Unity.Services.Authentication;
#endif

public class MatchmakingManager : MonoBehaviour
{
    private const string MatchmakerUrl =
        "https://matchmaker.services.api.unity.com/v2/tickets";

    private const string QueueName =
        "PlayersQueue";

    // Has a rule that only matches players with the same roomId
    private const string PrivateQueueName =
        "PrivateQueue";

    [SerializeField] private NetworkGameController _networkGameController;
    [SerializeField] private AuthenticationManager _authenticationManager;

#if !UNITY_SERVER
    private string _ticketId;

    private CancellationTokenSource _matchmakingCts;

    private bool _isSearching;

    public bool IsSearching => _isSearching;

    public event Action<MatchmakingStatus> OnStatusChanged;

    // Players are only matched with others in the same room if a roomId is given
    public async Task StartMatchmakingAsync(string roomId = null)
    {
        if (_isSearching)
        {
            Debug.LogWarning("Already searching for a match.");
            return;
        }

        _isSearching = true;
        _matchmakingCts = new CancellationTokenSource();

        try
        {
            OnStatusChanged?.Invoke(MatchmakingStatus.Authenticating);

            await _authenticationManager
                .EnsureAuthenticatedAsync();

            _matchmakingCts.Token.ThrowIfCancellationRequested();

            OnStatusChanged?.Invoke(MatchmakingStatus.CreatingTicket);

            _ticketId = await CreateTicketAsync(
                roomId,
                _matchmakingCts.Token
            );

            Debug.Log($"Ticket created: {_ticketId}");

            OnStatusChanged?.Invoke(MatchmakingStatus.Searching);

            await PollTicketAsync(_matchmakingCts.Token);
        }
        catch (OperationCanceledException)
        {
            Debug.Log("Matchmaking cancelled.");
            OnStatusChanged?.Invoke(MatchmakingStatus.Cancelled);
        }
        catch (Exception e)
        {
            Debug.LogError($"Matchmaking error: {e}");

            OnStatusChanged?.Invoke(MatchmakingStatus.Failed);
        }
        finally
        {
            _isSearching = false;

            _matchmakingCts?.Dispose();
            _matchmakingCts = null;

            _ticketId = null;
        }
    }

    private async Task<string> CreateTicketAsync(
        string roomId,
        CancellationToken token)
    {
        var requestData = new CreateTicketRequest
        {
            queueName = string.IsNullOrEmpty(roomId) ? QueueName : PrivateQueueName,

            players = new[]
            {
                new TicketPlayer
                {
                    id = AuthenticationService.Instance.PlayerId,
                    customData = new TicketPlayerData { roomId = roomId }
                }
            }
        };

        string json = JsonUtility.ToJson(requestData);

        using UnityWebRequest request =
            UnityWebRequest.Post(MatchmakerUrl, json, "application/json");

        SetAuthorizationHeader(request);

        using var registration = token.Register(request.Abort);

        await request.SendWebRequest();

        token.ThrowIfCancellationRequested();

        if (request.result != UnityWebRequest.Result.Success)
        {
            throw new Exception(
                $"Ticket creation failed: {request.responseCode} " +
                request.downloadHandler.text
            );
        }

        CreateTicketResponse response =
            JsonUtility.FromJson<CreateTicketResponse>(
                request.downloadHandler.text
            );

        if (string.IsNullOrEmpty(response.id))
            throw new Exception("Matchmaker returned an empty ticket ID.");

        return response.id;
    }

    private async Task PollTicketAsync(
        CancellationToken token)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();

            // Unity recommends polling no faster than once per second.
            // Task.Delay needs threads, which web builds don't have.
            await Awaitable.WaitForSecondsAsync(1f, token);

            TicketStatusResponse response =
                await GetTicketStatusAsync(token);

            Debug.Log($"Ticket status: {response.status}");

            switch (response.status)
            {
                case "Found":
                    await HandleMatchFoundAsync(response);
                    return;

                case "Failed":
                    throw new Exception(
                        $"Matchmaking failed: {response.message}"
                    );

                case "InProgress":
                    OnStatusChanged?.Invoke(MatchmakingStatus.Searching);
                    break;

                default:
                    throw new Exception(
                        $"Unexpected Matchmaker status: {response.status}"
                    );
            }
        }
    }

    private async Task<TicketStatusResponse> GetTicketStatusAsync(
        CancellationToken token)
    {
        string url =
            $"{MatchmakerUrl}/status?id={UnityWebRequest.EscapeURL(_ticketId)}";

        using UnityWebRequest request = UnityWebRequest.Get(url);

        SetAuthorizationHeader(request);

        using var registration = token.Register(request.Abort);

        await request.SendWebRequest();

        token.ThrowIfCancellationRequested();

        if (request.result != UnityWebRequest.Result.Success)
        {
            throw new Exception(
                $"Ticket polling failed: {request.responseCode} " +
                request.downloadHandler.text
            );
        }

        return JsonUtility.FromJson<TicketStatusResponse>(
            request.downloadHandler.text
        );
    }

    private async Task HandleMatchFoundAsync(
        TicketStatusResponse response)
    {
        if (response.assignmentType != "IpPortAssignment" &&
            response.assignmentType != "MultiplayAssignment")
        {
            throw new Exception(
                $"Unsupported assignment type: {response.assignmentType}"
            );
        }

        if (string.IsNullOrWhiteSpace(response.ip) ||
            response.port <= 0 ||
            response.port > ushort.MaxValue)
        {
            throw new Exception("Invalid server connection details.");
        }

        Debug.Log($"Match found: {response.matchId}");
        Debug.Log($"Server: {response.ip}:{response.port}");

        OnStatusChanged?.Invoke(MatchmakingStatus.Connecting);

        bool connected = _networkGameController.ConnectToServer(
            response.ip,
            (ushort)response.port,
            // Cloud Code has to request the PlayFab server with the match ID as its session ID.
            response.matchId
        );

        if (!connected)
            throw new Exception("Failed to start NGO client.");
    }

    public async Task CancelMatchmakingAsync()
    {
        if (!_isSearching)
            return;

        OnStatusChanged?.Invoke(MatchmakingStatus.Cancelling);

        // Cache the ticketId in case, matchmaking is cancelled immediately.
        string ticketId = _ticketId;

        // Stop the local polling loop.
        _matchmakingCts?.Cancel();

        // Remove the ticket from Matchmaker.
        if (!string.IsNullOrEmpty(ticketId))
            await DeleteTicketAsync(ticketId);
    }

    private async Task DeleteTicketAsync(string ticketId)
    {
        string url =
            $"{MatchmakerUrl}?id={UnityWebRequest.EscapeURL(ticketId)}";

        using UnityWebRequest request = UnityWebRequest.Delete(url);

        request.downloadHandler = new DownloadHandlerBuffer();

        SetAuthorizationHeader(request);

        await request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(
                $"Ticket deletion failed: {request.responseCode} " +
                request.downloadHandler.text
            );
        }
        else
        {
            Debug.Log($"Ticket deleted: {ticketId}");
        }
    }

    private static void SetAuthorizationHeader(
        UnityWebRequest request)
    {
        request.SetRequestHeader(
            "Authorization",
            $"Bearer {AuthenticationService.Instance.AccessToken}"
        );
    }

    [Serializable]
    private class CreateTicketRequest
    {
        public string queueName;
        public TicketPlayer[] players;
    }

    [Serializable]
    private class TicketPlayer
    {
        public string id;
        public TicketPlayerData customData;
    }

    [Serializable]
    private class TicketPlayerData
    {
        public string roomId;
    }

    [Serializable]
    private class CreateTicketResponse
    {
        public string id;
    }

    [Serializable]
    private class TicketStatusResponse
    {
        public string assignmentType;
        public string status;
        public string message;

        public string ip;
        public int port;
        public string matchId;
    }
#endif
}

public enum MatchmakingStatus
{
    Authenticating,
    CreatingTicket,
    Searching,
    Connecting,
    Cancelling,
    Cancelled,
    Failed,
    FriendLeft,
}
