using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/HexGridConfigs")]
public class HexGridConfigs : ScriptableObject
{
    [Header("Grid Dimensions")]
    public int evenRowQuantity;
    public int oddRowQuantity;
    public float xOffset;
    public float zOffset;

    [Header("Grid Colors")]
    public PlayerGridColor[] playerGridColors;

    [Header("Grid Animation")]
    public float duration;
    public float initFalloff;
    public float finalFalloff;
    public Ease falloffEase;

    public PlayerGridColor GetPlayerGridColor(Turn player)
    {
        foreach (var playerGridColor in playerGridColors)
        {
            if (playerGridColor.player == player)
                return playerGridColor;
        }
        return null;
    }
}

[System.Serializable]
public class PlayerGridColor
{
    public Turn player;
    public Color color;
}
