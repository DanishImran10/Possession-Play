using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class GameOverPanel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _resultStatusText;
    [SerializeField] private TextMeshProUGUI _roomStatusText;
    [SerializeField] private PlayerResultView[] _playerResultViewsArray;
    [SerializeField] private Button _lobbyButton;
    [SerializeField] private Button _rematchButton;
    [SerializeField] private TextMeshProUGUI _rematchButtonText;
    [SerializeField] private GameOverPanelConfigs _panelConfigs;

    private NetworkList<PlayerData> _playerDataList;
    private UIController _uiController;
    private int _winnerPlayerIndex;
    private ConclusionType _conclusionType;

    public void Initialize(UIController uIController, NetworkList<PlayerData> playerDataList)
    {
        _uiController = uIController;
        _playerDataList = playerDataList;

        _lobbyButton.onClick.AddListener(OnLobbyClicked);
        _rematchButton.onClick.AddListener(OnRematchClicked);

        for (int i = 0; i < _playerDataList.Count; i++)
            _playerResultViewsArray[i].Initialize(_playerDataList[i], _panelConfigs.possessionSliderGap);
    }

    public void Show(int winnerPlayerIndex, ConclusionType conclusionType)
    {
        _winnerPlayerIndex = winnerPlayerIndex;
        _conclusionType = conclusionType;

        RefreshResults();
        SetRematchButtonDefaultState();

        gameObject.SetActive(true);
    }

    // The final score can reach a client just after the game over RPC, so the open panel has to update too
    public void OnScoreChanged()
    {
        if (gameObject.activeSelf)
            RefreshResults();
    }

    private void RefreshResults()
    {
        PlayerData winner = _playerDataList[_winnerPlayerIndex];

        int totalTilesClaimed = 0;
        foreach (var playerData in _playerDataList)
            totalTilesClaimed += playerData.score;

        _resultStatusText.text = _conclusionType == ConclusionType.PlayerForfeit
            ? $"{winner.player} wins due to match forfeit"
            : $"{winner.player} wins {winner.score}-{totalTilesClaimed - winner.score}";

        for (int i = 0; i < _playerDataList.Count; i++)
            _playerResultViewsArray[i].Refresh(_playerDataList[i], totalTilesClaimed);
    }

    public void Hide() => gameObject.SetActive(false);

    private void OnLobbyClicked() => _uiController.OnLobbyClicked();
    private void OnRematchClicked() => _uiController.OnRematchClicked();

    public void RoomAbandoned()
    {
        _rematchButton.gameObject.SetActive(false);
        _roomStatusText.gameObject.SetActive(true);
    }

    public void RematchStatusChanged(PlayerState state)
    {
        if (state == PlayerState.Rematching)
        {
            _rematchButton.GetComponent<Image>().color = _panelConfigs.rematchButtonSelectedColor;
            _rematchButtonText.color = _panelConfigs.rematchButonSelectedTextColor;
            _rematchButtonText.text = "Waiting...";
        }
        else if (state == PlayerState.Waiting)
            SetRematchButtonDefaultState();
    }

    private void SetRematchButtonDefaultState()
    {
        _rematchButton.GetComponent<Image>().color = _panelConfigs.rematchButtonDefaultColor;
        _rematchButtonText.color = _panelConfigs.rematchButtonDefaultTextColor;
        _rematchButtonText.text = "Rematch";
    }
}