using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 메인 메뉴
/// 타이틀: 스토리 모드 / 샌드박스 모드 / 설정 / 종료
/// 스토리 모드: 가상 OS 데스크톱 (애플리케이션 고르기), ESC로 타이틀
/// </summary>
public class MainMenuView : MonoBehaviour
{
    private const string _TITLE = "title_main";
    private const string _SUBTITLE = "title_sub";
    private const string _HINT = "title_hint";
    private const string _STORY = "story_mode";
    private const string _SANDBOX = "sandbox_mode";
    private const string _SANDBOX_SOON = "sandbox_soon";
    private const string _SETTINGS = "settings";
    private const string _QUIT = "quit";
    private const string _APP_GAME = "app_zeroday";
    private const string _APP_GAME_DESC = "app_zeroday_desc";
    private const string _APP_SETTINGS_DESC = "app_settings_desc";
    private const string _APP_SHUTDOWN = "app_shutdown";
    private const string _APP_STATS = "app_stats";
    private const string _APP_STATS_DESC = "app_stats_desc";
    private const string _POWER = "power";
    private const string QUIT_WINDOW_TITLE = "root@null: ~";
    private const string QUIT_PROMPT = "$ sudo shutdown now";
    private const string _QUIT_CONFIRM = "quit_confirm";
    private const string _NEW_GAME = "new_game";
    private const string _CONTINUE = "continue_game";
    private const string _NEW_GAME_CONFIRM = "new_game_confirm";
    private const string NEW_GAME_PROMPT = "$ rm -rf ./save";

    [Header("Title")]
    [SerializeField] private GameObject _titleRoot;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _subtitle;
    [SerializeField] private TMP_Text _hint;
    [SerializeField] private MenuRowView _storyItem;
    [SerializeField] private MenuRowView _sandboxItem;
    [SerializeField] private MenuRowView _settingsItem;
    [SerializeField] private MenuRowView _quitItem;

    [Header("Story Mode")]
    [SerializeField] private MenuRowView _newGameItem;
    [SerializeField] private MenuRowView _continueItem;

    [Header("Desktop")]
    [SerializeField] private TopBarView _topBar;
    [SerializeField] private MenuRowView _gameApp;
    [SerializeField] private MenuRowView _statsApp;
    [SerializeField] private MenuRowView _settingsApp;
    [SerializeField] private MenuRowView _shutdownApp;
    [SerializeField] private NewRunPanel _newRunPanel;

    [Header("Popup")]
    [SerializeField] private SettingsPopup _settingsPopup;
    [SerializeField] private ConfirmPopup _quitPopup;

    // 타이틀 메뉴 순서
    private enum TITLE
    {
        STORY,
        SANDBOX,
        SETTINGS,
        QUIT,
    }

    // 데스크톱: 위에서부터 순서대로
    private enum DESKTOP
    {
        POWER,
        GAME,
        STATS,
        SETTINGS,
        SHUTDOWN,
    }

    private TITLE _titleFocus = TITLE.STORY;
    private DESKTOP _desktopFocus = DESKTOP.GAME;
    private bool _isDesktop;

    // 스토리 모드 옆 새 게임 / 이어하기 (0: 새 게임, 1: 이어하기)
    private bool _isStoryOpen;
    private int _storyFocus;
    private const int STORY_CONTINUE = 0;
    private const int STORY_NEW_GAME = 1;
    private Vector2 _newGamePosition;
    private bool _hasNewGamePosition;

    // 부팅 스토리는 게임 실행당 한 번
    private static bool _hasBooted;

    // 빌드 중지하고 돌아오면 데스크톱부터
    private static bool _openDesktop;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _hasBooted = false;
        _openDesktop = false;
    }

    public static void OpenDesktopOnLoad()
    {
        _openDesktop = true;
    }

    /// <summary>
    /// 세이브 초기화 후 부팅 스토리 다시 보이게
    /// </summary>
    public static void ResetBoot()
    {
        _hasBooted = false;
    }

    private bool IsAnyPopupOpen => TerminalPopup.IsAnyOpen;

    public void Initialize()
    {
        _title.text = UIText.Get(_TITLE);
        _subtitle.text = UIText.Get(_SUBTITLE);
        _hint.text = UIText.Get(_HINT);

        _storyItem.SetText(UIText.Get(_STORY));
        _storyItem.Initialize(() => SetTitleFocus(TITLE.STORY), OpenStoryMenu);
        _newGameItem.SetText(UIText.Get(_NEW_GAME));
        _continueItem.Initialize(() => SetStoryFocus(STORY_CONTINUE), ContinueGame);
        _newGameItem.Initialize(() => SetStoryFocus(STORY_NEW_GAME), StartNewGame);
        _continueItem.SetText(UIText.Get(_CONTINUE));
        CloseStoryMenu();
        _sandboxItem.SetText(UIText.Get(_SANDBOX), UIText.Get(_SANDBOX_SOON));
        _sandboxItem.SetInteractable(false);
        _sandboxItem.Initialize(() => SetTitleFocus(TITLE.SANDBOX), DenySandbox);
        _settingsItem.SetText(UIText.Get(_SETTINGS));
        _settingsItem.Initialize(() => SetTitleFocus(TITLE.SETTINGS), OpenSettings);
        _quitItem.SetText(UIText.Get(_QUIT));
        _quitItem.Initialize(() => SetTitleFocus(TITLE.QUIT), OpenQuit);

        _gameApp.SetText(UIText.Get(_APP_GAME), UIText.Get(_APP_GAME_DESC));
        _gameApp.Initialize(() => SetDesktopFocus(DESKTOP.GAME), ToggleNewRun);
        _statsApp.SetText(UIText.Get(_APP_STATS), UIText.Get(_APP_STATS_DESC));
        _statsApp.Initialize(() => SetDesktopFocus(DESKTOP.STATS), OpenStats);
        _settingsApp.SetText(UIText.Get(_SETTINGS), UIText.Get(_APP_SETTINGS_DESC));
        _settingsApp.Initialize(() => SetDesktopFocus(DESKTOP.SETTINGS), () =>
        {
            CloseNewRun();
            OpenSettings();
        });

        _shutdownApp.SetText(UIText.Get(_APP_SHUTDOWN));
        _shutdownApp.Initialize(() => SetDesktopFocus(DESKTOP.SHUTDOWN), BackToTitle);

        _topBar.Power.SetLabel(UIText.Get(_POWER));
        _topBar.Power.OnHover += () => SetDesktopFocus(DESKTOP.POWER);
        _topBar.Power.OnOpen += OpenQuit;

        if (_openDesktop)
        {
            _openDesktop = false;
            ShowDesktop();
            return;
        }

        ShowTitle();
    }

    /// <summary>
    /// 데스크톱 진입 스토리 (처음 켰을 때는 부팅 스토리 먼저)
    /// </summary>
    public void PlayEnterStory()
    {
        if (_hasBooted)
        {
            PlayBootAndStory();
            return;
        }

        // 부팅 로그 끝나고 부팅음
        _hasBooted = true;
        PlayStory(StoryTrigger.MAIN_BEFORE, next: PlayBootAndStory);
    }

    private void PlayBootAndStory()
    {
        SoundPlayer.Play(SoundPlayer.BOOT);
        PlayStory(StoryTrigger.MAIN_AFTER, next: null);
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

        if (_settingsPopup.IsOpen)
        {
            _settingsPopup.OnNavigate(direction);
            return;
        }

        if (_newRunPanel.IsOpen)
        {
            _newRunPanel.OnNavigate(direction);
            return;
        }

        if (_isDesktop)
        {
            var desktop = Mathf.Clamp((int)_desktopFocus + direction, (int)DESKTOP.POWER, (int)DESKTOP.SHUTDOWN);
            SetDesktopFocus((DESKTOP)desktop);
            return;
        }

        // 스토리 메뉴 열려 있으면 위아래로 이어하기 / 새 게임
        if (_isStoryOpen)
        {
            var next = Mathf.Clamp(_storyFocus + direction, STORY_CONTINUE, STORY_NEW_GAME);
            if (next == STORY_CONTINUE && !_continueItem.IsInteractable)
                return;

            SetStoryFocus(next);
            return;
        }

        var title = Mathf.Clamp((int)_titleFocus + direction, (int)TITLE.STORY, (int)TITLE.QUIT);
        SetTitleFocus((TITLE)title);
    }

    public void OnSwitch(int direction)
    {
        if (_quitPopup.IsOpen)
            _quitPopup.OnNavigate(direction);
        else if (!IsAnyPopupOpen && _newRunPanel.IsOpen)
            _newRunPanel.ChangeLevel(direction);
        else if (!IsAnyPopupOpen && !_isDesktop)
            SwitchStoryMenu(direction);
    }

    // 타이틀 좌우: 스토리 모드에서 오른쪽이면 열고 왼쪽이면 닫음
    private void SwitchStoryMenu(int direction)
    {
        if (!_isStoryOpen)
        {
            if (direction > 0 && _titleFocus == TITLE.STORY)
                OpenStoryMenu();
            return;
        }

        // 왼쪽이면 닫기
        if (direction < 0)
            CloseStoryMenu();
    }

    public void OnConfirm()
    {
        if (_quitPopup.IsOpen)
        {
            _quitPopup.OnConfirm();
            return;
        }

        if (_settingsPopup.IsOpen)
        {
            _settingsPopup.OnConfirm();
            return;
        }

        if (_newRunPanel.IsOpen)
        {
            _newRunPanel.OnConfirm();
            return;
        }

        if (_isDesktop)
        {
            ConfirmDesktop();
            return;
        }

        switch (_titleFocus)
        {
            case TITLE.STORY:
                if (!_isStoryOpen)
                    OpenStoryMenu();
                else if (_storyFocus == STORY_CONTINUE)
                    ContinueGame();
                else
                    StartNewGame();
                break;
            case TITLE.SANDBOX:
                DenySandbox();
                break;
            case TITLE.SETTINGS:
                OpenSettings();
                break;
            case TITLE.QUIT:
                OpenQuit();
                break;
        }
    }

    private void ConfirmDesktop()
    {
        switch (_desktopFocus)
        {
            case DESKTOP.POWER:
                OpenQuit();
                break;
            case DESKTOP.GAME:
                ToggleNewRun();
                break;
            case DESKTOP.STATS:
                OpenStats();
                break;
            case DESKTOP.SETTINGS:
                OpenSettings();
                break;
            case DESKTOP.SHUTDOWN:
                BackToTitle();
                break;
        }
    }

    public void OnCancel()
    {
        // 열린 팝업이 있으면 맨 위부터 닫음
        if (TerminalPopup.TryCloseTop())
            return;

        // 새 침투 패널 먼저 닫음
        if (_newRunPanel.IsOpen)
        {
            SoundPlayer.Play(SoundPlayer.SELECT);
            CloseNewRun();
            return;
        }

        // 데스크톱이면 타이틀로
        if (_isDesktop)
        {
            BackToTitle();
            return;
        }

        if (_isStoryOpen)
        {
            SoundPlayer.Play(SoundPlayer.SELECT);
            CloseStoryMenu();
            return;
        }

        OpenQuit();
    }

    private void BackToTitle()
    {
        if (IsAnyPopupOpen)
            return;

        SoundPlayer.Play(SoundPlayer.SELECT);
        CloseNewRun();
        ShowTitle();
    }

    private void ShowTitle()
    {
        _isDesktop = false;
        _titleRoot.SetActive(true);
        CloseStoryMenu();
        SetTitleFocus(_titleFocus);
    }

    // 세이브 슬롯 1개: 진행이 있으면 이어하기 가능
    private void OpenStoryMenu()
    {
        if (IsAnyPopupOpen)
            return;

        SoundPlayer.Play(SoundPlayer.SELECT);
        SetTitleFocus(TITLE.STORY);

        // 세이브 없으면 이어하기 숨기고 새 게임을 그 자리에
        var hasSave = GameManager.Instance.SaveManager.HasProgress();
        _continueItem.SetInteractable(hasSave);
        _newGameItem.gameObject.SetActive(true);
        _continueItem.gameObject.SetActive(hasSave);

        var newGameRect = (RectTransform)_newGameItem.transform;
        if (!_hasNewGamePosition)
        {
            _newGamePosition = newGameRect.anchoredPosition;
            _hasNewGamePosition = true;
        }
        newGameRect.anchoredPosition = hasSave ? _newGamePosition : ((RectTransform)_continueItem.transform).anchoredPosition;
        _isStoryOpen = true;
        SetStoryFocus(hasSave ? STORY_CONTINUE : STORY_NEW_GAME);
    }

    private void CloseStoryMenu()
    {
        _isStoryOpen = false;
        _newGameItem.gameObject.SetActive(false);
        _continueItem.gameObject.SetActive(false);
        if (!_isDesktop)
            _storyItem.SetFocus(_titleFocus == TITLE.STORY);
    }

    private void SetStoryFocus(int index)
    {
        if (!_isStoryOpen)
            return;

        _storyFocus = index;
        _storyItem.SetFocus(false);
        _continueItem.SetFocus(index == STORY_CONTINUE);
        _newGameItem.SetFocus(index == STORY_NEW_GAME);
    }

    // 진행이 있으면 지울지 묻고 새로 시작
    private void StartNewGame()
    {
        if (IsAnyPopupOpen)
            return;

        if (!GameManager.Instance.SaveManager.HasProgress())
        {
            BeginNewGame();
            return;
        }

        _quitPopup.Open(QUIT_WINDOW_TITLE, NEW_GAME_PROMPT, UIText.Get(_NEW_GAME_CONFIRM), onYes: BeginNewGame);
    }

    private void BeginNewGame()
    {
        GameManager.Instance.SaveManager.DeleteSave();
        ResetBoot();
        CloseStoryMenu();
        EnterDesktop();
    }

    private void ContinueGame()
    {
        if (IsAnyPopupOpen || !_continueItem.IsInteractable)
            return;

        CloseStoryMenu();
        EnterDesktop();
    }

    // 스토리 모드: 데스크톱 띄우고 그 위에서 스토리
    private void EnterDesktop()
    {
        if (IsAnyPopupOpen)
            return;

        SoundPlayer.Play(SoundPlayer.SELECT);
        ShowDesktop();
        PlayEnterStory();
    }

    private void ShowDesktop()
    {
        CloseStoryMenu();
        _isDesktop = true;
        _titleRoot.SetActive(false);
        SetDesktopFocus(DESKTOP.GAME);
    }

    // TODO: 통계 창 (런 기록, 클리어 수 등)
    private void OpenStats()
    {
        if (IsAnyPopupOpen)
            return;

        CloseNewRun();
        SoundPlayer.Play(SoundPlayer.ERROR);
    }

    // 샌드박스는 아직 없음
    private void DenySandbox()
    {
        SoundPlayer.Play(SoundPlayer.ERROR);
    }

    private void SetTitleFocus(TITLE focus)
    {
        if (_isDesktop)
            return;

        // 다른 줄로 가면 스토리 메뉴 닫기
        if (_isStoryOpen && focus != TITLE.STORY)
            CloseStoryMenu();

        _titleFocus = focus;
        _storyItem.SetFocus(focus == TITLE.STORY && !_isStoryOpen);
        _sandboxItem.SetFocus(focus == TITLE.SANDBOX);
        _settingsItem.SetFocus(focus == TITLE.SETTINGS);
        _quitItem.SetFocus(focus == TITLE.QUIT);
    }

    private void SetDesktopFocus(DESKTOP focus)
    {
        // 패널 열려 있으면 제로데이에 고정
        if (!_isDesktop || _newRunPanel.IsOpen)
            return;

        _desktopFocus = focus;
        _topBar.Power.SetSelected(focus == DESKTOP.POWER);
        _gameApp.SetFocus(focus == DESKTOP.GAME);
        _statsApp.SetFocus(focus == DESKTOP.STATS);
        _settingsApp.SetFocus(focus == DESKTOP.SETTINGS);
        _shutdownApp.SetFocus(focus == DESKTOP.SHUTDOWN);
    }

    private void ToggleNewRun()
    {
        if (IsAnyPopupOpen)
            return;

        SoundPlayer.Play(SoundPlayer.SELECT);
        if (_newRunPanel.IsOpen)
        {
            CloseNewRun();
            return;
        }

        var gameManager = GameManager.Instance;
        var maxUnlocked = gameManager.SaveManager.GetMaxUnlockedSecurity();

        SetDesktopFocus(DESKTOP.GAME);
        _newRunPanel.Open(gameManager.SelectedSecurityLevel, maxUnlocked, onStart: StartRun, onBack: null);
    }

    private void CloseNewRun()
    {
        if (_newRunPanel.IsOpen)
            _newRunPanel.Close();
    }

    private void OpenSettings()
    {
        if (IsAnyPopupOpen)
            return;

        SoundPlayer.Play(SoundPlayer.SELECT);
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
