using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 메인 메뉴 (가상 OS 바탕화면)
/// zeroday: 보안 등급 팝업 후 빌드 씬, settings: 설정 팝업, 전원: 종료 확인
/// 키보드 위아래로 전원 / zeroday / settings 이동
/// </summary>
public class MainMenuView : MonoBehaviour
{
    private const string _GAME_TITLE = "game_title";
    private const string GAME_ICON_LABEL = "zeroday";
    private const string SETTINGS_ICON_LABEL = "settings";
    private const string QUIT_WINDOW_TITLE = "root@null: ~";
    private const string QUIT_PROMPT = "$ sudo shutdown now";
    private const string _QUIT_CONFIRM = "quit_confirm";

    [Header("Desktop")]
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TopBarView _topBar;
    [SerializeField] private DesktopIconView _gameIcon;
    [SerializeField] private DesktopIconView _settingsIcon;

    [Header("Popup")]
    [SerializeField] private NewRunPopup _newRunPopup;
    [SerializeField] private SettingsPopup _settingsPopup;
    [SerializeField] private ConfirmPopup _quitPopup;

    // 위에서부터 순서대로
    private enum FOCUS
    {
        POWER,
        GAME,
        SETTINGS,
    }

    private FOCUS _focus = FOCUS.GAME;

    // 부팅 스토리는 게임 실행당 한 번
    private static bool _hasBooted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _hasBooted = false;
    }

    private bool IsAnyPopupOpen => TerminalPopup.IsAnyOpen;

    public void Initialize()
    {
        _title.text = UIText.Get(_GAME_TITLE);

        _gameIcon.SetLabel(GAME_ICON_LABEL);
        _gameIcon.OnHover += () => SetFocus(FOCUS.GAME);
        _gameIcon.OnOpen += OpenNewRun;

        _settingsIcon.SetLabel(SETTINGS_ICON_LABEL);
        _settingsIcon.OnHover += () => SetFocus(FOCUS.SETTINGS);
        _settingsIcon.OnOpen += OpenSettings;

        _topBar.Power.OnHover += () => SetFocus(FOCUS.POWER);
        _topBar.Power.OnOpen += OpenQuit;

        SetFocus(FOCUS.GAME);
    }

    /// <summary>
    /// 메인 화면 진입 스토리 (처음 켰을 때는 부팅 스토리 먼저)
    /// </summary>
    public void PlayEnterStory()
    {
        if (_hasBooted)
        {
            PlayStory(StoryTrigger.MAIN_AFTER, next: null);
            return;
        }

        _hasBooted = true;
        PlayStory(StoryTrigger.MAIN_BEFORE, next: () => PlayStory(StoryTrigger.MAIN_AFTER, next: null));
    }

    private void PlayStory(StoryTrigger trigger, Action next)
    {
        var gameManager = GameManager.Instance;
        var story = gameManager.Story;
        var context = gameManager.SaveManager.GetStoryContext();
        var result = story.Events.Evaluate(trigger, context, story.Random);

        if (!result.IsAppear || !story.Dialogues.HasGroup(result.GroupId))
        {
            next?.Invoke();
            return;
        }

        gameManager.StoryPlayer.Play(result.GroupId, result.View, next);
    }

    public void OnNavigate(int direction)
    {
        if (_quitPopup.IsOpen)
        {
            _quitPopup.OnNavigate(direction);
            return;
        }

        if (_newRunPopup.IsOpen)
        {
            _newRunPopup.OnNavigate(direction);
            return;
        }

        if (_settingsPopup.IsOpen)
        {
            _settingsPopup.OnNavigate(direction);
            return;
        }

        var index = Mathf.Clamp((int)_focus + direction, (int)FOCUS.POWER, (int)FOCUS.SETTINGS);
        SetFocus((FOCUS)index);
    }

    public void OnSwitch(int direction)
    {
        if (_quitPopup.IsOpen)
            _quitPopup.OnNavigate(direction);
        else if (_newRunPopup.IsOpen)
            _newRunPopup.ChangeLevel(direction);
    }

    public void OnConfirm()
    {
        if (_quitPopup.IsOpen)
        {
            _quitPopup.OnConfirm();
            return;
        }

        if (_newRunPopup.IsOpen)
        {
            _newRunPopup.OnConfirm();
            return;
        }

        if (_settingsPopup.IsOpen)
        {
            _settingsPopup.OnConfirm();
            return;
        }

        switch (_focus)
        {
            case FOCUS.POWER:
                OpenQuit();
                break;
            case FOCUS.GAME:
                OpenNewRun();
                break;
            case FOCUS.SETTINGS:
                OpenSettings();
                break;
        }
    }

    public void OnCancel()
    {
        // 열린 팝업이 있으면 맨 위부터 닫음
        if (TerminalPopup.TryCloseTop())
            return;

        OpenQuit();
    }

    private void SetFocus(FOCUS focus)
    {
        _focus = focus;
        _topBar.Power.SetSelected(focus == FOCUS.POWER);
        _gameIcon.SetSelected(focus == FOCUS.GAME);
        _settingsIcon.SetSelected(focus == FOCUS.SETTINGS);
    }

    private void OpenNewRun()
    {
        if (IsAnyPopupOpen)
            return;

        var gameManager = GameManager.Instance;
        var maxUnlocked = gameManager.SaveManager.GetMaxUnlockedSecurity();

        _newRunPopup.Open(gameManager.SelectedSecurityLevel, maxUnlocked, onStart: StartRun, onBack: null);
    }

    private void OpenSettings()
    {
        if (IsAnyPopupOpen)
            return;

        _settingsPopup.Open();
    }

    private void OpenQuit()
    {
        if (IsAnyPopupOpen)
            return;

        _quitPopup.Open(QUIT_WINDOW_TITLE, QUIT_PROMPT, UIText.Get(_QUIT_CONFIRM), onYes: Quit);
    }

    private void StartRun(int securityLevel)
    {
        GameManager.Instance.SelectSecurityLevel(securityLevel);
        SceneLoader.Load(SceneLoader.BUILD);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
