using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MatchmakingPanel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _titleText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private RectTransform _versusRect;
    [Tooltip("In the order they get claimed")]
    [SerializeField] private Image[] _hexImagesArray;
    [SerializeField] private MatchmakingPanelConfigs _panelConfigs;

    private LobbyUIController _lobbyUIController;
    private Tween _loadingDotsTween;

    public void Initialize(LobbyUIController lobbyUIController)
    {
        _lobbyUIController = lobbyUIController;
        _cancelButton.onClick.AddListener(OnCancelClicked);
        Hide();
    }

    public void Show(MatchmakingStatus status)
    {
        RefreshMessage(status);

        // Status changes while the panel is open should not restart the animation
        if (gameObject.activeSelf)
            return;

        gameObject.SetActive(true);
        PlayHexClaimAnimation();
        PlayVersusAnimation();
    }

    public void Hide()
    {
        KillAnimations();
        gameObject.SetActive(false);
    }

    private void RefreshMessage(MatchmakingStatus status)
    {
        MatchmakingMessage message = _panelConfigs.GetMessage(status);
        if (message == null)
            return;

        _descriptionText.text = message.description;
        _cancelButton.gameObject.SetActive(message.canCancel);

        RefreshTitle(message);
    }

    private void RefreshTitle(MatchmakingMessage message)
    {
        string title = message.showLoadingDots ? message.title + new string('.', _panelConfigs.loadingDotsCount) : message.title;
        if (_titleText.text == title && _loadingDotsTween != null)
            return;

        _loadingDotsTween?.Kill();
        _loadingDotsTween = null;

        _titleText.text = title;
        _titleText.maxVisibleCharacters = title.Length;

        if (!message.showLoadingDots)
            return;

        // Dots are hidden instead of removed, so that the centered title does not move
        int steps = _panelConfigs.loadingDotsCount + 1;
        _loadingDotsTween = DOVirtual.Float(0, steps, steps * _panelConfigs.loadingDotInterval, value =>
        {
            int visibleDots = Mathf.Min((int)value, _panelConfigs.loadingDotsCount);
            _titleText.maxVisibleCharacters = message.title.Length + visibleDots;
        }).SetEase(Ease.Linear).SetLoops(-1);
    }

    private void PlayHexClaimAnimation()
    {
        Sequence sequence = DOTween.Sequence();
        float unclaimTime = _hexImagesArray.Length * _panelConfigs.claimInterval + _panelConfigs.claimDuration + _panelConfigs.claimedHoldDuration;

        for (int i = 0; i < _hexImagesArray.Length; i++)
        {
            Image hexImage = _hexImagesArray[i];
            hexImage.color = _panelConfigs.unclaimedHexColor;
            hexImage.rectTransform.localScale = Vector3.one;

            float claimTime = i * _panelConfigs.claimInterval;
            sequence.Insert(claimTime, hexImage.DOColor(_panelConfigs.GetClaimedHexColor(i), _panelConfigs.claimDuration));
            sequence.Insert(claimTime, hexImage.rectTransform.DOScale(Vector3.one, _panelConfigs.claimDuration)
                .From(Vector3.one * _panelConfigs.claimStartScale, false).SetEase(_panelConfigs.claimEase));
            sequence.Insert(unclaimTime, hexImage.DOColor(_panelConfigs.unclaimedHexColor, _panelConfigs.unclaimDuration));
        }

        // Replayed from scratch instead of using SetLoops, because a loop rewinds every hex to its claimStartScale
        sequence.OnComplete(PlayHexClaimAnimation).SetTarget(this);
    }

    private void PlayVersusAnimation()
    {
        _versusRect.localScale = Vector3.one;
        _versusRect.DOScale(_panelConfigs.versusPulseScale, _panelConfigs.versusPulseDuration)
            .SetEase(_panelConfigs.versusPulseEase).SetLoops(-1, LoopType.Yoyo).SetTarget(this);
    }

    private void KillAnimations()
    {
        DOTween.Kill(this);
        _loadingDotsTween?.Kill();
        _loadingDotsTween = null;
    }

    private void OnCancelClicked() => _lobbyUIController.OnCancelMatchClicked();

    private void OnDestroy() => KillAnimations();
}
