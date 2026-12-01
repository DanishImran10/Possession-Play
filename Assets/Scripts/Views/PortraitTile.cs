using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PortraitTile : HexTile
{
    [SerializeField] private Image[] _portraits;
    [SerializeField] private TextMeshProUGUI[] _headingTexts;
    [SerializeField] private TextMeshProUGUI[] _displayTexts;

    protected override void Render()
    {
        base.Render();

        foreach (var portrait in _portraits)
            portrait.gameObject.SetActive(true);


        bool hasSprite = SpriteResolver.TryGetSprite((_hexData.category, _hexData.conditionId), out Sprite sprite);
        foreach (var portrait in _portraits)
        {
            if (hasSprite)
                portrait.sprite = sprite;
            else
                portrait.color = new Color(0, 0, 0, 0);
        }

        foreach (var subHeadingText in _headingTexts)
        {
            subHeadingText.text = GetCategoryText(_hexData.category);
            subHeadingText.color = _tileConfigs.defaultTileTextColor;
        }

        foreach (var displayText in _displayTexts)
        {
            displayText.text = GetNameToDisplay(_hexData.name);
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

    private string GetNameToDisplay(string fullName)
    {
        string[] names = fullName.Split(' ');

        int minLength = int.MaxValue, minIndex = -1;
        for (int i = 0; i < names.Length; i++)
        {
            if (names[i].Length < minLength)
            {
                minLength = names[i].Length;
                minIndex = i;
            }
        }
        return names[minIndex];
    }
}
