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
    [SerializeField] private TileOption _tileOptionPrefab;
    [SerializeField] private Transform _tileOptionsParent;
    [SerializeField] private SearchPanelConfigs _panelConfigs;

    private UIController _uIController;
    private SearchController _searchController;
    private PosterCache _posterCache;
    private MovieSearchConfigs _searchConfigs;
    private MovieTile[] _movieTilesArray;
    private TileOption[] _tileOptionsArray;

    public void Initialize(UIController uIController, SearchController searchController, PosterCache posterCache, MovieSearchConfigs searchConfigs)
    {
        _uIController = uIController;
        _searchController = searchController;
        _posterCache = posterCache;
        _searchConfigs = searchConfigs;

        _searchPanelCloseButton.onClick.AddListener(ClosePanel);
        _searchField.onValueChanged.AddListener(OnValueChanged);
        _searchField.onSelect.AddListener(PlayExpandPanelAnimation);

        _searchController.onInvalidInput += DeactivateAllMovieTiles;
        _searchController.onSearchResultsReceived += RefreshMovieTiles;

        GenerateMovieTiles();
        GenerateTileOptions();
    }

    public void Show(string[] model)
    {
        RefreshTileOptions(model);
        gameObject.SetActive(true);
        CollapsePanel();
    }
    public void Hide()
    {
        CleanupSearch();
        _searchPanelRect.DOKill();
        gameObject.SetActive(false);
    }

    private void OnValueChanged(string input) => _searchController.OnSearchFieldValueChanged(input);

    /// <summary>
    /// Shows only the tile options and the search field. Tile options can take any number of rows,
    /// so the position is calculated from the layout instead of being fixed.
    /// </summary>
    private void CollapsePanel()
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(_searchPanelRect);

        RectTransform searchFieldRect = (RectTransform)_searchField.transform;
        Vector3 searchFieldBottom = searchFieldRect.TransformPoint(new Vector3(0f, searchFieldRect.rect.yMin));
        float searchFieldBottomY = _searchPanelRect.InverseTransformPoint(searchFieldBottom).y;

        _searchPanelRect.DOKill();
        _searchPanelRect.anchoredPosition = new Vector2(_searchPanelRect.anchoredPosition.x, _panelConfigs.collapsedBottomSpacing - searchFieldBottomY);
    }

    private void PlayExpandPanelAnimation(string input)
    {
        _searchPanelRect.DOAnchorPosY(_panelConfigs.targetYPosition, _panelConfigs.duration).SetEase(_panelConfigs.ease);
    }

    public void CleanupSearch()
    {
        DeactivateAllMovieTiles();
        DeactivateAllTileOptions();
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

    private void SetActiveMovieTile(MovieTile tile, bool state) => tile.gameObject.SetActive(state);

    #endregion

    #region TileOptions

    private void GenerateTileOptions()
    {
        _tileOptionsArray = new TileOption[_searchConfigs.showTileOptionsCount];
        for (int i = 0; i < _tileOptionsArray.Length; i++)
        {
            TileOption option = Instantiate(_tileOptionPrefab, _tileOptionsParent);
            SetActiveTileOption(option, false);
            _tileOptionsArray[i] = option;
        }
    }

    private void RefreshTileOptions(string[] conditions)
    {
        DeactivateAllTileOptions();

        for (int i = 0; i < conditions.Length; i++)
        {
            SetActiveTileOption(_tileOptionsArray[i], true);
            _tileOptionsArray[i].Refresh(conditions[i], i == 0);     //First condition belongs to the selected tile
        }
    }

    private void DeactivateAllTileOptions()
    {
        foreach (TileOption option in _tileOptionsArray)
            SetActiveTileOption(option, false);
    }
    private void SetActiveTileOption(TileOption option, bool state) => option.gameObject.SetActive(state);

    #endregion
}
