using TMPro;
using UnityEngine;

public class PlayerView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _playerName;
    [SerializeField] private TextMeshProUGUI _score;
    [SerializeField] private TextMeshProUGUI _timer;

    public void Initialize(PlayerData playerData)
    {
        _playerName.text = playerData.name.ToString();
        
        Refresh(playerData);
    }

    public void Refresh(PlayerData playerData)
    {
        _score.text = playerData.score.ToString("D2");
        _timer.text = $"00:{((int)Mathf.Ceil(playerData.timer)).ToString("D2")}";
    }
}
