using DG.Tweening;
using System;
using UnityEngine;

public abstract class HexTile : MonoBehaviour
{
    private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Outline _hexOutline;
    [SerializeField] private Renderer _renderer;

    protected HexData _hexData;
    protected HexTileViewConfigs _tileConfigs;
    
    private MaterialPropertyBlock _mpb;
    private Vector3 _initialPosition;
    private Quaternion _initialRotation;
    private float _yAngle;
    private bool _isFlipped;

    public void Bind(HexData hexData, HexTileViewConfigs hexTileViewConfigs)
    {
        _mpb = new MaterialPropertyBlock();
        _initialPosition = transform.localPosition;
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
            DOVirtual.Float(startAngle, midAngle, _tileConfigs.failDuration / 2, ApplyAngle)
                .SetEase(_tileConfigs.claimFirstHalfEase));

        // Tile is edge-on here, so swapping visuals is invisible
        flipSequence.AppendCallback(() =>
        {
            _isFlipped = !_isFlipped;
            callback?.Invoke();
        });

        // Second half: 90 -> 180
        flipSequence.Append(
            DOVirtual.Float(midAngle, endAngle, _tileConfigs.failDuration / 2, ApplyAngle)
                .SetEase(_tileConfigs.claimSecondHalfEase));
    }

    public void PlayTileClaimFailedAnimation()
    {
        transform.localPosition = _initialPosition;

        float stepDuration = _tileConfigs.failDuration / _tileConfigs.failVibrato;

        Sequence sequence = DOTween.Sequence();

        for (int i = 0; i < _tileConfigs.failVibrato; i++)
        {
            float direction = i % 2 == 0 ? 1f : -1f;

            Vector3 offset = new Vector3(direction * _tileConfigs.failStrength, 0f, 0f);

            sequence.Append(
                transform.DOLocalMove(_initialPosition + offset, stepDuration * 0.5f)
            );

            sequence.Append(
                transform.DOLocalMove(_initialPosition, stepDuration * 0.5f)
            );
        }

        sequence.OnComplete(() =>
        {
            transform.localPosition = _initialPosition;
        });
    }

    protected abstract void OnTileAnimationComplete();
}
