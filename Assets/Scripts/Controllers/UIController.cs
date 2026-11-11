using UnityEngine;

public class UIController : MonoBehaviour
{
    [SerializeField] SearchPanel _searchPanel;

    private GameController _gameController;

    public void Initialize(GameController gameController, SearchController searchController, PosterCache posterCache, MovieSearchConfigs searchConfigs)
    {
        _gameController = gameController;

        _searchPanel.Initialize(this, searchController, posterCache, searchConfigs);

        _gameController.onHexSelectedOrDeselected += SetActiveSearchPanel;
    }

    private void SetActiveSearchPanel(bool state)
    {
        if (!state)
            _searchPanel.CleanupSearch();

        _searchPanel.gameObject.SetActive(state);
    }

    public void OnMovieClicked(MovieData data) => _gameController.ValidateMovieSelection(data);
    public void CloseSearchPanel() => _gameController.UnselectCurrentHex();
}