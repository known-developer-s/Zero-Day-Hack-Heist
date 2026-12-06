using TMPro;
using UnityEngine;

/// <summary>
/// 설정 팝업 (터미널 창)
/// TODO: 사운드
/// TODO: 언어 설정
/// TODO: 터미널 색상 변경
/// </summary>
public class SettingsPopup : MonoBehaviour
{
    private enum FOCUS
    {
        TUTORIAL,
        RESET,
        CLOSE,
    }

    private const string WINDOW_TITLE = "root@null: ~/.config";
    private const string PROMPT = "$ nano ~/.config/zeroday.conf";
    private const string ON = "[ON]";
    private const string OFF = "[OFF]";
    private const string _SETTINGS = "settings";
    private const string _SETTINGS_TODO = "settings_todo";
    private const string _TUTORIAL_SHOW = "tutorial_show";
    private const string _SAVE_RESET = "settings_save_reset";
    private const string _SAVE_RESET_ASK = "settings_save_reset_ask";
    private const string RESET_WINDOW_TITLE = "root@null: ~/.zeroday";
    private const string RESET_PROMPT = "$ rm -rf ~/.zeroday/save.json";
    private const string _CLOSE = "close";

    [SerializeField] private TerminalPopup _popup;

    [Header("Text")]
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _body;

    [Header("Menu")]
    [SerializeField] private MenuItemView _tutorialItem;
    [Tooltip("메인 메뉴 씬에만 연결 (빌드, 런 씬은 비워둠)")]
    [SerializeField] private MenuItemView _resetItem;
    [Tooltip("초기화 확인 팝업 (메인 메뉴 씬에만 연결, 위에 겹쳐 뜨고 ESC로 하나씩 닫힘)")]
    [SerializeField] private ConfirmPopup _confirmPopup;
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
        if (_resetItem != null)
            _resetItem.Initialize(onHover: () => SetFocus(FOCUS.RESET), onClick: PressReset);
        _closeItem.Initialize(onHover: () => SetFocus(FOCUS.CLOSE), onClick: Close);
    }

    /// <summary>
    /// showGameOptions: 메인 메뉴에서만 true
    /// </summary>
    public void Open(bool showGameOptions = true)
    {
        _showGameOptions = showGameOptions;
        _tutorialItem.gameObject.SetActive(showGameOptions);
        if (_resetItem != null)
            _resetItem.gameObject.SetActive(showGameOptions);
        RefreshReset();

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

        // 초기화 항목이 없는 씬은 건너뜀
        if ((FOCUS)index == FOCUS.RESET && (_resetItem == null || !_showGameOptions))
            index = Mathf.Clamp(index + direction, (int)FirstFocus, (int)FOCUS.CLOSE);
        SetFocus((FOCUS)index);
    }

    public void OnConfirm()
    {
        SoundPlayer.Play(SoundPlayer.SELECT);

        if (_focus == FOCUS.TUTORIAL)
            ToggleTutorial();
        else if (_focus == FOCUS.RESET)
            PressReset();
        else
            Close();
    }

    private void SetFocus(FOCUS focus)
    {
        _focus = focus;
        _tutorialItem.SetFocus(focus == FOCUS.TUTORIAL);
        _closeItem.SetFocus(focus == FOCUS.CLOSE);

        if (_resetItem != null)
            _resetItem.SetFocus(focus == FOCUS.RESET);
    }

    // 확인 팝업을 하나 더 띄우고 예를 누르면 초기화
    private void PressReset()
    {
        if (_confirmPopup == null)
            return;

        _confirmPopup.Open(RESET_WINDOW_TITLE, RESET_PROMPT, UIText.Get(_SAVE_RESET_ASK), ResetSave);
    }

    // 세이브 지우고 튜토리얼 켜고 처음부터 (부팅 스토리부터)
    private void ResetSave()
    {
        GameManager.Instance.SaveManager.DeleteSave();
        GameManager.Instance.EndRun();
        SettingManager.Instance.SetShowTutorial(true);
        MainMenuView.ResetBoot();
        SoundPlayer.Play(SoundPlayer.SHUTDOWN);
        Close();
        SceneLoader.Load(SceneLoader.MAIN_MENU);
    }

    private void RefreshReset()
    {
        if (_resetItem == null)
            return;

        _resetItem.SetText(UIText.Get(_SAVE_RESET));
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
