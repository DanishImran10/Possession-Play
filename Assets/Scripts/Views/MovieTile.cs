using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MovieTile : MonoBehaviour
{
    [SerializeField] private Image _moviePoster;
    [SerializeField] private TextMeshProUGUI _movieName;
    [SerializeField] private Button _button;

    private int _movieId;
    private SearchController _searchController;
    private TMDBClient _tMDBClient;
    private int _currentRequestVersion;

    public void Bind(SearchController searchController, TMDBClient tMDBClient)
    {
        _searchController = searchController;
        _tMDBClient = tMDBClient;

        _button.onClick.AddListener(MovieTileClicked);
    }

    public void Refresh(int movieId, string movieName, string posterUrl)
    {
        _movieId = movieId;
        _movieName.text = movieName;

        LoadMoviePoster(posterUrl);
    }

    private async void LoadMoviePoster(string posterUrl)
    {
        _moviePoster.sprite = null;
        int requestVersion = ++_currentRequestVersion;

        Sprite poster = await _tMDBClient.LoadMoviePosterAsync(posterUrl);

        if (requestVersion != _currentRequestVersion)
        {
            if (poster != null)
                Destroy(poster);
            return;
        }

        if (poster != null)
            _moviePoster.sprite = poster;
    }

    private void MovieTileClicked()
    {
        _searchController.MovieClicked(_movieId);
    }
}
