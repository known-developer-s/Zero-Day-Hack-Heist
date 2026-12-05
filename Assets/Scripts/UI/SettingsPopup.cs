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
    private enum FOCUS
    {
        TUTORIAL,
        CLOSE,
    }

    private const string WINDOW_TITLE = "root@null: ~/.config";
    private const string PROMPT = "$ nano ~/.config/zeroday.conf";
    private const string ON = "[ON]";
    private const string OFF = "[OFF]";
    private const string _SETTINGS = "settings";
    private const string _SETTINGS_TODO = "settings_todo";
    private const string _TUTORIAL_SHOW = "tutorial_show";
    private const string _CLOSE = "close";

    [SerializeField] private TerminalPopup _popup;

    [Header("Text")]
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _body;

    [Header("Menu")]
    [SerializeField] private MenuItemView _tutorialItem;
    [SerializeField] private MenuItemView _closeItem;

    public bool IsOpen => _popup.IsOpen;

    private FOCUS _focus;

    // 게임 중에는 사운드만 (튜토리얼, 세이브 초기화 숨김)
    private bool _showGameOptions;
    private FOCUS FirstFocus => _showGameOptions ? FOCUS.TUTORIAL : FOCUS.CLOSE;

    private void Awake()
    {
        _popup.OnCloseRequested += Close;
        _tutorialItem.Initialize(onHover: () => SetFocus(FOCUS.TUTORIAL), onClick: ToggleTutorial);
        _closeItem.Initialize(onHover: () => SetFocus(FOCUS.CLOSE), onClick: Close);
    }

    /// <summary>
    /// showGameOptions: 메인 메뉴에서만 true
    /// </summary>
    public void Open(bool showGameOptions = true)
    {
        _showGameOptions = showGameOptions;
        _tutorialItem.gameObject.SetActive(showGameOptions);

        _title.text = UIText.Get(_SETTINGS);
        _body.text = UIText.Get(_SETTINGS_TODO);
        _closeItem.SetText(UIText.Get(_CLOSE));
        RefreshTutorial();
        SetFocus(FirstFocus);

        _popup.Open(WINDOW_TITLE, PROMPT);
    }

    public void Close()
    {
        _popup.Close();
    }

    public void OnNavigate(int direction)
    {
        var index = Mathf.Clamp((int)_focus + direction, (int)FirstFocus, (int)FOCUS.CLOSE);
        SetFocus((FOCUS)index);
    }

    public void OnConfirm()
    {
        SoundPlayer.Play(SoundPlayer.SELECT);

        if (_focus == FOCUS.TUTORIAL)
            ToggleTutorial();
        else
            Close();
    }

    private void SetFocus(FOCUS focus)
    {
        _focus = focus;
        _tutorialItem.SetFocus(focus == FOCUS.TUTORIAL);
        _closeItem.SetFocus(focus == FOCUS.CLOSE);
    }

    private void ToggleTutorial()
    {
        var setting = SettingManager.Instance;
        setting.SetShowTutorial(!setting.ShowTutorial);
        RefreshTutorial();
    }

    private void RefreshTutorial()
    {
        var state = SettingManager.Instance.ShowTutorial ? ON : OFF;
        _tutorialItem.SetText($"{UIText.Get(_TUTORIAL_SHOW)} {state}");
    }
}
