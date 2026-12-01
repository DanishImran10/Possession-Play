using DG.Tweening;
using TMPro;
using UnityEngine;

public class NotificationPanel : MonoBehaviour
{
    [SerializeField] private GameObject _panel;
    [SerializeField] private TextMeshProUGUI _panelText;
    [SerializeField] private NotificationPanelConfigs _panelConfigs;

    public void Initialize()
    {
        _panelText.text = "";
        Hide();
    }

    public void Show(NotificationEvent notificationEvent)
    {
        Notification notification = _panelConfigs.GetNotifications(notificationEvent);
        _panelText.text = notification.text;
        _panel.SetActive(true);

        DOVirtual.DelayedCall(_panelConfigs.notificationDuration, () =>
        {
            Hide();
        });
    }

    public void Hide() => _panel.SetActive(false);
}