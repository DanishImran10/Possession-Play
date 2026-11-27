using TMPro;
using UnityEngine;

public class SimpleTile : HexTile
{
    [SerializeField] private TextMeshProUGUI[] _headingTexts;
    [SerializeField] private TextMeshProUGUI[] _displayTexts;

    protected override void Render()
    {
        foreach (var subHeadingText in _headingTexts)
            subHeadingText.text = GetCategoryText(_hexData.category);

        foreach (var displayText in _displayTexts)
            displayText.text = _hexData.name;
    }
}
