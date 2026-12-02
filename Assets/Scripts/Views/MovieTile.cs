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
    private PosterLoader _posterLoader;

    public void Bind(SearchPanel searchPanel, PosterCache posterCache)
    {
        _searchPanel = searchPanel;

        _posterLoader = new PosterLoader(posterCache, _moviePoster, _placholderPosterSprite);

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
        await _posterLoader.LoadAsync(posterUrl);
    }

    private void MovieTileClicked()
    {
        _searchPanel.OnMovieTileClicked(_movieId);
    }

    private void OnDestroy()
    {
        _posterLoader.Dispose();

        _button.onClick.RemoveListener(MovieTileClicked);
    }
}
