using UnityEngine;
using UnityEngine.UI;

public class SearchPanel : MonoBehaviour
{
    [SerializeField] Button _searchPanelCloseButton;

    private UIController _uIController;

    public void Initialize(UIController uIController)
    {
        _uIController = uIController;

        _searchPanelCloseButton.onClick.AddListener(ClosePanel);
    }

    private void ClosePanel() => _uIController.CloseSearchPanel();
}
