using DG.Tweening;
using TMPro;
using UnityEngine;

public class PlayerView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _playerName;
    [SerializeField] private TextMeshProUGUI _score;
    [SerializeField] private TextMeshProUGUI _timer;
    [SerializeField] private CanvasGroup _canvasGroup;

    private Turn _player;

    public void Initialize(PlayerData playerData)
    {
        _player = playerData.player;
        _playerName.text = playerData.name.ToString();
        
        Refresh(playerData);
    }

    public void Refresh(PlayerData playerData)
    {
        _score.text = playerData.score.ToString("D2");
        _timer.text = $"00:{((int)Mathf.Ceil(playerData.timer)).ToString("D2")}";
    }

    //Dims the view while it's the other player's turn
    public void RefreshTurnState(Turn currentPlayer, ScorePanelConfigs panelConfigs)
    {
        float targetAlpha = _player == currentPlayer ? 1f : panelConfigs.inactivePlayerAlpha;

        _canvasGroup.DOKill();
        _canvasGroup.DOFade(targetAlpha, panelConfigs.fadeDuration).SetEase(panelConfigs.fadeEase);
    }

    private void OnDestroy() => _canvasGroup.DOKill();
}
