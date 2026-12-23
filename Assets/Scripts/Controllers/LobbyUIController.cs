using DG.Tweening;
using UnityEngine;

public class LobbyUIController : MonoBehaviour
{
    [SerializeField] private LobbyPanel _lobbyPanel;
    [SerializeField] private MatchmakingPanel _matchmakingPanel;
    [SerializeField] private MatchmakingPanelConfigs _matchmakingPanelConfigs;

    private LobbyController _lobbyController;
    private Tween _returnToLobbyTween;

    public void Initialize(LobbyController lobbyController)
    {
        _lobbyController = lobbyController;

        _lobbyPanel.Initialize(this);
        _matchmakingPanel.Initialize(this);
        ShowLobbyPanel();

        _lobbyController.onMatchmakingStatusChange += OnMatchmakingStatusChanged;
    }

    public void OnFindMatchClicked() => _lobbyController.FindMatch();
    public void OnCancelMatchClicked() => _lobbyController.CancelMatch();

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
        if (status == MatchmakingStatus.Failed)
            _returnToLobbyTween = DOVirtual.DelayedCall(_matchmakingPanelConfigs.failedMessageDuration, ShowLobbyPanel);
    }

    private void ShowLobbyPanel()
    {
        _matchmakingPanel.Hide();
        _lobbyPanel.Show();
    }

    private void ShowMatchmakingPanel(MatchmakingStatus status)
    {
        _lobbyPanel.Hide();
        _matchmakingPanel.Show(status);
    }

    private void OnDestroy()
    {
        _returnToLobbyTween?.Kill();

        if (_lobbyController != null)
            _lobbyController.onMatchmakingStatusChange -= OnMatchmakingStatusChanged;
    }
}
