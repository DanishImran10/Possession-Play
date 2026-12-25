using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/HexTileViewConfigs")]
public class HexTileViewConfigs : ScriptableObject
{
    public PlayerColors[] PlayerColorsArray;

    [Header("Text Colors")]
    public Color defaultTileTextColor;
    public Color claimedTileTextColor;

    [Header("Tile Content Colors")]
    public Color actorFrameColor;
    public Color directorFrameColor;
    public Color defaultIconColor;
    public Color claimedIconColor;

    [Header("Tile Selection")]
    [Range(0f, 1f)] public float selectionTintStrength;     //Applied to the selected tile and its neighbors

    [Header("Tile Claim Animation")]
    public float claimDuration;
    public Ease claimFirstHalfEase;
    public Ease claimSecondHalfEase;

    [Header("Tile Claim Failure Animation")]
    public float failDuration;
    public float failStrength;
    public int failVibrato;

    [Header("Tile Overlay Animation")]
    public float overlayDuration;
    public float overlayDelay;
    [Range(0f, 1f)] public float initialAlpha;
    [Range(0f, 1f)] public float finalAlpha;
    public Ease fadeInEase;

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
    public Color playerTileTintColor;
}