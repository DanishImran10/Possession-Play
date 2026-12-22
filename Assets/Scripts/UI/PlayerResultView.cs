using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerResultView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI playerName;
    [SerializeField] private TextMeshProUGUI playerScore;
    [SerializeField] private TextMeshProUGUI possessionStats;
    [SerializeField] private Image possessionSlider;

    private int _maxPossibleScore;
    private float _sliderGap;

    public void Initialize(PlayerData playerData, int maxPossibleScore, float sliderGap)
    {
        _maxPossibleScore = maxPossibleScore;
        _sliderGap = sliderGap;

        Refresh(playerData);
    }

    public void Refresh(PlayerData playerData)
    {
        playerName.text = playerData.name.ToString();
        playerScore.text = playerData.score.ToString();

        double percentile = Math.Round((double)playerData.score / _maxPossibleScore, 2);
        possessionStats.text = percentile.ToString("P0");
        possessionSlider.fillAmount = CalculatePossessionFill((float)percentile, _sliderGap);
    }

    private float CalculatePossessionFill(float playerPercentage, float gap)
    {
        playerPercentage = Mathf.Clamp01(playerPercentage);
        gap = Mathf.Clamp01(gap);

        // No gap when either player has complete possession.
        if (playerPercentage <= 0f || playerPercentage >= 1f)
            return playerPercentage;
        else
        {
            float availableWidth = 1f - gap;
            return playerPercentage * availableWidth;
        }
    }
}
