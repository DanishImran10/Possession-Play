using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class JoinRoomPanel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private TMP_InputField _codeField;
    [SerializeField] private Button _joinButton;
    [SerializeField] private Button _backButton;
    [SerializeField] private RoomPanelConfigs _panelConfigs;

    private LobbyUIController _lobbyUIController;
    private string _defaultDescription;
    private bool _isJoining;

    public void Initialize(LobbyUIController lobbyUIController)
    {
        _lobbyUIController = lobbyUIController;
        _defaultDescription = _descriptionText.text;

        _codeField.characterLimit = _panelConfigs.roomCodeLength;
        _codeField.onValidateInput = ValidateCodeCharacter;
        _codeField.onValueChanged.AddListener(OnCodeChanged);
        _codeField.onSubmit.AddListener(_ => OnJoinClicked());

        _joinButton.onClick.AddListener(OnJoinClicked);
        _backButton.onClick.AddListener(OnBackClicked);
        Hide();
    }

    public void Show()
    {
        _codeField.SetTextWithoutNotify(string.Empty);
        SetJoining(false);
        ShowDescription(_defaultDescription, _panelConfigs.messageColor);

        gameObject.SetActive(true);
        _codeField.ActivateInputField();
    }

    public void Hide()
    {
        DOTween.Kill(this, true);
        gameObject.SetActive(false);
    }

    public void RefreshStatus(RoomStatus status)
    {
        SetJoining(status == RoomStatus.Joining);

        RoomMessage message = _panelConfigs.GetMessage(status);
        if (message == null)
            return;

        ShowDescription(message.description, message.isError ? _panelConfigs.errorMessageColor : _panelConfigs.messageColor);

        if (message.isError)
            PlayErrorAnimation();
    }

    private void SetJoining(bool isJoining)
    {
        _isJoining = isJoining;
        _codeField.interactable = !isJoining;
        RefreshJoinButton();
    }

    private void RefreshJoinButton() => _joinButton.interactable = !_isJoining && _codeField.text.Length == _panelConfigs.roomCodeLength;

    private void ShowDescription(string description, Color color)
    {
        _descriptionText.text = description;
        _descriptionText.color = color;
    }

    private void PlayErrorAnimation()
    {
        // Completing the last shake puts the field back in its place before shaking it again
        DOTween.Kill(this, true);
        ((RectTransform)_codeField.transform).DOShakeAnchorPos(_panelConfigs.errorShakeDuration,
            new Vector2(_panelConfigs.errorShakeStrength, 0)).SetTarget(this);
    }

    private char ValidateCodeCharacter(string text, int charIndex, char addedChar)
    {
        // Room codes are uppercase. Anything else, like the spaces in a pasted message, is left out
        char upperChar = char.ToUpperInvariant(addedChar);
        bool isValid = (upperChar >= 'A' && upperChar <= 'Z') || (upperChar >= '0' && upperChar <= '9');
        return isValid ? upperChar : '\0';
    }

    private void OnCodeChanged(string code)
    {
        RefreshJoinButton();
        ShowDescription(_defaultDescription, _panelConfigs.messageColor);
    }

    private void OnJoinClicked()
    {
        if (_joinButton.interactable)
            _lobbyUIController.OnJoinRoomClicked(_codeField.text);
    }

    private void OnBackClicked() => _lobbyUIController.OnLeaveRoomClicked();

    private void OnDestroy() => DOTween.Kill(this);
}
