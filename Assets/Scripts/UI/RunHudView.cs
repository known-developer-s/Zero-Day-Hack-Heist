using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 런 씬 바깥 UI (상단 바, 창 제목, 콘솔 로그, ESC 메뉴)
/// </summary>
public class RunHudView : MonoBehaviour
{
    private const string WINDOW_TITLE_FORMAT = "root@null: /aegis/sector_{0:00}";
    private const string MENU_PROMPT = "$ ps aux | grep zeroday";
    private const string PICKER_PROMPT = "$ ls ./modules";
    private const string QUIT_WINDOW_TITLE = "root@null: ~";
    private const string QUIT_PROMPT = "$ sudo shutdown now";
    private const string _MENU = "menu";
    private const string _SETTINGS = "settings";
    private const string _CLOSE = "close";
    private const string _QUIT_CONFIRM = "quit_confirm";
    private const string _RUN_QUIT = "run_quit";
    private const string _RESTART_CONFIRM = "restart_confirm";
    private const string RESTART_PROMPT = "$ kill -9 zeroday";
    private const string HACK_PROMPT = "$ ./exploit --run";
    private const string POWER_PROMPT = "$ systemctl";
    private const string _SHUTDOWN = "shutdown";

    // 콘솔 로그 숨기면 본문 창을 아래까지 늘림
    private const float CONTENT_BOTTOM_WITH_LOG = 156f;
    private const float CONTENT_BOTTOM = 24f;

    [Header("System")]
    [SerializeField] private TMP_Text _windowTitle;
    [SerializeField] private TopBarView _topBar;
    [SerializeField] private BuildLogView _log;
    [SerializeField] private RectTransform _content;

    [Header("Popup")]
    [SerializeField] private MenuPopup _menuPopup;
    [SerializeField] private SettingsPopup _settingsPopup;
    [SerializeField] private ConfirmPopup _confirmPopup;

    private Action _onQuitRun;

    public void Initialize(Action onQuitRun)
    {
        _onQuitRun = onQuitRun;
        _log.Clear();
        _topBar.Power.OnOpen += OpenPowerMenu;
        _topBar.Power.OnHover += () => _topBar.Power.SetSelected(true);
        _topBar.Power.OnExit += () => _topBar.Power.SetSelected(false);
    }

    public void SetLogVisible(bool isVisible)
    {
        _log.gameObject.SetActive(isVisible);

        var offset = _content.offsetMin;
        offset.y = isVisible ? CONTENT_BOTTOM_WITH_LOG : CONTENT_BOTTOM;
        _content.offsetMin = offset;
    }

    /// <summary>
    /// 예/아니오 확인 (해킹 시작 등)
    /// </summary>
    public void OpenConfirm(string message, Action onYes)
    {
        if (TerminalPopup.IsAnyOpen)
            return;

        _confirmPopup.Open(_windowTitle.text, HACK_PROMPT, message, onYes, defaultYes: true);
    }

    /// <summary>
    /// 처음부터 다시 시작할지 확인
    /// </summary>
    public void OpenRestartConfirm(Action onYes)
    {
        if (_confirmPopup.IsOpen)
            return;

        _confirmPopup.Open(_windowTitle.text, RESTART_PROMPT, UIText.Get(_RESTART_CONFIRM), onYes);
    }

    public void SetSector(int sector)
    {
        _windowTitle.text = string.Format(WINDOW_TITLE_FORMAT, sector);
    }

    public void AddLog(string line)
    {
        _log.AddLine(line);
    }

    public void OnNavigate(int direction)
    {
        if (_confirmPopup.IsOpen)
            _confirmPopup.OnNavigate(direction);
        else if (_menuPopup.IsOpen)
            _menuPopup.OnNavigate(direction);
        else if (_settingsPopup.IsOpen)
            _settingsPopup.OnNavigate(direction);
    }

    public void OnSwitch(int direction)
    {
        if (_confirmPopup.IsOpen)
            _confirmPopup.OnNavigate(direction);
    }

    /// <summary>
    /// 팝업이 열려 있으면 팝업이 확인 키를 먹음
    /// </summary>
    public bool TryConfirm()
    {
        if (_confirmPopup.IsOpen)
            _confirmPopup.OnConfirm();
        else if (_menuPopup.IsOpen)
            _menuPopup.OnConfirm();
        else if (_settingsPopup.IsOpen)
            _settingsPopup.OnConfirm();
        else
            return TerminalPopup.IsAnyOpen;

        return true;
    }

    public void OnCancel()
    {
        // 열린 팝업이 있으면 맨 위부터 닫고, 없으면 메뉴
        if (TerminalPopup.TryCloseTop())
            return;

        OpenMenu();
    }

    // ESC 메뉴: 설정, 전투 종료, 닫기 (닫기는 창만 닫음)
    private void OpenMenu()
    {
        var labels = new[] { UIText.Get(_SETTINGS), UIText.Get(_RUN_QUIT), UIText.Get(_CLOSE) };
        var actions = new Action[] { OpenSettings, _onQuitRun, null };

        _menuPopup.Open(_windowTitle.text, MENU_PROMPT, UIText.Get(_MENU), labels, actions);
    }

    /// <summary>
    /// 모듈 고르기 같은 목록 선택 (ESC로 닫으면 취소)
    /// </summary>
    public void OpenPicker(string title, string[] labels, Action[] actions)
    {
        _menuPopup.Open(_windowTitle.text, PICKER_PROMPT, title, labels, actions);
    }

    private void OpenSettings()
    {
        // 게임 중에는 사운드 설정만
        _settingsPopup.Open(showGameOptions: false);
    }

    // 상단 바 전원: 설정, 프로그램 종료, 닫기
    private void OpenPowerMenu()
    {
        if (TerminalPopup.IsAnyOpen)
            return;

        var labels = new[] { UIText.Get(_SETTINGS), UIText.Get(_SHUTDOWN), UIText.Get(_CLOSE) };
        var actions = new Action[] { OpenSettings, OpenQuit, null };

        _menuPopup.Open(_windowTitle.text, POWER_PROMPT, UIText.Get(_MENU), labels, actions);
    }

    private void OpenQuit()
    {
        if (TerminalPopup.IsAnyOpen)
            return;

        _confirmPopup.Open(QUIT_WINDOW_TITLE, QUIT_PROMPT, UIText.Get(_QUIT_CONFIRM), onYes: Quit);
    }

    private void Quit()
    {
        SoundPlayer.Play(SoundPlayer.SHUTDOWN);
#if UNITY_EDITOR
        SceneLoader.Load(SceneLoader.MAIN_MENU);
#endif
    }
}
