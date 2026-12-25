using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract class HexTile : MonoBehaviour
{
    private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Outline _hexOutline;
    [SerializeField] private Renderer _renderer;
    [SerializeField] private Sprite _placeholderSprite;
    [SerializeField] private Image[] _movieOverlays;
    [SerializeField] private Image[] _moviePosters;
    [SerializeField] private TextMeshProUGUI[] _movieNames;

    protected HexData _hexData;
    protected HexTileViewConfigs _tileConfigs;
    
    private PosterLoader[] _posterLoaders;
    private MaterialPropertyBlock _mpb;
    private Vector3 _initialPosition;
    private Quaternion _initialRotation;
    private float _yAngle;
    private bool _isFlipped;
    private Color _tileColor;
    private Color _tintColor;
    private bool _isTinted;

    public void Bind(HexData hexData, HexTileViewConfigs hexTileViewConfigs, PosterCache posterCache)
    {
        _posterLoaders = new PosterLoader[_moviePosters.Length];
        for (int i = 0; i < _posterLoaders.Length; i++)
            _posterLoaders[i] = new PosterLoader(posterCache, _moviePosters[i], _placeholderSprite);

        _mpb = new MaterialPropertyBlock();
        _tileColor = _renderer.sharedMaterial.GetColor(ColorProperty);
        _initialPosition = transform.localPosition;
        _initialRotation = transform.localRotation;

        _hexData = hexData;
        _tileConfigs = hexTileViewConfigs;

        Render();

        _hexOutline.enabled = false;
    }

    protected virtual void Render()
    {
        foreach (var overlay in _movieOverlays)
            overlay.gameObject.SetActive(false);
    }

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
                categoryText = "DECADE";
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

    public void RefreshTint(bool status, Turn currentPlayer)
    {
        _isTinted = status && _hexData.hexOwner == HexOwner.Neutral;     //Claimed tiles always keep their owner's color

        if (_isTinted)
            _tintColor = _tileConfigs.GetPlayerColors(currentPlayer).playerTileTintColor;

        ApplyTileColor();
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
        _tileColor = color;
        ApplyTileColor();
    }

    private void ApplyTileColor()
    {
        Color color = _isTinted ? Color.Lerp(_tileColor, _tintColor, _tileConfigs.selectionTintStrength) : _tileColor;

        _renderer.GetPropertyBlock(_mpb);
        _mpb.SetColor(ColorProperty, color);
        _renderer.SetPropertyBlock(_mpb);
    }

    public async void PlayOverlayAnimation(string movieName, string posterUrl, Action onComplete)
    {
        foreach (var loader in _posterLoaders)
            await loader.LoadAsync(posterUrl);

        foreach (var name in _movieNames)
            name.text = movieName;

        foreach (var overlay in _movieOverlays)
            overlay.gameObject.SetActive(true);

        FadeIn(() =>
        {
            foreach (var overlay in _movieOverlays)
                overlay.gameObject.SetActive(false);

            onComplete.Invoke();
        });
    }

    private void FadeIn(Action onComplete)
    {
        Sequence sequence = DOTween.Sequence();

        foreach (var overlay in _movieOverlays)
        {
            overlay.color = new Color(overlay.color.r, overlay.color.b, overlay.color.g, _tileConfigs.initialAlpha);
            sequence.Join(overlay.DOFade(_tileConfigs.finalAlpha, _tileConfigs.overlayDuration).SetEase(_tileConfigs.fadeInEase));
        }

        sequence.OnComplete(() => DOVirtual.DelayedCall(_tileConfigs.overlayDelay, () =>
        {
            onComplete.Invoke();
        }));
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
            DOVirtual.Float(startAngle, midAngle, _tileConfigs.claimDuration / 2, ApplyAngle)
                .SetEase(_tileConfigs.claimFirstHalfEase));

        // Tile is edge-on here, so swapping visuals is invisible
        flipSequence.AppendCallback(() =>
        {
            _isFlipped = !_isFlipped;
            callback?.Invoke();
        });

        // Second half: 90 -> 180
        flipSequence.Append(
            DOVirtual.Float(midAngle, endAngle, _tileConfigs.claimDuration / 2, ApplyAngle)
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

    private void OnDestroy()
    {
        foreach (var loader in _posterLoaders)
            loader.Dispose();
    }
}
