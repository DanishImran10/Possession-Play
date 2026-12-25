using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TileOption : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _text;
    [SerializeField] private Image _background;

    [Header("Neighbor Tile")]
    [SerializeField] private Sprite _defaultSprite;
    [SerializeField] private Color _defaultTextColor;

    [Header("Selected Tile")]
    [SerializeField] private Sprite _selectedSprite;
    [SerializeField] private Color _selectedTextColor;

    public void Refresh(string name, bool isSelectedTile)
    {
        _text.text = name;
        _text.color = isSelectedTile ? _selectedTextColor : _defaultTextColor;
        _background.sprite = isSelectedTile ? _selectedSprite : _defaultSprite;
    }
}
