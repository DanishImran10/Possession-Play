using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MovieTile : MonoBehaviour
{
    [SerializeField] private Image _moviePoster;
    [SerializeField] private TextMeshProUGUI _movieName;
    [SerializeField] private Button _button;
    [SerializeField] private Sprite _placholderPosterSprite;

    private int _movieId;
    private SearchPanel _searchPanel;
    private PosterCache _posterCache;
    private PosterCache.PosterLease _posterLease;
    private int _currentRequestVersion;

    public void Bind(SearchPanel searchPanel, PosterCache posterCache)
    {
        _searchPanel = searchPanel;
        _posterCache = posterCache;

        _button.onClick.AddListener(MovieTileClicked);
    }

    public void Refresh(int movieId, string movieName, string posterUrl)
    {
        _movieId = movieId;
        _movieName.text = movieName;

        // Stop using the previous poster.
        _posterLease?.Dispose();
        _posterLease = null;

        _moviePoster.sprite = _placholderPosterSprite;
        LoadMoviePoster(posterUrl);
    }

    private async void LoadMoviePoster(string posterUrl)
    {
        int requestVersion = ++_currentRequestVersion;

        if (string.IsNullOrWhiteSpace(posterUrl))
            return;

        PosterCache.PosterLease lease = null;

        try
        {
            lease = await _posterCache.AcquirePosterAsync(posterUrl);

            if (this == null || requestVersion != _currentRequestVersion)
            {
                lease?.Dispose();
                return;
            }

            if (lease == null)
                return;

            _posterLease = lease;
            _moviePoster.sprite = lease.Sprite;
        }
        catch (Exception exception)
        {
            lease?.Dispose();

            if (this == null || requestVersion != _currentRequestVersion)
                return;

            Debug.LogWarning(
                $"Failed to load movie poster: {exception.Message}"
            );
        }
    }

    private void MovieTileClicked()
    {
        _searchPanel.OnMovieTileClicked(_movieId);
    }

    private void OnDestroy()
    {
        _currentRequestVersion++;

        _posterLease?.Dispose();
        _posterLease = null;

        _button.onClick.RemoveListener(MovieTileClicked);
    }
}
