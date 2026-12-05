using TMPro;
using UnityEngine;

/// <summary>
/// 설정 팝업 (터미널 창)
/// TODO: 사운드
/// TODO: 언어 설정
/// TODO: 세이브 데이터 초기화
/// TODO: 터미널 색상 변경
/// </summary>
public class SettingsPopup : MonoBehaviour
{
    private const string WINDOW_TITLE = "root@null: ~/.config";
    private const string PROMPT = "$ nano ~/.config/zeroday.conf";
    private const string _SETTINGS = "settings";
    private const string _SETTINGS_TODO = "settings_todo";
    private const string _CLOSE = "close";

    [SerializeField] private TerminalPopup _popup;

    [Header("Text")]
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _body;

    [Header("Menu")]
    [SerializeField] private MenuItemView _closeItem;

    public bool IsOpen => _popup.IsOpen;

    private void Awake()
    {
        _popup.OnCloseRequested += Close;
        _closeItem.Initialize(onHover: () => _closeItem.SetFocus(true), onClick: Close);
    }

    public void Open()
    {
        _title.text = UIText.Get(_SETTINGS);
        _body.text = UIText.Get(_SETTINGS_TODO);
        _closeItem.SetText(UIText.Get(_CLOSE));
        _closeItem.SetFocus(true);

        _popup.Open(WINDOW_TITLE, PROMPT);
    }

    public void Close()
    {
        _popup.Close();
    }

    public void OnConfirm()
    {
        SoundPlayer.Play(SoundPlayer.SELECT);
        Close();
    }
}
