using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LobbyView : MonoBehaviour
{
    // 모듈 격자 열 수
    private const int MODULE_COLUMNS = 2;

    private enum PANEL_INDEX
    {
        PROGRAM = 0,
        MODULE = 1,
        BUILD = 2,
        COUNT
    }

    private const string BUILD_WINDOW_TITLE = "root@null: ~/zeroday/build";
    private const string QUIT_WINDOW_TITLE = "root@null: ~";
    private const string QUIT_PROMPT = "$ sudo shutdown now";
    private const string STOP_PROMPT = "$ kill -9 build";
    private const string MENU_PROMPT = "$ ps aux | grep build";
    private const string _MENU = "menu";
    private const string _SETTINGS = "settings";
    private const string _BUILD_CANCEL = "build_cancel";
    private const string _CLOSE = "close";
    private const string _SHUTDOWN = "shutdown";
    private const string POWER_PROMPT = "$ systemctl";
    private const string _QUIT_CONFIRM = "quit_confirm";
    private const string _DEPLOY_CONFIRM = "deploy_confirm";
    private const string _BUILD_STOP_CONFIRM = "build_stop_confirm";

    // 콘솔 로그
    private const string _LOG_BUILD_READY = "log_build_ready";
    private const string _LOG_NEED_ATTACK = "log_build_need_attack";
    private const string _LOG_BUILD_START = "log_build_start";
    private const string _LOG_DEPLOY_NO_MODULE = "log_deploy_no_module";
    private const string _LOG_DEPLOY_NO_ATK_MODULE = "log_deploy_no_atk_module";
    private const string _LOG_DEPLOY_NO_PROGRAM = "log_deploy_no_program";
    private const string _LOG_MODULE_LOAD = "log_module_load";
    private const string _LOG_MODULE_UNLOAD = "log_module_unload";
    private const string _LOG_PROGRAM_LOAD = "log_program_load";
    private const string _LOG_PROGRAM_UNLOAD = "log_program_unload";

    [Header("Panels")]
    [SerializeField] ProgramSelectPanel _programPanel;
    [SerializeField] ModuleSelectPanel _modulePanel;
    [SerializeField] BuildCardView _buildCard;
    [SerializeField] BuildLogView _buildLog;

    [Header("System")]
    [SerializeField] TopBarView _topBar;
    [SerializeField] ConfirmPopup _confirmPopup;
    [SerializeField] MenuPopup _menuPopup;
    [SerializeField] SettingsPopup _settingsPopup;
    [SerializeField] BuildTutorial _tutorial;
    [SerializeField] ModuleInfoView _moduleInfo;

    [Header("Data")]
    private SaveManager _saveManager;

    private ProgramData _selectedProgram;
    private List<CommandData> _selectedModules = new ();

    /// <summary>
    /// 장착 가능한 모듈 수
    /// </summary>
    private int _maxModuleCount;
    /// <summary>
    /// 장착한 공격형 모듈 수
    /// </summary>
    private int _equipedAtkModule;

    /// <summary>
    /// 0: 프로그램 1: 모듈 2: 빌드
    /// </summary>
    private PANEL_INDEX _currentPanel = PANEL_INDEX.PROGRAM;

    public void Initialize()
    {
        _saveManager = GameManager.Instance.SaveManager;
        _currentPanel = PANEL_INDEX.PROGRAM;

        // TODO: 해금 데이터에서 추가 슬롯 반영
        _maxModuleCount = GameConstants.DefaultModuleSlotCount;
        _selectedModules.Clear();
        _selectedProgram = null;

        #region Initialize Program Panel

        var unlockedProgramIds = _saveManager.GetUnlockedPrograms();
        var programList = new List<ProgramData>(unlockedProgramIds.Count);

        for (int i=0, iMax = unlockedProgramIds.Count; i<iMax; i++)
        {
            var data = DataLoader.GetProgramData(unlockedProgramIds[i]);
            programList.Add(data);
        }
        _programPanel.Initialize(programList, OnProgramSelected, OnProgramCancled);

        #endregion

        #region Initialize Module Panel

        var unlockedModuleIds = _saveManager.GetUnlockedModules();
        var moduleList = new List<CommandData>(unlockedModuleIds.Count);

        for (int i = 0, iMax = unlockedModuleIds.Count; i < iMax; i++)
        {
            var data = DataLoader.GetCommandData(unlockedModuleIds[i]);
            if (data != null)
                moduleList.Add(data);
        }

        _modulePanel.SetMaxSelection(_maxModuleCount);
        _modulePanel.Initialize(moduleList, OnModuleSelected, OnModuleCancled);

#endregion

        // 마우스 호버 포커스, 클릭 선택
        _programPanel.BindPointer(
            onHover: slot => FocusBySlot(PANEL_INDEX.PROGRAM, slot),
            onClick: slot => ClickBySlot(PANEL_INDEX.PROGRAM, slot));
        _modulePanel.BindPointer(
            onHover: slot => FocusBySlot(PANEL_INDEX.MODULE, slot),
            onClick: slot => ClickBySlot(PANEL_INDEX.MODULE, slot));

        _buildCard.Initialize(TryDeploy, onHover: () => ChangePanel(PANEL_INDEX.BUILD));

        // 상단 바 전원: 설정, 프로그램 종료, 닫기
        _topBar.Power.OnOpen += OpenPowerMenu;
        _topBar.Power.OnHover += () => _topBar.Power.SetSelected(true);
        _topBar.Power.OnExit += () => _topBar.Power.SetSelected(false);

        _modulePanel.FocusChanged -= RefreshModuleInfo;
        _modulePanel.FocusChanged += RefreshModuleInfo;
        _programPanel.FocusChanged -= RefreshModuleInfo;
        _programPanel.FocusChanged += RefreshModuleInfo;
        _moduleInfo.OnBadgeClick -= OnInfoKey;
        _moduleInfo.OnBadgeClick += OnInfoKey;

        _tutorial.OnStepChanged -= OnTutorialStepChanged;
        _tutorial.OnStepChanged += OnTutorialStepChanged;

        _buildLog.Clear();
        _buildLog.AddLine(UIText.Format(_LOG_BUILD_START, _maxModuleCount));
        RefreshBuildCard();
    }

    // 프로그램이나 모듈 선택이 바뀔 때마다 빌드 카드 갱신
    private void RefreshBuildCard()
    {
        _buildCard.Bind(_selectedProgram, _selectedModules, _maxModuleCount, _equipedAtkModule);
        RefreshTutorial();

        // 빌드 패널 [i]는 선택한 프로그램을 따라감
        RefreshModuleInfo();
    }

    /// <summary>
    /// 빌드 씬 진입 스토리 (최초 튜토리얼 등)
    /// </summary>
    public void PlayEnterStory()
    {
        var story = GameManager.Instance.Story;
        var context = _saveManager.GetStoryContext();
        var result = story.Events.Evaluate(StoryTrigger.BUILD_ENTER, context, story.Random);

        if (!result.IsAppear || !story.Dialogues.HasGroup(result.GroupId))
        {
            StartTutorial();
            return;
        }

        GameManager.Instance.StoryPlayer.Play(result.GroupId, result.View, onFinished: StartTutorial);
    }

    /// <summary>
    /// 최초 플레이거나 설정에서 튜토리얼 보기를 켰을 때만
    /// </summary>
    private void StartTutorial()
    {
        var context = _saveManager.GetStoryContext();
        if (!context.IsFirstPlay && !SettingManager.Instance.ShowTutorial)
            return;

        var story = GameManager.Instance.Story;
        var result = story.Events.Evaluate(StoryTrigger.BUILD_TUTORIAL, context, story.Random);

        if (!result.IsAppear || result.View != StoryViewType.HINT)
            return;

        if (!story.Dialogues.TryGetEntry(result.GroupId, out var entry))
            return;

        _tutorial.Begin(entry);
        RefreshTutorial();
    }

    private void RefreshTutorial()
    {
        var needAttack = _selectedModules.Count >= _maxModuleCount && _equipedAtkModule == 0;
        _tutorial.Refresh(_selectedProgram != null, _buildCard.IsDeployable, needAttack, UIText.Get(_LOG_NEED_ATTACK));
    }

    // 단계가 바뀌면 그 단계 패널로 강제 이동
    private void OnTutorialStepChanged(BuildTutorialStep step)
    {
        switch (step)
        {
            case BuildTutorialStep.PROGRAM:
                ChangePanel(PANEL_INDEX.PROGRAM);
                break;
            case BuildTutorialStep.MODULE:
                ChangePanel(PANEL_INDEX.MODULE);
                break;
            case BuildTutorialStep.DEPLOY:
                ChangePanel(PANEL_INDEX.BUILD);
                break;
        }
    }

    // 튜토리얼 중에는 지금 단계 패널만 (배포 단계는 자유)
    private bool IsPanelLocked(PANEL_INDEX panel)
    {
        if (!_tutorial.IsLocked)
            return false;

        // 모듈 단계에서는 프로그램 다시 고르기 가능
        return _tutorial.Step switch
        {
            BuildTutorialStep.PROGRAM => panel != PANEL_INDEX.PROGRAM,
            BuildTutorialStep.MODULE => panel == PANEL_INDEX.BUILD,
            _ => false,
        };
    }

    private void OnDeploy()
    {
        // 튜토리얼 한 번 봤으면 설정도 끔
        if (_tutorial.IsActive)
        {
            _tutorial.Finish();
            SettingManager.Instance.SetShowTutorial(false);
        }

        // 시작 스토리 보고 런 시작
        var gameManager = GameManager.Instance;
        var story = gameManager.Story;
        var context = _saveManager.GetStoryContext();
        var result = story.Events.Evaluate(StoryTrigger.RUN_START, context, story.Random);

        // 첫 배포를 하면 최초 플레이 끝 (최초 스토리, 튜토리얼 다시 안 나옴)
        // 시작 스토리가 없어도 기록해야 함
        var isFirstPlay = context.IsFirstPlay;

        if (!result.IsAppear || !story.Dialogues.HasGroup(result.GroupId))
        {
            if (isFirstPlay)
                _saveManager.MarkFirstOpeningSeen();

            StartRun();
            return;
        }

        gameManager.StoryPlayer.Play(result.GroupId, result.View, onFinished: () =>
        {
            if (isFirstPlay)
                _saveManager.MarkFirstOpeningSeen();

            StartRun();
        });
    }

    private void StartRun()
    {
        GameManager.Instance.BeginRun(_selectedProgram, _selectedModules);
        SceneLoader.Load(SceneLoader.RUN);
    }

    private void OnProgramSelected(ProgramData programData)
    {
        _selectedProgram = programData;
        RefreshBuildCard();

        _buildLog.AddLine(UIText.Format(_LOG_PROGRAM_LOAD, programData.id));
        LogIfReady();
    }

    private void OnProgramCancled(ProgramData programData)
    {
        _selectedProgram = null;
        RefreshBuildCard();

        _buildLog.AddLine(UIText.Format(_LOG_PROGRAM_UNLOAD, programData.id));
    }

    private void OnModuleSelected(CommandData commandData)
    {
        _selectedModules.Add(commandData);
        if (commandData.type == CommandType.Attack)
        {
            _equipedAtkModule++;
        }
        RefreshBuildCard();

        _buildLog.AddLine(UIText.Format(_LOG_MODULE_LOAD, commandData.id, _selectedModules.Count, _maxModuleCount));

        // 슬롯을 다 채웠는데 공격형이 없으면 알려줌 (튜토리얼 중엔 힌트로)
        if (!_tutorial.IsActive && _selectedModules.Count >= _maxModuleCount && _equipedAtkModule == 0)
            _buildLog.AddLine(UIText.Get(_LOG_NEED_ATTACK));

        LogIfReady();
    }

    private void OnModuleCancled(CommandData commandData)
    {
        if (_selectedModules.Contains(commandData))
        {
            _selectedModules.Remove(commandData);
        }

        if (commandData.type == CommandType.Attack)
        {
            _equipedAtkModule--;
        }

        RefreshBuildCard();

        _buildLog.AddLine(UIText.Format(_LOG_MODULE_UNLOAD, commandData.id, _selectedModules.Count, _maxModuleCount));
    }

    private void LogIfReady()
    {
        if (_buildCard.IsDeployable)
            _buildLog.AddLine(UIText.Get(_LOG_BUILD_READY));
    }

    /// <summary>
    /// 배포 키 (어느 패널에서든), 팝업이 열려 있으면 팝업 확인
    /// </summary>
    public void OnDeployKey()
    {
        if (TryConfirmPopup())
            return;

        if (TerminalPopup.IsAnyOpen)
            return;

        TryDeploy();
    }

    private void TryDeploy()
    {
        if (!_buildCard.IsDeployable)
        {
            _buildCard.DenyDeploy();

            var log = _selectedProgram == null
                ? UIText.Get(_LOG_DEPLOY_NO_PROGRAM) : null;
            if(log == null)
            {
                log = _selectedModules.Count < _maxModuleCount ?
                    UIText.Format(_LOG_DEPLOY_NO_MODULE, _selectedModules.Count, _maxModuleCount) :
                    UIText.Format(_LOG_DEPLOY_NO_ATK_MODULE);
            }

            _buildLog.AddLine(log);
            return;
        }

        _confirmPopup.Open(BUILD_WINDOW_TITLE, $"$ ./{_selectedProgram.id} --deploy", UIText.Get(_DEPLOY_CONFIRM), onYes: OnDeploy, defaultYes: true);
    }

    public void OnNavigate(int direction)
    {
        if (_confirmPopup.IsOpen)
        {
            _confirmPopup.OnNavigate(direction);
            return;
        }

        if (_menuPopup.IsOpen)
        {
            _menuPopup.OnNavigate(direction);
            return;
        }

        if (_settingsPopup.IsOpen)
        {
            _settingsPopup.OnNavigate(direction);
            return;
        }

        // 위아래: 프로그램 탭 > 모듈 격자 (한 줄씩)
        switch (_currentPanel)
        {
            case PANEL_INDEX.PROGRAM:
                if (direction > 0)
                    ChangePanel(PANEL_INDEX.MODULE);
                break;
            case PANEL_INDEX.MODULE:
                MoveModuleRow(direction);
                break;
            case PANEL_INDEX.BUILD:
                _buildCard.Scroll(direction);
                break;
        }
    }

    // 격자 한 줄 이동, 맨 윗줄에서 위로 가면 프로그램 탭
    private void MoveModuleRow(int direction)
    {
        var index = _modulePanel.FocusIndex;
        var next = index + direction * MODULE_COLUMNS;

        if (next < 0)
        {
            ChangePanel(PANEL_INDEX.PROGRAM);
            return;
        }

        // 아랫줄이 짧으면 마지막 칸으로
        var lastRow = (_modulePanel.Count - 1) / MODULE_COLUMNS;
        if (next >= _modulePanel.Count && index / MODULE_COLUMNS < lastRow)
            next = _modulePanel.Count - 1;

        if (next < _modulePanel.Count)
            _modulePanel.MoveFocus(next - index);
    }

    public void OnSwitchPanel(int direction)
    {
        if (_confirmPopup.IsOpen)
        {
            _confirmPopup.OnNavigate(direction);
            return;
        }

        if (TerminalPopup.IsAnyOpen)
            return;

        // 좌우: 탭, 격자 칸 이동, 오른쪽 끝에서 빌드 패널
        switch (_currentPanel)
        {
            case PANEL_INDEX.PROGRAM:
            {
                var next = _programPanel.FocusIndex + direction;
                if (next >= 0 && next < _programPanel.Count)
                    _programPanel.MoveFocus(direction);
                else if (direction > 0)
                    ChangePanel(PANEL_INDEX.BUILD);
                break;
            }
            case PANEL_INDEX.MODULE:
            {
                var index = _modulePanel.FocusIndex;
                var column = index % MODULE_COLUMNS;
                var next = index + direction;
                var inRow = column + direction >= 0 && column + direction < MODULE_COLUMNS;

                if (inRow && next < _modulePanel.Count)
                    _modulePanel.MoveFocus(direction);
                else if (direction > 0)
                    ChangePanel(PANEL_INDEX.BUILD);
                break;
            }
            case PANEL_INDEX.BUILD:
                if (direction < 0)
                    ChangePanel(PANEL_INDEX.MODULE);
                break;
        }
    }

    private void FocusBySlot(PANEL_INDEX panel, int slot)
    {
        if (IsPanelLocked(panel))
            return;

        ChangePanel(panel);

        switch (panel)
        {
            case PANEL_INDEX.PROGRAM:
                _programPanel.SetFocusBySlot(slot);
                break;
            case PANEL_INDEX.MODULE:
                _modulePanel.SetFocusBySlot(slot);
                break;
        }
    }

    private void ClickBySlot(PANEL_INDEX panel, int slot)
    {
        FocusBySlot(panel, slot);
        OnConfirm();
    }

    private void ChangePanel(PANEL_INDEX nextPanel)
    {
        if (_currentPanel == nextPanel || IsPanelLocked(nextPanel))
            return;

        switch (_currentPanel)
        {
            case PANEL_INDEX.PROGRAM:
                _programPanel.OnExit();
                break;

            case PANEL_INDEX.MODULE:
                _modulePanel.OnExit();
                break;

            case PANEL_INDEX.BUILD:
                _buildCard.SetState(isFocused: false);
                break;
        }

        _currentPanel = nextPanel;

        switch (_currentPanel)
        {
            case PANEL_INDEX.PROGRAM:
                _programPanel.OnEnter();
                break;

            case PANEL_INDEX.MODULE:
                _modulePanel.OnEnter();
                break;

            case PANEL_INDEX.BUILD:
                _buildCard.SetState(isFocused: true);
                break;
        }

        RefreshModuleInfo();
    }

    public void OnConfirm()
    {
        if (TryConfirmPopup())
            return;

        switch (_currentPanel)
        {
            case PANEL_INDEX.PROGRAM:
                _programPanel.ConfirmSelection();
                break;
            case PANEL_INDEX.MODULE:
                _modulePanel.ConfirmSelection();
                break;
            case PANEL_INDEX.BUILD:
                break;
        }
    }

    public void OnCancel()
    {
        // 열린 팝업이 있으면 맨 위부터 닫고, 없으면 제작 중지 확인
        if (TerminalPopup.TryCloseTop())
            return;

        if (DenyIfTutorialLocked())
            return;

        OpenMenu();
    }

    // 열린 팝업에 확인 키 전달
    private bool TryConfirmPopup()
    {
        if (_confirmPopup.IsOpen)
            _confirmPopup.OnConfirm();
        else if (_menuPopup.IsOpen)
            _menuPopup.OnConfirm();
        else if (_settingsPopup.IsOpen)
            _settingsPopup.OnConfirm();
        else
            return false;

        return true;
    }

    // ESC 메뉴: 설정, 빌드 취소, 닫기 (닫기는 창만 닫음)
    private void OpenMenu()
    {
        var labels = new[] { UIText.Get(_SETTINGS), UIText.Get(_BUILD_CANCEL), UIText.Get(_CLOSE) };
        var actions = new Action[] { OpenSettings, OpenStopBuild, null };

        _menuPopup.Open(BUILD_WINDOW_TITLE, MENU_PROMPT, UIText.Get(_MENU), labels, actions);
    }

    private void OpenSettings()
    {
        // 게임 중에는 사운드 설정만
        _settingsPopup.Open(showGameOptions: false);
    }

    private void OpenStopBuild()
    {
        _confirmPopup.Open(BUILD_WINDOW_TITLE, STOP_PROMPT, UIText.Get(_BUILD_STOP_CONFIRM), onYes: StopBuild);
    }

    private void OpenPowerMenu()
    {
        if (TerminalPopup.IsAnyOpen)
            return;

        if (DenyIfTutorialLocked())
            return;

        var labels = new[] { UIText.Get(_SETTINGS), UIText.Get(_SHUTDOWN), UIText.Get(_CLOSE) };
        var actions = new Action[] { OpenSettings, OpenQuit, null };

        _menuPopup.Open(QUIT_WINDOW_TITLE, POWER_PROMPT, UIText.Get(_MENU), labels, actions);
    }

    private void OpenQuit()
    {
        if (TerminalPopup.IsAnyOpen)
            return;

        _confirmPopup.Open(QUIT_WINDOW_TITLE, QUIT_PROMPT, UIText.Get(_QUIT_CONFIRM), onYes: Quit);
    }

    /// <summary>
    /// [i] 포커스된 카드 설명 열기/닫기
    /// 프로그램 패널: 포커스 프로그램, 모듈 패널: 포커스 모듈, 빌드 패널: 선택한 프로그램
    /// </summary>
    public void OnInfoKey()
    {
        if (TerminalPopup.IsAnyOpen)
            return;

        if (_moduleInfo.IsOpen)
        {
            _moduleInfo.Close();
            RefreshModuleInfo();
            return;
        }

        if (!TryUpdateInfo(open: true))
            SoundPlayer.Play(SoundPlayer.ERROR);
    }

    // 포커스가 바뀌면 창이 열려 있으면 내용을, 닫혀 있으면 [i] 배지 위치를 바꿈
    private void RefreshModuleInfo()
    {
        if (!TryUpdateInfo(_moduleInfo.IsOpen))
            _moduleInfo.Clear();
    }

    /// <param name="open">창을 열지, false면 배지만</param>
    private bool TryUpdateInfo(bool open)
    {
        switch (_currentPanel)
        {
            case PANEL_INDEX.PROGRAM:
                if (!_programPanel.TryGetFocused(out var program, out var programCard))
                    return false;

                if (open)
                    _moduleInfo.ShowProgram(program, programCard);
                else
                    _moduleInfo.ShowBadge(programCard);
                return true;

            case PANEL_INDEX.MODULE:
                if (!_modulePanel.TryGetFocused(out var module, out var moduleCard))
                    return false;

                if (open)
                    _moduleInfo.Show(module, null, moduleCard);
                else
                    _moduleInfo.ShowBadge(moduleCard);
                return true;

            case PANEL_INDEX.BUILD:
                if (_selectedProgram == null)
                    return false;

                var buildCard = (RectTransform)_buildCard.transform;
                if (open)
                    _moduleInfo.ShowProgram(_selectedProgram, buildCard);
                else
                    _moduleInfo.ShowBadge(buildCard);
                return true;
        }

        return false;
    }

    // 배포 가능해질 때까지 종료, 중지 막음
    private bool DenyIfTutorialLocked()
    {
        if (!_tutorial.IsLocked)
            return false;

        SoundPlayer.Play(SoundPlayer.ERROR);
        return true;
    }

    // 제작 중지는 데스크톱으로
    private void StopBuild()
    {
        SoundPlayer.Play(SoundPlayer.CANCEL);
        MainMenuView.OpenDesktopOnLoad();
        SceneLoader.Load(SceneLoader.MAIN_MENU);
    }

    private void Quit()
    {
        SoundPlayer.Play(SoundPlayer.SHUTDOWN);
        SceneLoader.Load(SceneLoader.MAIN_MENU);
    }
}
