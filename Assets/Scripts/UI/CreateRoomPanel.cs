using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CreateRoomPanel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private Image[] _codeHexImagesArray;
    [SerializeField] private TextMeshProUGUI[] _codeTextsArray;
    [SerializeField] private Button _copyButton;
    [SerializeField] private TextMeshProUGUI _copyButtonText;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private RoomPanelConfigs _panelConfigs;

    private LobbyUIController _lobbyUIController;
    private string _roomCode;

    public void Initialize(LobbyUIController lobbyUIController)
    {
        _lobbyUIController = lobbyUIController;
        _copyButton.onClick.AddListener(OnCopyClicked);
        _cancelButton.onClick.AddListener(OnCancelClicked);
        Hide();
    }

    public void Show(RoomStatus status, string roomCode)
    {
        RoomMessage message = _panelConfigs.GetMessage(status);
        if (message != null)
        {
            _descriptionText.text = message.description;
            _descriptionText.color = message.isError ? _panelConfigs.errorMessageColor : _panelConfigs.messageColor;
        }

        RefreshRoomCode(status == RoomStatus.WaitingForFriend ? roomCode : string.Empty);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        ResetCopyButton();
        gameObject.SetActive(false);
    }

    private void RefreshRoomCode(string roomCode)
    {
        _roomCode = roomCode;
        _copyButton.interactable = !string.IsNullOrEmpty(roomCode);

        for (int i = 0; i < _codeTextsArray.Length; i++)
        {
            bool hasLetter = i < roomCode.Length;
            _codeTextsArray[i].text = hasLetter ? roomCode[i].ToString() : string.Empty;
            _codeHexImagesArray[i].color = hasLetter ? _panelConfigs.GetCodeHexColor(i) : _panelConfigs.emptyHexColor;
        }
    }

    private void OnCopyClicked()
    {
        GUIUtility.systemCopyBuffer = _roomCode;

        DOTween.Kill(this);
        _copyButtonText.text = _panelConfigs.copiedText;
        DOVirtual.DelayedCall(_panelConfigs.copiedTextDuration, ResetCopyButton).SetTarget(this);
    }

    private void ResetCopyButton()
    {
        DOTween.Kill(this);
        _copyButtonText.text = _panelConfigs.copyText;
    }

    private void OnCancelClicked() => _lobbyUIController.OnLeaveRoomClicked();

    private void OnDestroy() => DOTween.Kill(this);
}
