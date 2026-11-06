using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HexTile : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _displayText;
    [SerializeField] private TextMeshProUGUI _subHeadingText;
    [SerializeField] private Outline _hexOutline;

    private HexData _hexData;
    private HexTileViewConfigs _tileConfigs;

    public void Bind(HexData hexData, HexTileViewConfigs hexTileViewConfigs)
    {
        _hexData = hexData;
        _tileConfigs = hexTileViewConfigs;
        Refresh();
    }

    public void Refresh(Turn currentPlayer=default)
    {
        _displayText.text = _hexData.displayName;

        switch (_hexData.category)
        {
            default:
            case MovieCategory.Actor:
                _subHeadingText.text = "Starred";
                break;
            case MovieCategory.Director:
                _subHeadingText.text = "Directed by";
                break;
            case MovieCategory.Genre:
                _subHeadingText.text = "Genre";
                break;
            case MovieCategory.ReleaseDecade:
                _subHeadingText.text = "Released In";
                break;
        }

        _hexOutline.OutlineColor = _tileConfigs.GetPlayerColors(currentPlayer).playerTileOutlineColor;
        _hexOutline.enabled = _hexData.isSelected;
    }
}
