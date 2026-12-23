using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class LobbyPanel : MonoBehaviour
{
    [SerializeField] private Button _findMatchButton;
    [SerializeField] private Button _createRoomButton;
    [SerializeField] private Button _joinRoomButton;
    [SerializeField] private CanvasGroup _screenGlow;
    [SerializeField] private LobbyPanelConfigs _panelConfigs;

    private LobbyUIController _lobbyUIController;

    public void Initialize(LobbyUIController lobbyUIController)
    {
        _lobbyUIController = lobbyUIController;
        _findMatchButton.onClick.AddListener(OnFindMatchClicked);
        _createRoomButton.onClick.AddListener(OnCreateRoomClicked);
        _joinRoomButton.onClick.AddListener(OnOpenJoinRoomClicked);
    }

    public void Show()
    {
        if (gameObject.activeSelf && DOTween.IsTweening(this))
            return;

        gameObject.SetActive(true);
        PlayIdleAnimation();
    }

    public void Hide()
    {
        DOTween.Kill(this);
        gameObject.SetActive(false);
    }

    private void PlayIdleAnimation()
    {
        _screenGlow.alpha = _panelConfigs.glowMinAlpha;
        _screenGlow.DOFade(_panelConfigs.glowMaxAlpha, _panelConfigs.glowDuration)
            .SetEase(_panelConfigs.glowEase).SetLoops(-1, LoopType.Yoyo).SetTarget(this);
    }

    private void OnFindMatchClicked() => _lobbyUIController.OnFindMatchClicked();
    private void OnCreateRoomClicked() => _lobbyUIController.OnCreateRoomClicked();
    private void OnOpenJoinRoomClicked() => _lobbyUIController.OnOpenJoinRoomClicked();

    private void OnDestroy() => DOTween.Kill(this);
}
