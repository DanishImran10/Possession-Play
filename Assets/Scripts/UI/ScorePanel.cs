using UnityEngine;

public class ScorePanel : MonoBehaviour
{
    [SerializeField] private PlayerView[] _playerViewsArray;

    public void Initialize(PlayerData[] playerDataArray)
    {
        for (int i = 0; i < playerDataArray.Length; i++)
            _playerViewsArray[i].Bind(playerDataArray[i]);
    }

    public void RefreshPlayerViews()
    {
        foreach (var playerView in _playerViewsArray)
            playerView.Refresh();
    }
}