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

    [Header("Panels")]
    [SerializeField] ProgramSelectPanel _programPanel;
    [SerializeField] ModuleSelectPanel _modulePanel;
    [SerializeField] BuildCardView _buildCard;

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

        // TODO
        var unlockedModuleIds = DataLoader.CommandDatas; //_saveManager.GetUnlockedModules();
        var randomModules = unlockedModuleIds.GetRandomElements(_modulePanel.Count);
        var moduleList = new List<CommandData>(randomModules.Count);

        for (int i = 0, iMax = randomModules.Count; i < iMax; i++)
        {
            var data = randomModules[i];
            //var data = DataLoader.GetCommandData(randomModules[i]);
            moduleList.Add(data);
        }
        _modulePanel.SetMaxSelection(_maxModuleCount);
#if UNITY_EDITOR
        _modulePanel.Initialize(moduleList, OnModuleSelected, OnModuleCancled);
#else
        _modulePanel.Initialize(moduleList, OnModuleSelected, OnModuleCancled);
#endif

#endregion

        // 마우스 호버 포커스, 클릭 선택
        _programPanel.BindPointer(
            onHover: slot => FocusBySlot(PANEL_INDEX.PROGRAM, slot),
            onClick: slot => ClickBySlot(PANEL_INDEX.PROGRAM, slot));
        _modulePanel.BindPointer(
            onHover: slot => FocusBySlot(PANEL_INDEX.MODULE, slot),
            onClick: slot => ClickBySlot(PANEL_INDEX.MODULE, slot));

        _buildCard.Initialize(OnDeploy, onHover: () => ChangePanel(PANEL_INDEX.BUILD));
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
    }

    private void OnProgramCancled(ProgramData programData)
    {
        _selectedProgram = null;
        RefreshBuildCard();
    }

    private void OnModuleSelected(CommandData commandData)
    {
        _selectedModules.Add(commandData);
        RefreshBuildCard();
    }

    private void OnModuleCancled(CommandData commandData)
    {
        if (_selectedModules.Contains(commandData))
        {
            _selectedModules.Remove(commandData);
        }

        RefreshBuildCard();
    }

    public void OnNavigate(int direction)
    {
        switch (_currentPanel)
        {
            case PANEL_INDEX.PROGRAM:
                _programPanel.MoveFocus(direction);
                break;
            case PANEL_INDEX.MODULE:
                _modulePanel.MoveFocus(direction);
                break;
            case PANEL_INDEX.BUILD:
                // 아래: 배포 버튼 포커스, 위: 해제
                _buildCard.SetDeployFocus(direction > 0);
                break;
        }
    }

    public void OnSwitchPanel(int direction)
    {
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
        switch (_currentPanel)
        {
            case PANEL_INDEX.PROGRAM:
                _programPanel.ConfirmSelection();
                break;
            case PANEL_INDEX.MODULE:
                _modulePanel.ConfirmSelection();
                break;
            case PANEL_INDEX.BUILD:
                // 키보드 확인 키도 배포 버튼과 같은 조건으로 동작
                if (_buildCard.IsDeployable)
                    OnDeploy();
                break;
        }
    }

    public void OnCancel()
    {
        // TODO
    }
}
