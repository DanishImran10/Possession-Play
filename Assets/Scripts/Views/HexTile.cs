using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HexTile : MonoBehaviour
{
    private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");

    [SerializeField] private VerticalLayoutGroup[] _layouts;
    [SerializeField] private TextMeshProUGUI[] _headingTexts;
    [SerializeField] private Image[] _portraits;
    [SerializeField] private TextMeshProUGUI[] _displayTexts;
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
        bool hasPortrait = _hexData.category == MovieCategory.Actor || _hexData.category == MovieCategory.Director;

        foreach (var layout in _layouts)
            layout.spacing = hasPortrait ? _tileConfigs.verticalSpacingWithPortrait : _tileConfigs.verticalSpacingWithoutPortrait;

        foreach (var portrait in _portraits)
            portrait.gameObject.SetActive(hasPortrait);

        if (hasPortrait)
        {
            bool hasSprite = SpriteResolver.TryGetSprite((_hexData.category, _hexData.conditionId), out Sprite sprite);
            foreach (var portrait in _portraits)
            {
                if (hasSprite)
                    portrait.sprite = sprite;
                else
                    portrait.color = new Color(0, 0, 0, 0);
            }
        }


        string categoryText;
        switch (_hexData.category)
        {
            default:
            case MovieCategory.Actor:
                categoryText = "ACTOR";
                break;
            case MovieCategory.Director:
                categoryText = "DIRECTOR";
                break;
            case MovieCategory.Genre:
                categoryText = "GENRE";
                break;
            case MovieCategory.ReleaseDecade:
                categoryText = "RELEASED IN";
                break;
        }

        foreach (var subHeadingText in _headingTexts)
            subHeadingText.text = categoryText;

        foreach (var displayText in _displayTexts)
        {
            if (hasPortrait)
                displayText.text = GetNameToDisplay(_hexData.name);
            else
                displayText.text = _hexData.name;
        }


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
