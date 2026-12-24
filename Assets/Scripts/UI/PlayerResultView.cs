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

    private float _sliderGap;

    public void Initialize(PlayerData playerData, float sliderGap)
    {
        _sliderGap = sliderGap;
    }

    public void Refresh(PlayerData playerData, int totalTilesClaimed)
    {
        playerName.text = playerData.name.ToString();
        playerScore.text = playerData.score.ToString();

        // A match can end by missed turns before anyone has claimed a tile
        double percentile = totalTilesClaimed == 0 ? 0 : Math.Round((double)playerData.score / totalTilesClaimed, 2);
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
