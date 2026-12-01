using TMPro;
using UnityEngine;

public class SimpleTile : HexTile
{
    [SerializeField] private TextMeshProUGUI[] _headingTexts;
    [SerializeField] private TextMeshProUGUI[] _displayTexts;

    protected override void Render()
    {
        base.Render();

        foreach (var subHeadingText in _headingTexts)
        {
            subHeadingText.text = GetCategoryText(_hexData.category);
            subHeadingText.color = _tileConfigs.defaultTileTextColor;
        }

        foreach (var displayText in _displayTexts)
        {
            displayText.text = _hexData.name;
            displayText.color = _tileConfigs.defaultTileTextColor;
        }
    }

    protected override void OnTileAnimationComplete()
    {
        foreach (var subHeadingText in _headingTexts)
            subHeadingText.color = _tileConfigs.claimedTileTextColor;

        foreach (var displayText in _displayTexts)
            displayText.color = _tileConfigs.claimedTileTextColor;
    }
}
