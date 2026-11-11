using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SearchPanel : MonoBehaviour
{
    [SerializeField] private RectTransform _searchPanelRect;
    [SerializeField] Button _searchPanelCloseButton;
    [SerializeField] private TMP_InputField _searchField;
    [SerializeField] private MovieTile _movieTilePrefab;
    [SerializeField] private Transform _movieTilesParent;
    [SerializeField] private SearchPanelConfigs _panelConfigs;

    private UIController _uIController;
    private SearchController _searchController;
    private PosterCache _posterCache;
    private MovieSearchConfigs _searchConfigs;
    private MovieTile[] _movieTilesArray;
    private Vector3 _panelOriginalPosition;

    public void Initialize(UIController uIController, SearchController searchController, PosterCache posterCache, MovieSearchConfigs searchConfigs)
    {
        _uIController = uIController;
        _searchController = searchController;
        _posterCache = posterCache;
        _searchConfigs = searchConfigs;

        _panelOriginalPosition = _searchPanelRect.position;

        _searchPanelCloseButton.onClick.AddListener(ClosePanel);
        _searchField.onValueChanged.AddListener(OnValueChanged);
        _searchField.onSelect.AddListener(PlayExpandPanelAnimation);

        _searchController.onInvalidInput += DeactivateAllMovieTiles;
        _searchController.onSearchResultsReceived += RefreshMovieTiles;

        GenerateMovieTiles();
    }

    public void Show() => gameObject.SetActive(true);
    public void Hide()
    {
        CleanupSearch();
        _searchPanelRect.position = _panelOriginalPosition;
        gameObject.SetActive(false);
    }

    private void OnValueChanged(string input) => _searchController.OnSearchFieldValueChanged(input);

    private void PlayExpandPanelAnimation(string input)
    {
        _searchPanelRect.DOAnchorPosY(_panelConfigs.targetYPosition, _panelConfigs.duration).SetEase(_panelConfigs.ease);
    }

    public void CleanupSearch()
    {
        DeactivateAllMovieTiles();
        _searchField.text = "";
    }

    private void ClosePanel() => _uIController.CloseSearchPanel();


    #region MovieTiles

    private void GenerateMovieTiles()
    {
        _movieTilesArray = new MovieTile[_searchConfigs.showMovieResultsCount];
        for (int i = 0; i < _movieTilesArray.Length; i++)
        {
            MovieTile tile = Instantiate(_movieTilePrefab, _movieTilesParent);
            tile.Bind(this, _posterCache);
            SetActiveMovieTile(tile, false);
            _movieTilesArray[i] = tile;
        }
    }

    private void RefreshMovieTiles(MovieSearchResult[] searchResult)
    {
        int displayResultCount = Math.Min(_movieTilesArray.Length, searchResult.Length);
        for (int i = 0; i < displayResultCount; i++)
        {
            var movieSearchResult = searchResult[i];
            _movieTilesArray[i].Refresh(movieSearchResult.id, movieSearchResult.title, movieSearchResult.poster_path);
            SetActiveMovieTile(_movieTilesArray[i], true);
        }
    }

    public async void OnMovieTileClicked(int movieId)
    {
        MovieData movieData = await _searchController.FetchMovie(movieId);
        _uIController.OnMovieClicked(movieData);
    }

    private void DeactivateAllMovieTiles()
    {
        foreach (MovieTile tile in _movieTilesArray)
            SetActiveMovieTile(tile, false);
    }

    public void SetActiveMovieTile(MovieTile tile, bool state) => tile.gameObject.SetActive(state);

    #endregion
}
