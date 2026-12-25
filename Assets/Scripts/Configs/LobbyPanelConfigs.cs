using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/LobbyPanelConfigs")]
public class LobbyPanelConfigs : ScriptableObject
{
    [Header("Screen Glow Animation")]
    [Range(0f, 1f)] public float glowMinAlpha;
    [Range(0f, 1f)] public float glowMaxAlpha;
    public float glowDuration;
    public Ease glowEase;

    [Header("Find Match Button Animation")]
    public float buttonPulseScale;
    public float buttonPulseDuration;
    public Ease buttonPulseEase;
}
