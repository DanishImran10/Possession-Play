using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/GameplayConfigs")]
public class GameplayConfigs : ScriptableObject
{
    public int numberOfPlayers;
    public float eachTurnTimeInSecs;
    
    [Tooltip("How many consecutive missed turns before declaring match a forfeit")]
    public int terminationOnConsecutiveTurnMisses;
    
    [Tooltip("How long the room stays open for a rematch after a match ends")]
    public float roomAvailabilityTimeInSecs;
}
