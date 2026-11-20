using Unity.Netcode;
using UnityEngine;

public class ScorePanel : MonoBehaviour
{
    [SerializeField] private PlayerView[] _playerViewsArray;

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
}