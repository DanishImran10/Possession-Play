using TMPro;
using UnityEngine;

public class HexTile : MonoBehaviour
{
    private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");

    [SerializeField] private TextMeshProUGUI _displayText;
    [SerializeField] private TextMeshProUGUI _subHeadingText;
    [SerializeField] private Outline _hexOutline;
    [SerializeField] private Renderer _renderer;

    private HexData _hexData;
    private HexTileViewConfigs _tileConfigs;
    private MaterialPropertyBlock _mpb;

    public void Bind(HexData hexData, HexTileViewConfigs hexTileViewConfigs)
    {
        _mpb = new MaterialPropertyBlock();
        
        _hexData = hexData;
        _tileConfigs = hexTileViewConfigs;
        
        Render();
    }

    private void Render()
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

        _hexOutline.enabled = _hexData.isSelected;
        _hexOutline.OutlineColor = Color.white;
    }

    public void Refresh(Turn currentPlayer)
    {
        Render();

        if (_hexData.hexOwner != HexOwner.Neutral)
            SetTileColor(_tileConfigs.GetPlayerColors(currentPlayer).playerTileColor);
        if (_hexData.isSelected)
            _hexOutline.OutlineColor = _tileConfigs.GetPlayerColors(currentPlayer).playerTileOutlineColor;
    }

    private void SetTileColor(Color color)
    {
        _renderer.GetPropertyBlock(_mpb);
        _mpb.SetColor(ColorProperty, color);
        _renderer.SetPropertyBlock(_mpb);
    }
}
