using TMPro;
using UnityEngine;

public class TileOption : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _text;

    public void Refresh(string name)
    {
        _text.text = name;
    }
}
