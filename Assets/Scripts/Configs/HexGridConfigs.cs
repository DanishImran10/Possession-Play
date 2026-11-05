using UnityEngine;

[CreateAssetMenu(menuName = "Scriptables/HexGridConfigs")]
public class HexGridConfigs : ScriptableObject
{
    public int evenRowQuantity;
    public int oddRowQuantity;
    public float xOffset;
    public float zOffset;
}
