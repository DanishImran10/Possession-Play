using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/SearchPanelConfigs")]
public class SearchPanelConfigs : ScriptableObject
{
    [Header("Animation")]
    public float targetYPosition;
    public float duration;
    public Ease ease;
}
