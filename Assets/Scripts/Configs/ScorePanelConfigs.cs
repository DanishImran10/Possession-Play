using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/ScorePanelConfigs")]
public class ScorePanelConfigs : ScriptableObject
{
    [Header("Inactive Player")]
    [Range(0f, 1f)] public float inactivePlayerAlpha;
    public float fadeDuration;
    public Ease fadeEase;
}
