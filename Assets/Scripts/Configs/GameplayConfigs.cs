using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/GameplayConfigs")]
public class GameplayConfigs : ScriptableObject
{
    public int numberOfPlayers;
    public float eachTurnTimeInSecs;
}
