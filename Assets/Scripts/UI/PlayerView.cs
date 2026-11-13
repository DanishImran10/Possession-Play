using TMPro;
using UnityEngine;

public class PlayerView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _playerName;
    [SerializeField] private TextMeshProUGUI _score;
    [SerializeField] private TextMeshProUGUI _timer;

    private PlayerData _playerData;

    public void Bind(PlayerData playerData)
    {
        _playerData = playerData;

        _playerName.text = _playerData.name;

        Refresh();
    }

    public void Refresh()
    {
        _score.text = _playerData.score.ToString("D2");
        _timer.text = $"00:{((int)Mathf.Ceil(_playerData.timer)).ToString("D2")}";
    }
}
