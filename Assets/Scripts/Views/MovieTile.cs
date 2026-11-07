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

    public void Bind(SearchController searchController)
    {
        _searchController = searchController;

        _button.onClick.AddListener(MovieTileClicked);
    }

    public void Refresh(int movieId, string movieName)
    {
        _movieId = movieId;
        _movieName.text = movieName;
    }

    private void MovieTileClicked()
    {
        _searchController.MovieClicked(_movieId);
    }
}
