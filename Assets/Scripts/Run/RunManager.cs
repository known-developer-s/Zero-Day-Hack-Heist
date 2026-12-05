using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 런 씬 진행 담당
/// RunFlow 단계에 맞춰 화면 전환, 스토리, 전투 연결
/// </summary>
public class RunManager : MonoBehaviour
{

    // 테스트용 프로그램 (런 씬 바로 실행할 때)
    private const string DEBUG_PROGRAM_ID = "proc_ghost";

    [Header("Views")]
    [SerializeField] private SectorEntryView _sectorEntryView;
    [SerializeField] private RewardView _rewardView;

    [Header("Battle")]
    [SerializeField] private GameObject _battleRoot;
    [SerializeField] private BattleManager _battleManager;
    [SerializeField] private BattleView _battleView;

    private RunFlow _flow;
    private RunState _run;

    private SaveManager _saveManager;
    private StoryDatabase _story;
    private StoryPlayer _storyPlayer;

    // 이번 섹터 방해 설명
    private string _hinderLabel = string.Empty;

    private readonly List<ProgramModel> _playerAgents = new();
    private readonly List<ProgramModel> _enemyAgents = new();

    #region Lifecycle

    private void Start()
    {
        var gameManager = GameManager.Instance;
        _saveManager = gameManager.SaveManager;
        _story = gameManager.Story;
        _storyPlayer = gameManager.StoryPlayer;

        _run = gameManager.CurrentRun ?? CreateDebugRun();

        _battleView.Initialize(_battleManager.RoundController, _battleManager);
        _battleManager.OnBattleVictory += HandleBattleVictory;
        _battleManager.OnBattleDefeat += HandleBattleDefeat;

        _flow = new RunFlow(GameConstants.TotalSectors);
        _flow.OnPhaseChanged += HandlePhaseChanged;
        _flow.Start();
    }

    private void OnDestroy()
    {
        if (_flow != null)
            _flow.OnPhaseChanged -= HandlePhaseChanged;

        if (_battleManager != null)
        {
            _battleManager.OnBattleVictory -= HandleBattleVictory;
            _battleManager.OnBattleDefeat -= HandleBattleDefeat;
        }
    }

    private RunState CreateDebugRun()
    {
        Debug.LogWarning($"[Run] 진행 중인 런이 없어서 테스트 런 생성 ({DEBUG_PROGRAM_ID})");
        var program = DataLoader.GetProgramData(DEBUG_PROGRAM_ID);
        return RunState.Create(program, Array.Empty<CommandData>(), BattleRandom.CreateSeed(), GameConstants.MinSecurityLevel);
    }

    #endregion

    #region Phase

    private void HandlePhaseChanged(RunPhase phase)
    {
        _battleRoot.SetActive(phase == RunPhase.BATTLE);

        switch (phase)
        {
            case RunPhase.SECTOR_ENTRY:
                EnterSector();
                break;

            case RunPhase.BATTLE:
                StartBattle();
                break;

            case RunPhase.REWARD:
                _rewardView.Show(onContinue: _flow.FinishReward);
                break;

            case RunPhase.SECTOR_CLEAR:
                PlayEvent(StoryTrigger.SECTOR_CLEAR, _flow.FinishSectorClear);
                break;

            case RunPhase.RUN_CLEAR:
                FinishRun(isClear: true);
                break;

            case RunPhase.RUN_FAIL:
                FinishRun(isClear: false);
                break;
        }
    }

    private void EnterSector()
    {
        // 두 번째 칸부터는 스토리 없음
        if (!_flow.IsFirstNodeOfSector)
        {
            ShowSectorEntry();
            return;
        }

        // 섹터 첫 진입이면 방해꾼, 조력자 순서로 스토리 재생
        var context = _saveManager.GetStoryContext(_flow.Sector);
        var hinder = _story.Events.Evaluate(StoryTrigger.SECTOR_ENTER, StoryEventSlot.HINDER, context, _story.Random);
        var help = _story.Events.Evaluate(StoryTrigger.SECTOR_ENTER, StoryEventSlot.HELP, context, _story.Random);

        _hinderLabel = string.Empty;

        if (hinder.IsAppear)
        {
            _saveManager.MarkHindererMet();
            // TODO: HinderData에서 방해 뽑아서 효과 적용, _hinderLabel 설정
        }

        if (help.IsAppear)
            _saveManager.MarkHelperMet();

        PlayIfExists(hinder.IsAppear ? hinder.GroupId : null, () =>
            PlayIfExists(help.IsAppear ? help.GroupId : null, ShowSectorEntry));
    }

    private void ShowSectorEntry()
    {
        _sectorEntryView.Show(_flow.Sector, _flow.NodeIndex, _hinderLabel, onEnter: _flow.EnterBattle);
    }

    private void FinishRun(bool isClear)
    {
        // 기록하기 전에 그룹 먼저 골라둠
        var trigger = isClear ? StoryTrigger.RUN_CLEAR : StoryTrigger.RUN_FAIL;

        PlayEvent(trigger, () =>
        {
            if (isClear)
            {
                _saveManager.RecordRunClear();
                _saveManager.RecordSecurityClear(_run.SecurityLevel);
            }
            else
                _saveManager.RecordRunFail();

            GameManager.Instance.EndRun();
            SceneLoader.Load(SceneLoader.BUILD);
        });
    }

    private void PlayEvent(StoryTrigger trigger, Action next)
    {
        var context = _saveManager.GetStoryContext(_flow.Sector);
        var result = _story.Events.Evaluate(trigger, context, _story.Random);
        PlayIfExists(result.IsAppear ? result.GroupId : null, result.View, next);
    }

    // 그룹 없으면 그냥 넘어감
    private void PlayIfExists(string groupId, Action next)
    {
        PlayIfExists(groupId, StoryViewType.DIALOGUE, next);
    }

    private void PlayIfExists(string groupId, StoryViewType view, Action next)
    {
        if (string.IsNullOrEmpty(groupId) || !_story.Dialogues.HasGroup(groupId))
        {
            next?.Invoke();
            return;
        }

        _storyPlayer.Play(groupId, view, next);
    }

    #endregion

    #region Battle

    private void StartBattle()
    {
        var battleData = DataLoader.GetBattleData(GetBattleId(_flow.Sector, _flow.NodeIndex));

        _playerAgents.Clear();
        _enemyAgents.Clear();
        _playerAgents.Add(_run.Player);

        if (battleData != null)
        {
            for (int i = 0, iMax = battleData.enemies.Length; i < iMax; i++)
            {
                var enemyData = DataLoader.GetEnemyData(battleData.enemies[i]);
                if (enemyData == null)
                {
                    Debug.LogError($"[Run] 적 데이터 없음: {battleData.enemies[i]}");
                    continue;
                }

                _enemyAgents.Add(new EnemyProgramModel(enemyData, _flow.Sector));
            }
        }

        // 적이 없으면 일단 승리 처리
        if (_enemyAgents.Count == 0)
        {
            Debug.LogError($"[Run] 섹터 {_flow.Sector} 칸 {_flow.NodeIndex}: 적이 없어 전투를 건너뜀");
            _flow.WinBattle();
            return;
        }

        _battleView.SetupLayerButtons(GameConstants.GetMaxLayerBySector(_flow.Sector));
        _battleManager.StartBattle(_playerAgents, _enemyAgents, _run.NextBattleSeed());
    }

    // TODO: 전투 테이블 만들면 교체 (일반 1, 보스 2)
    private static int GetBattleId(int sector, int nodeIndex)
    {
        return nodeIndex == RunFlow.BOSS_NODE_INDEX ? 2 : 1;
    }

    private void HandleBattleVictory()
    {
        _flow.WinBattle();
    }

    private void HandleBattleDefeat()
    {
        _flow.LoseBattle();
    }

    #endregion

#if UNITY_EDITOR
    // 테스트용 F1 승리, F2 패배
    private void Update()
    {
        if (_flow == null || _flow.Phase != RunPhase.BATTLE || Keyboard.current == null)
            return;

        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            _battleManager.EndBattle();
            _flow.WinBattle();
        }
        else if (Keyboard.current.f2Key.wasPressedThisFrame)
        {
            _battleManager.EndBattle();
            _flow.LoseBattle();
        }
    }
#endif
}
