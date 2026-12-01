using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// This is a poster loading helper class. It works with the PosterCache to fetch the movie poster and apply it 
/// to the _targetImage. One instance for each image. It reserves a poster lease from the Cache,
/// therefore Clear the lease before recycling the respective UI element, and Dispose it on destroying.
/// </summary>
public class PosterLoader : IDisposable
{
    private readonly PosterCache _posterCache;
    private readonly Image _targetImage;
    private readonly Sprite _placeholderSprite;

    private PosterCache.PosterLease _currentLease;

    private int _requestVersion;
    private bool _isDisposed;

    public PosterLoader(PosterCache posterCache, Image targetImage, Sprite placeholderSprite)
    {
        _posterCache = posterCache;
        _targetImage = targetImage;
        _placeholderSprite = placeholderSprite;
    }

    public async Task<bool> LoadAsync(string posterPath)
    {
        Clear();

        _targetImage.sprite = _placeholderSprite;

        if (_isDisposed)
            return false;

        int requestVersion = ++_requestVersion;

        // Release the previously displayed poster.
        ReleaseCurrentLease(true);

        if (string.IsNullOrWhiteSpace(posterPath))
            return false;

        PosterCache.PosterLease newLease = null;

        try
        {
            newLease = await _posterCache.AcquirePosterAsync(posterPath);

            // The request may have become outdated while downloading.
            if (_isDisposed ||
                requestVersion != _requestVersion ||
                _targetImage == null)
            {
                newLease?.Dispose();
                return false;
            }

            if (newLease == null)
                return false;

            _currentLease = newLease;
            _targetImage.sprite = newLease.Sprite;

            return true;
        }
        catch (Exception exception)
        {
            newLease?.Dispose();

            if (_isDisposed || requestVersion != _requestVersion)
                return false;

            Debug.LogWarning(
                $"Failed to load movie poster: {exception.Message}"
            );

            return false;
        }
    }

    public void Clear()
    {
        if (_isDisposed)
            return;

        // Invalidate any outstanding asynchronous request.
        ++_requestVersion;

        ReleaseCurrentLease(true);
    }

    private void ReleaseCurrentLease(bool clearImage)
    {
        if (_currentLease == null)
            return;

        if (clearImage && _targetImage != null &&
            _targetImage.sprite == _currentLease.Sprite)
        {
            _targetImage.sprite = null;
        }

        _currentLease.Dispose();
        _currentLease = null;
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;

        // Invalidate pending requests and release the current lease.
        ++_requestVersion;

        ReleaseCurrentLease(true);
    }
}
