using DG.Tweening;
using UnityEngine;

public class LobbyUIController : MonoBehaviour
{
    [SerializeField] private LobbyPanel _lobbyPanel;
    [SerializeField] private MatchmakingPanel _matchmakingPanel;
    [SerializeField] private CreateRoomPanel _createRoomPanel;
    [SerializeField] private JoinRoomPanel _joinRoomPanel;
    [SerializeField] private MatchmakingPanelConfigs _matchmakingPanelConfigs;

    private LobbyController _lobbyController;
    private Tween _returnToLobbyTween;

    public void Initialize(LobbyController lobbyController)
    {
        _lobbyController = lobbyController;

        _lobbyPanel.Initialize(this);
        _matchmakingPanel.Initialize(this);
        _createRoomPanel.Initialize(this);
        _joinRoomPanel.Initialize(this);
        ShowLobbyPanel();

        _lobbyController.onMatchmakingStatusChange += OnMatchmakingStatusChanged;
        _lobbyController.onRoomStatusChange += OnRoomStatusChanged;
    }

    public void OnFindMatchClicked() => _lobbyController.FindMatch();
    public void OnCancelMatchClicked() => _lobbyController.CancelMatch();
    public void OnCreateRoomClicked() => _lobbyController.CreateRoom();
    public void OnOpenJoinRoomClicked() => ShowJoinRoomPanel();
    public void OnJoinRoomClicked(string roomCode) => _lobbyController.JoinRoom(roomCode);

    public void OnLeaveRoomClicked()
    {
        _lobbyController.LeaveRoom();
        ShowLobbyPanel();
    }

    private void OnMatchmakingStatusChanged(MatchmakingStatus status)
    {
        _returnToLobbyTween?.Kill();

        if (status == MatchmakingStatus.Cancelled)
        {
            ShowLobbyPanel();
            return;
        }

        ShowMatchmakingPanel(status);

        // Leave the error on screen long enough to be read
        if (status == MatchmakingStatus.Failed || status == MatchmakingStatus.FriendLeft)
            _returnToLobbyTween = DOVirtual.DelayedCall(_matchmakingPanelConfigs.failedMessageDuration, ShowLobbyPanel);
    }

    private void OnRoomStatusChanged(RoomStatus status)
    {
        if (_joinRoomPanel.gameObject.activeSelf)
            _joinRoomPanel.RefreshStatus(status);
        else
            ShowCreateRoomPanel(status);
    }

    private void ShowLobbyPanel()
    {
        _matchmakingPanel.Hide();
        _createRoomPanel.Hide();
        _joinRoomPanel.Hide();
        _lobbyPanel.Show();
    }

    private void ShowMatchmakingPanel(MatchmakingStatus status)
    {
        _lobbyPanel.Hide();
        _createRoomPanel.Hide();
        _joinRoomPanel.Hide();
        _matchmakingPanel.Show(status);
    }

    private void ShowCreateRoomPanel(RoomStatus status)
    {
        _lobbyPanel.Hide();
        _createRoomPanel.Show(status, _lobbyController.GetRoomCode());
    }

    private void ShowJoinRoomPanel()
    {
        _lobbyPanel.Hide();
        _joinRoomPanel.Show();
    }

    private void OnDestroy()
    {
        _returnToLobbyTween?.Kill();

        if (_lobbyController != null)
        {
            _lobbyController.onMatchmakingStatusChange -= OnMatchmakingStatusChanged;
            _lobbyController.onRoomStatusChange -= OnRoomStatusChanged;
        }
    }
}
