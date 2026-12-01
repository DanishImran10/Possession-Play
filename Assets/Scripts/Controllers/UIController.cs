using DG.Tweening;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    private readonly string SHADER_FALLOFF_PROPERTY = "_Falloff";
    private readonly string SHADER_EDGECOLOR_PROPERTY = "_EdgeColor";

    [SerializeField] Image _gridTurnOverlay;
    [SerializeField] SearchPanel _searchPanel;
    [SerializeField] ScorePanel _scorePanel;
    [SerializeField] NotificationPanel _notificationPanel;

    private GameController _gameController;
    private HexGridConfigs _gridConfigs;

    public void Initialize(GameController gameController, SearchController searchController, PosterCache posterCache, MovieSearchConfigs searchConfigs,
        HexGridConfigs gridConfigs)
    {
        _gameController = gameController;
        _gridConfigs = gridConfigs;

        _searchPanel.Initialize(this, searchController, posterCache, searchConfigs);
        _scorePanel.Initialize(_gameController.GetPlayersDataList());
        _notificationPanel.Initialize();

        _gameController.onHexSelectedOrDeselected += SetActiveSearchPanel;
        _gameController.onTimerChange += UpdateScoreView;
        _gameController.onScoreChange += UpdateScoreView;
        _gameController.onTurnChange += UpdateGridOverlay;
        _gameController.onClaimFailure += OnClaimFailed;
        _gameController.onTurnMissed += OnTurnMissed;
    }

    private void SetActiveSearchPanel(bool state, string[] conditions)
    {
        if (state)
            _searchPanel.Show(conditions);
        else
            _searchPanel.Hide();
    }

    public void OnMovieClicked(MovieData data) => _gameController.ValidateMovieSelection(data);
    public void CloseSearchPanel() => _gameController.UnselectTile();


    private void UpdateScoreView(NetworkList<PlayerData> playersDataList) => _scorePanel.RefreshPlayerViews(playersDataList);

    private void UpdateGridOverlay(Turn currentPlayer, bool isPlayerTurn)
    {
        Material overlayMaterial = _gridTurnOverlay.material;

        if (isPlayerTurn)
        {
            overlayMaterial.SetColor(SHADER_EDGECOLOR_PROPERTY, _gridConfigs.GetPlayerGridColor(currentPlayer).color);

            _gridTurnOverlay.gameObject.SetActive(true);
            DOTween.To(() => overlayMaterial.GetFloat(SHADER_FALLOFF_PROPERTY), value => overlayMaterial.SetFloat(SHADER_FALLOFF_PROPERTY, value),
                _gridConfigs.finalFalloff, _gridConfigs.duration).SetEase(_gridConfigs.falloffEase);
        }
        else
        {
            overlayMaterial.SetFloat(SHADER_FALLOFF_PROPERTY, _gridConfigs.initFalloff);
            _gridTurnOverlay.gameObject.SetActive(false);
        }
    }

    private void OnClaimFailed() => _notificationPanel.Show(NotificationEvent.ClaimFailed);
    private void OnTurnMissed() => _notificationPanel.Show(NotificationEvent.TurnMissed);
}