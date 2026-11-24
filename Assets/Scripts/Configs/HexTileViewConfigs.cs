using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/HexTileViewConfigs")]
public class HexTileViewConfigs : ScriptableObject
{
    public PlayerColors[] PlayerColorsArray;

    [Header("Layout")]
    public float verticalSpacingWithPortrait;
    public float verticalSpacingWithoutPortrait;

    [Header("Tile Animation")]
    public float duration;
    public Ease firstHalfEase;
    public Ease secondHalfEase;

    public PlayerColors GetPlayerColors(Turn player)
    {
        foreach (var playerColors in PlayerColorsArray)
        {
            if (playerColors.player == player)
                return playerColors;
        }
        return null;
    }
}


[System.Serializable]
public class PlayerColors
{
    public Turn player;
    public Color playerTileColor;
    public Color playerTileOutlineColor;
}