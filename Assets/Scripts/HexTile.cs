using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HexTile : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _displayText;
    [SerializeField] private TextMeshProUGUI _subHeadingText;

    public void Initialize(MovieCategory category, string displayName)
    {
        _displayText.text = displayName;

        switch (category)
        {
            default:
            case MovieCategory.Actor:
                _subHeadingText.text = "Starred";
                break;
            case MovieCategory.Director:
                _subHeadingText.text = "Directed by";
                break;
            case MovieCategory.Genre:
                _subHeadingText.text = "Genre";
                break;
            case MovieCategory.ReleaseDecade:
                _subHeadingText.text = "Released In";
                break;
        }
    }
}
