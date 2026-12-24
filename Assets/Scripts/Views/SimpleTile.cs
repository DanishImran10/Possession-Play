using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SimpleTile : HexTile
{
    [SerializeField] private Image[] _icons;
    [SerializeField] private Image[] _decadeBadges;
    [SerializeField] private TextMeshProUGUI[] _headingTexts;
    [SerializeField] private TextMeshProUGUI[] _displayTexts;

    protected override void Render()
    {
        base.Render();

        // Genres show an icon above their name, release decades show a badge which already contains the name
        bool hasSprite = SpriteResolver.TryGetSprite((_hexData.category, _hexData.conditionId), out Sprite sprite);
        bool hasBadge = hasSprite && _hexData.category == MovieCategory.ReleaseDecade;

        foreach (var badge in _decadeBadges)
        {
            badge.gameObject.SetActive(hasBadge);
            badge.sprite = sprite;
        }

        foreach (var icon in _icons)
        {
            icon.gameObject.SetActive(hasSprite && !hasBadge);
            icon.sprite = sprite;
            icon.color = _tileConfigs.defaultIconColor;
        }

        foreach (var subHeadingText in _headingTexts)
        {
            subHeadingText.text = GetCategoryText(_hexData.category);
            subHeadingText.color = _tileConfigs.defaultTileTextColor;
        }

        foreach (var displayText in _displayTexts)
        {
            displayText.gameObject.SetActive(!hasBadge);
            displayText.text = _hexData.name;
            displayText.color = _tileConfigs.defaultTileTextColor;
        }
    }

    protected override void OnTileAnimationComplete()
    {
        foreach (var icon in _icons)
            icon.color = _tileConfigs.claimedIconColor;

        foreach (var subHeadingText in _headingTexts)
            subHeadingText.color = _tileConfigs.claimedTileTextColor;

        foreach (var displayText in _displayTexts)
            displayText.color = _tileConfigs.claimedTileTextColor;
    }
}
