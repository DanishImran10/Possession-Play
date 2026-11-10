using UnityEngine.UI;
using UnityEngine;

public class UIController : MonoBehaviour
{
    [SerializeField] GameObject _searchPanel;
    [SerializeField] Button _searchPanelCloseButton;

    public void Initialize()
    {
        _searchPanelCloseButton.onClick.AddListener(HideSearchPanel);
    }

    public void SetActiveSearchPanel(bool state)
    {
        if (state)
            ShowSearchPanel();
        else
            HideSearchPanel();
    }
    private void ShowSearchPanel() => _searchPanel.SetActive(true);
    private void HideSearchPanel() => _searchPanel.SetActive(false);
}
