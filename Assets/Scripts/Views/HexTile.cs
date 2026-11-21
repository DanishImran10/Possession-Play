using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HexTile : MonoBehaviour
{
    private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Image[] _images;
    [SerializeField] private TextMeshProUGUI[] _displayTexts;
    [SerializeField] private TextMeshProUGUI[] _subHeadingTexts;
    [SerializeField] private Outline _hexOutline;
    [SerializeField] private Renderer _renderer;

    private HexData _hexData;
    private HexTileViewConfigs _tileConfigs;
    private MaterialPropertyBlock _mpb;
    private Quaternion _initialRotation;
    private float _yAngle;
    private bool _isFlipped;

    public void Bind(HexData hexData, HexTileViewConfigs hexTileViewConfigs)
    {
        _mpb = new MaterialPropertyBlock();
        _initialRotation = transform.localRotation;

        _hexData = hexData;
        _tileConfigs = hexTileViewConfigs;
        
        Render();
    }

    private void Render()
    {
        bool hasSprite = SpriteResolver.TryGetSprite((_hexData.category, _hexData.conditionId), out Sprite sprite);
        foreach (var image in _images)
        {
            if (hasSprite)
                image.sprite = sprite;
            else
                image.color = new Color(0, 0, 0, 0);
        }

        foreach (var displayText in _displayTexts)
            displayText.text = _hexData.displayName;

        string text;
        switch (_hexData.category)
        {
            default:
            case MovieCategory.Actor:
                text = "ACTOR";
                break;
            case MovieCategory.Director:
                text = "DIRECTOR";
                break;
            case MovieCategory.Genre:
                text = "GENRE";
                break;
            case MovieCategory.ReleaseDecade:
                text = "RELEASED IN";
                break;
        }

        foreach (var subHeadingText in _subHeadingTexts)
            subHeadingText.text = text;

        _hexOutline.enabled = false;
    }

    public void RefreshState(bool status, Turn currentPlayer)
    {
        if (status)
            _hexOutline.OutlineColor = _tileConfigs.GetPlayerColors(currentPlayer).playerTileOutlineColor;

        _hexOutline.enabled = status;
    }

    public void Refresh(Turn currentPlayer)
    {
        if (_hexData.hexOwner != HexOwner.Neutral)
        {
            PlayTileClaimedAnimation(() =>
            {
                SetTileColor(_tileConfigs.GetPlayerColors(currentPlayer).playerTileColor);
            });
        }
    }

    private void SetTileColor(Color color)
    {
        _renderer.GetPropertyBlock(_mpb);
        _mpb.SetColor(ColorProperty, color);
        _renderer.SetPropertyBlock(_mpb);
    }

    private void PlayTileClaimedAnimation(Action callback = null)
    {
        float startAngle = _yAngle;
        float midAngle = startAngle + 90f;
        float endAngle = startAngle + 180f;

        void ApplyAngle(float angle)
        {
            _yAngle = angle;
            transform.localRotation = _initialRotation * Quaternion.Euler(0f, angle, 0f);
        }

        Sequence flipSequence = DOTween.Sequence();

        // First half: 0 -> 90 (tile goes edge-on)
        flipSequence.Append(
            DOVirtual.Float(startAngle, midAngle, _tileConfigs.duration / 2, ApplyAngle)
                .SetEase(_tileConfigs.firstHalfEase));

        // Tile is edge-on here, so swapping visuals is invisible
        flipSequence.AppendCallback(() =>
        {
            _isFlipped = !_isFlipped;
            callback?.Invoke();
        });

        // Second half: 90 -> 180
        flipSequence.Append(
            DOVirtual.Float(midAngle, endAngle, _tileConfigs.duration / 2, ApplyAngle)
                .SetEase(_tileConfigs.secondHalfEase));
    }
}
