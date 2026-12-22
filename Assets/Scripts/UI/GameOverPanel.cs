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

    public void Initialize(UIController uIController, NetworkList<PlayerData> playerDataList, int maxPossibleScore)
    {
        _uiController = uIController;
        _playerDataList = playerDataList;

        _lobbyButton.onClick.AddListener(OnLobbyClicked);
        _rematchButton.onClick.AddListener(OnRematchClicked);

        for (int i = 0; i < _playerDataList.Count; i++)
            _playerResultViewsArray[i].Initialize(_playerDataList[i], maxPossibleScore, _panelConfigs.possessionSliderGap);
    }

    public void Show()
    {
        PlayerData winner = _playerDataList[GetWinnerIndex()];
        PlayerData loser = _playerDataList[GetLoserIndex()];
        _resultStatusText.text = $"{winner.player} wins {winner.score}-{loser.score}";

        for (int i = 0; i < _playerDataList.Count; i++)
            _playerResultViewsArray[i].Refresh(_playerDataList[i]);

        SetRematchButtonDefaultState();

        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);

    private int GetWinnerIndex()
    {
        int maxi = int.MinValue;
        for (int i = 0; i < _playerDataList.Count; i++)
        {
            if (_playerDataList[i].score > maxi)
                maxi = i;
        }
        return maxi;
    }

    private int GetLoserIndex()
    {
        int mini = int.MaxValue;
        for (int i = 0; i < _playerDataList.Count; i++)
        {
            if (_playerDataList[i].score < mini)
                mini = i;
        }
        return mini;
    }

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