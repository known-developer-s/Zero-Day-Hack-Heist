using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LobbyView : MonoBehaviour
{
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
    private const string _QUIT_CONFIRM = "quit_confirm";
    private const string _DEPLOY_CONFIRM = "deploy_confirm";
    private const string _BUILD_STOP_CONFIRM = "build_stop_confirm";

    [Header("Panels")]
    [SerializeField] ProgramSelectPanel _programPanel;
    [SerializeField] ModuleSelectPanel _modulePanel;
    [SerializeField] BuildCardView _buildCard;
    [SerializeField] BuildLogView _buildLog;

    [Header("System")]
    [SerializeField] TopBarView _topBar;
    [SerializeField] ConfirmPopup _confirmPopup;

    [Header("Data")]
    private SaveManager _saveManager;

    private ProgramData _selectedProgram;
    private List<CommandData> _selectedModules = new ();

    /// <summary>
    /// 장착 가능한 모듈 수
    /// </summary>
    private int _maxModuleCount;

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

        // 상단 바 전원: 종료 확인
        _topBar.Power.OnOpen += OpenQuit;

        _buildLog.Clear();
        _buildLog.AddLine($"$ ./build --slots {_maxModuleCount}");
        RefreshBuildCard();
    }

    // 프로그램이나 모듈 선택이 바뀔 때마다 빌드 카드 갱신
    private void RefreshBuildCard()
    {
        _buildCard.Bind(_selectedProgram, _selectedModules, _maxModuleCount);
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
            return;

        GameManager.Instance.StoryPlayer.Play(result.GroupId, result.View, onFinished: null);
    }

    private void OnDeploy()
    {
        // 시작 스토리 보고 런 시작
        var gameManager = GameManager.Instance;
        var story = gameManager.Story;
        var context = _saveManager.GetStoryContext();
        var result = story.Events.Evaluate(StoryTrigger.RUN_START, context, story.Random);

        if (!result.IsAppear || !story.Dialogues.HasGroup(result.GroupId))
        {
            StartRun();
            return;
        }

        var isFirstPlay = context.IsFirstPlay;
        gameManager.StoryPlayer.Play(result.GroupId, result.View, onFinished: () =>
        {
            // 다 봤을 때만 기록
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

        _buildLog.AddLine($"$ chmod +x ./{programData.id} ... <color=#4DFF73>OK</color>");
        LogIfReady();
    }

    private void OnProgramCancled(ProgramData programData)
    {
        _selectedProgram = null;
        RefreshBuildCard();

        _buildLog.AddLine($"$ rm ./{programData.id}");
    }

    private void OnModuleSelected(CommandData commandData)
    {
        _selectedModules.Add(commandData);
        RefreshBuildCard();

        _buildLog.AddLine($"$ load {commandData.id}.so [{_selectedModules.Count}/{_maxModuleCount}]");
        LogIfReady();
    }

    private void OnModuleCancled(CommandData commandData)
    {
        if (_selectedModules.Contains(commandData))
        {
            _selectedModules.Remove(commandData);
        }

        RefreshBuildCard();

        _buildLog.AddLine($"$ unload {commandData.id}.so [{_selectedModules.Count}/{_maxModuleCount}]");
    }

    private void LogIfReady()
    {
        if (_buildCard.IsDeployable)
            _buildLog.AddLine("> build ready. press <color=#4DFF73>[Enter]</color>");
    }

    /// <summary>
    /// 배포 키 (어느 패널에서든), 팝업이 열려 있으면 팝업 확인
    /// </summary>
    public void OnDeployKey()
    {
        if (_confirmPopup.IsOpen)
        {
            _confirmPopup.OnConfirm();
            return;
        }

        if (TerminalPopup.IsAnyOpen)
            return;

        TryDeploy();
    }

    private void TryDeploy()
    {
        if (!_buildCard.IsDeployable)
        {
            _buildCard.DenyDeploy();

            var reason = _selectedProgram == null
                ? "no program loaded"
                : $"modules {_selectedModules.Count}/{_maxModuleCount}";

            _buildLog.AddLine($"<color=#FF5A5A>! deploy failed: {reason}</color>");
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

        switch (_currentPanel)
        {
            case PANEL_INDEX.PROGRAM:
                _programPanel.MoveFocus(direction);
                break;
            case PANEL_INDEX.MODULE:
                _modulePanel.MoveFocus(direction);
                break;
            case PANEL_INDEX.BUILD:
                _buildCard.Scroll(direction);
                break;
        }
    }

    public void OnSwitchPanel(int direction)
    {
        if (_confirmPopup.IsOpen)
        {
            _confirmPopup.OnNavigate(direction);
            return;
        }

        var index = (int)_currentPanel + direction;
        if (index < 0)
        {
            ChangePanel(PANEL_INDEX.BUILD);
        }
        else if (index >= (int)PANEL_INDEX.COUNT)
        {
            ChangePanel(PANEL_INDEX.PROGRAM);
        }
        else
        {
            ChangePanel((PANEL_INDEX)index);
        }
    }

    private void FocusBySlot(PANEL_INDEX panel, int slot)
    {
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
        if (_currentPanel == nextPanel)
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
    }

    public void OnConfirm()
    {
        if (_confirmPopup.IsOpen)
        {
            _confirmPopup.OnConfirm();
            return;
        }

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

        _confirmPopup.Open(BUILD_WINDOW_TITLE, STOP_PROMPT, UIText.Get(_BUILD_STOP_CONFIRM), onYes: StopBuild);
    }

    private void OpenQuit()
    {
        if (TerminalPopup.IsAnyOpen)
            return;

        _confirmPopup.Open(QUIT_WINDOW_TITLE, QUIT_PROMPT, UIText.Get(_QUIT_CONFIRM), onYes: Quit);
    }

    private void StopBuild()
    {
        SceneLoader.Load(SceneLoader.MAIN_MENU);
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
