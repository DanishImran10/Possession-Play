using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/MatchmakingPanelConfigs")]
public class MatchmakingPanelConfigs : ScriptableObject
{
    public MatchmakingMessage[] messagesArray;
    public float failedMessageDuration;

    [Header("Hex Claim Animation")]
    public Color unclaimedHexColor;
    public Color[] claimedHexColors;
    public float claimInterval;
    public float claimDuration;
    public float claimStartScale;
    public Ease claimEase;
    public float claimedHoldDuration;
    public float unclaimDuration;

    [Header("Versus Animation")]
    public float versusPulseScale;
    public float versusPulseDuration;
    public Ease versusPulseEase;

    [Header("Loading Dots Animation")]
    public int loadingDotsCount;
    public float loadingDotInterval;

    public MatchmakingMessage GetMessage(MatchmakingStatus status)
    {
        foreach (var message in messagesArray)
        {
            if (message.status == status)
                return message;
        }
        return null;
    }

    public Color GetClaimedHexColor(int hexIndex) => claimedHexColors[hexIndex % claimedHexColors.Length];
}

[System.Serializable]
public class MatchmakingMessage
{
    public MatchmakingStatus status;
    public string title;
    public string description;
    public bool showLoadingDots;
    public bool canCancel;
}
