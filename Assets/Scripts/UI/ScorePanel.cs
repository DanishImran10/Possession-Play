using Unity.Netcode;
using UnityEngine;

public class ScorePanel : MonoBehaviour
{
    [SerializeField] private PlayerView[] _playerViewsArray;
    [SerializeField] private ScorePanelConfigs _panelConfigs;

    public void Initialize(NetworkList<PlayerData> playerDataList)
    {
        for (int i = 0; i < playerDataList.Count; i++)
            _playerViewsArray[i].Initialize(playerDataList[i]);
    }

    public void RefreshPlayerViews(NetworkList<PlayerData> playerDataList)
    {
        for (int i = 0; i < playerDataList.Count; i++)
            _playerViewsArray[i].Refresh(playerDataList[i]);
    }

    public void RefreshCurrentPlayer(Turn currentPlayer)
    {
        foreach (PlayerView playerView in _playerViewsArray)
            playerView.RefreshTurnState(currentPlayer, _panelConfigs);
    }
}