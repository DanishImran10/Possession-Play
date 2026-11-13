using System;
using UnityEngine;

public class UIController : MonoBehaviour
{
    [SerializeField] SearchPanel _searchPanel;
    [SerializeField] ScorePanel _scorePanel;

    private GameController _gameController;

    public void Initialize(GameController gameController, SearchController searchController, PosterCache posterCache, MovieSearchConfigs searchConfigs)
    {
        _gameController = gameController;

        _searchPanel.Initialize(this, searchController, posterCache, searchConfigs);
        _scorePanel.Initialize(_gameController.GetPlayersDataArray());

        _gameController.onHexSelectedOrDeselected += SetActiveSearchPanel;
        _gameController.onTimerChange += UpdateScoreView;
    }

    private void SetActiveSearchPanel(bool state, string[] conditions)
    {
        if (state)
            _searchPanel.Show(conditions);
        else
            _searchPanel.Hide();
    }

    public void OnMovieClicked(MovieData data) => _gameController.ValidateMovieSelection(data);
    public void CloseSearchPanel() => _gameController.UnselectCurrentHex();


    private void UpdateScoreView() => _scorePanel.RefreshPlayerViews();
}