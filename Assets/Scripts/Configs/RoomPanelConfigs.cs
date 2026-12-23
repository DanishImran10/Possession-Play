using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/RoomPanelConfigs")]
public class RoomPanelConfigs : ScriptableObject
{
    public RoomMessage[] messagesArray;

    [Header("Room Code")]
    public int roomCodeLength;
    public Color emptyHexColor;
    public Color[] codeHexColors;

    [Header("Copy Button")]
    public string copyText;
    public string copiedText;
    public float copiedTextDuration;

    [Header("Join Error")]
    public Color messageColor;
    public Color errorMessageColor;
    public float errorShakeDuration;
    public float errorShakeStrength;

    public RoomMessage GetMessage(RoomStatus status)
    {
        foreach (var message in messagesArray)
        {
            if (message.status == status)
                return message;
        }
        return null;
    }

    public Color GetCodeHexColor(int hexIndex) => codeHexColors[hexIndex % codeHexColors.Length];
}

[System.Serializable]
public class RoomMessage
{
    public RoomStatus status;
    public string description;
    public bool isError;
}
