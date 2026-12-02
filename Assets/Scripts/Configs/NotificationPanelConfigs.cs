using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/NotificationPanelConfigs")]
public class NotificationPanelConfigs : ScriptableObject
{
    public Notification[] notificationsArray;
    public float notificationDuration;

    public Notification GetNotifications(NotificationEvent notificationEvent)
    {
        foreach (var notification in notificationsArray)
        {
            if (notification.eventType == notificationEvent)
                return notification;
        }
        return null;
    }
}


[System.Serializable]
public class Notification
{
    public NotificationEvent eventType;
    public string text;
}

public enum NotificationEvent
{
    ClaimFailed,
    TurnMissed,
}