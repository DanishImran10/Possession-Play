using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract class HexTile : MonoBehaviour
{
    private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");

    [SerializeField] protected Outline _hexOutline;
    [SerializeField] protected Renderer _renderer;

    protected HexData _hexData;
    protected HexTileViewConfigs _tileConfigs;
    protected MaterialPropertyBlock _mpb;
    protected Quaternion _initialRotation;
    protected float _yAngle;
    protected bool _isFlipped;

    public void Bind(HexData hexData, HexTileViewConfigs hexTileViewConfigs)
    {
        _mpb = new MaterialPropertyBlock();
        _initialRotation = transform.localRotation;

        _hexData = hexData;
        _tileConfigs = hexTileViewConfigs;

        Render();

        _hexOutline.enabled = false;
    }

    protected abstract void Render();

    protected string GetCategoryText(MovieCategory category)
    {
        string categoryText;
        switch (category)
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
        return categoryText;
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
                OnTileAnimationComplete();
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

    protected abstract void OnTileAnimationComplete();
}
