using UnityEngine;

public class UIController : MonoBehaviour
{
    [SerializeField] SearchPanel _searchPanel;

    private GameController _gameController;

    public void Initialize(GameController gameController)
    {
        _gameController = gameController;

        _searchPanel.Initialize(this);
    }

    public void SetActiveSearchPanel(bool state) => _searchPanel.gameObject.SetActive(state);
    public void CloseSearchPanel() => _gameController.CloseSearchPanel();
}
