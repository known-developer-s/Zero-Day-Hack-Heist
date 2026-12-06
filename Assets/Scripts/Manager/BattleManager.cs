using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투 전체를 관리하는 매니저
/// 레이어 선택 → 높은 레이어부터 턴 (내 타이밍에 모듈 고르고 실행)
/// </summary>
public class BattleManager : MonoBehaviour
{
    private const float TURN_GAP = 0.35f;

    private RoundController _roundController;
    private List<ProgramModel> _allAgents = new();
    private bool _isBattleRunning;

    // 서포트별 다시 쓸 수 있는 라운드
    private readonly Dictionary<CommandModel, int> _readyRound = new();

    public RoundController RoundController => _roundController;
    public bool IsBattleRunning => _isBattleRunning;
    public IReadOnlyList<ProgramModel> Agents => _allAgents;

    /// <summary>
    /// 이번 라운드 레이어를 랜덤으로 골랐는지
    /// </summary>
    public bool IsRandomLayer => _isRandomLayer;
    private bool _isRandomLayer;

    /// <summary>
    /// 연출 중이면 true (뷰가 넣어줌, 끝날 때까지 다음 행동 대기)
    /// </summary>
    public Func<bool> IsPresenting;

    // 전투 결과 이벤트
    public event Action OnBattleVictory;
    public event Action OnBattleDefeat;

    // 연출, 로그용
    public event Action<AttackReport> OnAttackResolved;
    public event Action<SupportReport> OnSupportResolved;
    public event Action<ProgramModel> OnFumbled;

    /// <summary>
    /// 펌블로 이번 라운드 행동 불가라 턴을 넘김
    /// </summary>
    public event Action<ProgramModel> OnTurnSkipped;

    /// <summary>
    /// 적이 클럭, 사거리 때문에 쓸 모듈이 없어서 대기
    /// </summary>
    public event Action<ProgramModel> OnEnemyWait;
    public event Action<ProgramModel, CommandModel> OnOutOfRange;

    /// <summary>
    /// 적이 모듈을 쓰기 직전 (뷰가 오른쪽 패널로 보여주고 확인 받음)
    /// </summary>
    public event Action<ProgramModel, CommandModel, IReadOnlyList<ProgramModel>> OnActionAnnounced;

    #region Initialization

    private void Awake()
    {
        _roundController = new RoundController();
    }

    /// <param name="maxLayer">섹터별 최대 레이어</param>
    /// <param name="seed">전투 시드 (null이면 현재 시간)</param>
    public void StartBattle(List<ProgramModel> playerAgents, List<ProgramModel> enemyAgents, int maxLayer, ulong? seed = null)
    {
        _allAgents.Clear();
        _allAgents.AddRange(playerAgents);
        _allAgents.AddRange(enemyAgents);

        _isBattleRunning = true;
        _readyRound.Clear();

        _roundController.OnPhaseChanged += HandlePhaseChanged;

        // 재현용 시드 로그
        var battleSeed = seed ?? BattleRandom.CreateSeed();
        Debug.Log($"[Battle] Seed: {battleSeed}");

        _roundController.StartBattle(_allAgents, battleSeed, maxLayer);
    }

    public void EndBattle()
    {
        if (!_isBattleRunning)
            return;

        _isBattleRunning = false;
        StopAllCoroutines();

        _roundController.OnPhaseChanged -= HandlePhaseChanged;
        if (_roundController.Combat != null)
            _roundController.Combat.OnAttackResolved -= HandleAttackResolved;

        _roundController.EndBattle();
        _allAgents.Clear();
    }

    #endregion

    #region Player Input

    /// <param name="isRandom">랜덤 버튼으로 골랐으면 true</param>
    public void SelectLayer(int layer, bool isRandom = false)
    {
        if (_roundController.Phase != RoundPhase.LAYER_SELECT)
            return;

        // TODO: 랜덤으로 고르면 추가 효과, 방해꾼이 랜덤 강제
        _isRandomLayer = isRandom;
        _roundController.OnPlayerSelectLayer(layer);
    }

    /// <summary>
    /// 내 타이밍에 고른 모듈 실행 (공격 1개, 서포트는 종류별 1번)
    /// 클럭이 넘거나 쿨타임, 대상이 없으면 false
    /// </summary>
    public bool ConfirmModules(IReadOnlyList<ModulePick> picks)
    {
        if (_roundController.Phase != RoundPhase.TURN_ACTION)
            return false;

        var player = _roundController.CurrentActor;
        if (player == null || GetPlanCost(player, picks) > player.Combat.RemainingClock)
            return false;

        var attacks = 0;
        for (int i = 0, iMax = picks.Count; i < iMax; i++)
        {
            var pick = picks[i];
            if (pick.targets.Count == 0)
                return false;

            if (pick.command.Data.type == CommandType.Attack)
                attacks++;
            else if (GetCooldownLeft(pick.command) > 0)
                return false;
        }

        if (attacks > GameConstants.AttackPerRound)
            return false;

        StartCoroutine(PlayPlayerTurn(player, new List<ModulePick>(picks)));
        return true;
    }

    public static int GetPlanCost(ProgramModel actor, IReadOnlyList<ModulePick> picks)
    {
        var adder = actor.GetClockCostAdder();
        var cost = 0;
        for (int i = 0, iMax = picks.Count; i < iMax; i++)
        {
            cost += picks[i].command.GetClockCost(adder);
        }
        return cost;
    }

    /// <summary>
    /// 남은 쿨타임 라운드 (0이면 사용 가능)
    /// </summary>
    public int GetCooldownLeft(CommandModel command)
    {
        if (!_readyRound.TryGetValue(command, out var ready))
            return 0;

        return Mathf.Max(0, ready - _roundController.CurrentRound);
    }

    /// <summary>
    /// 대상 타입에 맞는 살아있는 대상
    /// </summary>
    public List<ProgramModel> GetValidTargets(ProgramModel actor, TargetType type)
    {
        var result = new List<ProgramModel>();
        for (int i = 0, iMax = _allAgents.Count; i < iMax; i++)
        {
            var agent = _allAgents[i];
            if (agent.CurrentIntegrity <= 0)
                continue;

            var isAlly = agent.Team == actor.Team;
            var isValid = type switch
            {
                TargetType.ENEMY => !isAlly,
                TargetType.ALLIES => isAlly,
                TargetType.ONLY_ALLIES => isAlly && agent != actor,
                _ => false
            };

            if (isValid)
                result.Add(agent);
        }
        return result;
    }

    #endregion

    #region Event Handlers

    private void HandlePhaseChanged(RoundPhase phase)
    {
        Debug.Log($"[Battle] Phase: {phase}");

        // 전투 시작 때 컨트롤러가 새로 생겨서 여기서 구독
        if (phase == RoundPhase.PROCESSING && _roundController.Combat != null)
        {
            _roundController.Combat.OnAttackResolved -= HandleAttackResolved;
            _roundController.Combat.OnAttackResolved += HandleAttackResolved;
            _roundController.Combat.OnSupportResolved -= HandleSupportResolved;
            _roundController.Combat.OnSupportResolved += HandleSupportResolved;
            _roundController.Combat.OnFumbled -= HandleFumbled;
            _roundController.Combat.OnFumbled += HandleFumbled;
        }

        if (CheckBattleEnd())
            return;

        // 펌블이면 턴 넘김
        if ((phase == RoundPhase.TURN_ACTION || phase == RoundPhase.ENEMY_TURN) && IsFumbled(_roundController.CurrentActor))
        {
            StartCoroutine(SkipTurn(_roundController.CurrentActor));
            return;
        }

        // 내 턴은 뷰에서 모듈 고르기를 기다림
        if (phase == RoundPhase.ENEMY_TURN)
            StartCoroutine(PlayEnemyTurn());
    }

    private void HandleAttackResolved(AttackReport report)
    {
        OnAttackResolved?.Invoke(report);
    }

    private void HandleSupportResolved(SupportReport report)
    {
        OnSupportResolved?.Invoke(report);
    }

    private void HandleFumbled(ProgramModel program)
    {
        OnFumbled?.Invoke(program);
    }

    public static bool IsFumbled(ProgramModel program)
    {
        return program != null && program.Combat.IsFumbled;
    }

    #endregion

    #region Turn

    private IEnumerator PlayPlayerTurn(ProgramModel actor, List<ModulePick> picks)
    {
        // 서포트 먼저, 펌블 뜨면 나머지 취소
        for (int i = 0, iMax = picks.Count; i < iMax; i++)
        {
            var pick = picks[i];
            if (pick.command.Data.type == CommandType.Attack)
                continue;

            if (IsFumbled(actor))
                break;

            if (_roundController.Combat.TryExecuteSupport(actor, pick.targets, pick.command))
                _readyRound[pick.command] = _roundController.CurrentRound + pick.command.Data.GetCooldown();
            yield return WaitPresentation();
        }

        for (int i = 0, iMax = picks.Count; i < iMax; i++)
        {
            var pick = picks[i];
            if (IsFumbled(actor))
                break;

            if (pick.command.Data.type == CommandType.Attack)
                yield return PlayAttack(actor, pick.targets, pick.command);
        }

        yield return EndTurn();
    }

    private IEnumerator PlayEnemyTurn()
    {
        // 같은 레이어 순서 주사위 연출 끝날 때까지
        yield return WaitPresentation();

        // TODO: 적 서포트 사용, 큰 공격 충전 예고
        if (_roundController.CurrentActor is EnemyProgramModel enemy)
        {
            // 남은 클럭, 사거리 안에 대상 있는 것만
            var command = enemy.PickAttack(c => enemy.IsSufficient(c) && PickEnemyTargets(enemy, c).Count > 0);
            if (command != null)
            {
                var targets = PickEnemyTargets(enemy, command);
                OnActionAnnounced?.Invoke(enemy, command, targets);
                yield return WaitPresentation();
                yield return PlayAttack(enemy, targets, command);
            }
            else
            {
                OnEnemyWait?.Invoke(enemy);
                yield return WaitPresentation();
            }
        }

        yield return EndTurn();
    }

    /// <summary>
    /// TODO: 적 타겟 AI (지금은 앞에서부터)
    /// </summary>
    private List<ProgramModel> PickEnemyTargets(ProgramModel enemy, CommandModel command)
    {
        var targets = GetValidTargets(enemy, command.Data.targetType);
        if (command.Data.type == CommandType.Attack)
            targets.RemoveAll(t => !command.IsInRange(CombatStatus.GetDistance(enemy, t)));

        var count = command.Data.GetTargetCount();
        if (targets.Count > count)
            targets.RemoveRange(count, targets.Count - count);
        return targets;
    }

    // 클럭은 한 번, 대상마다 판정
    private IEnumerator PlayAttack(ProgramModel actor, IReadOnlyList<ProgramModel> targets, CommandModel command)
    {
        if (!_roundController.Combat.UseClock(actor, command))
            yield break;

        for (int i = 0, iMax = targets.Count; i < iMax; i++)
        {
            var target = targets[i];
            if (target.CurrentIntegrity <= 0)
                continue;

            // 펌블 뜨면 남은 대상도 취소
            if (IsFumbled(actor))
                break;

            if (!_roundController.Combat.IsInRange(actor, target, command))
            {
                OnOutOfRange?.Invoke(actor, command);
                yield return WaitPresentation();
                continue;
            }

            _roundController.Combat.ExecuteAttack(actor, target, command);
            yield return WaitPresentation();
        }
    }

    private IEnumerator SkipTurn(ProgramModel actor)
    {
        yield return WaitPresentation();
        OnTurnSkipped?.Invoke(actor);
        yield return WaitPresentation();
        yield return EndTurn();
    }

    private IEnumerator EndTurn()
    {
        if (CheckBattleEnd())
            yield break;

        yield return new WaitForSeconds(TURN_GAP);
        _roundController.NextTurn();
    }

    private IEnumerator WaitPresentation()
    {
        // 이벤트 받고 연출 시작할 틈
        yield return null;

        while (IsPresenting != null && IsPresenting())
            yield return null;
    }

    #endregion

    #region Battle Logic

    /// <summary>
    /// 승패가 났으면 전투를 끝내고 true 리턴
    /// </summary>
    private bool CheckBattleEnd()
    {
        if (!_isBattleRunning)
            return true;

        bool hasPlayer = false;
        bool hasEnemy = false;

        for (int i = 0, iMax = _allAgents.Count; i < iMax; i++)
        {
            if (_allAgents[i].CurrentIntegrity <= 0)
                continue;

            if (_allAgents[i].Team == Team.PLAYER)
                hasPlayer = true;
            else
                hasEnemy = true;
        }

        // 동시 전멸이면 플레이어 승리
        if (!hasEnemy)
        {
            EndBattle();
            OnBattleVictory?.Invoke();
            return true;
        }

        if (!hasPlayer)
        {
            EndBattle();
            OnBattleDefeat?.Invoke();
            return true;
        }

        return false;
    }

    public ProgramModel GetPlayer()
    {
        for (int i = 0, iMax = _allAgents.Count; i < iMax; i++)
        {
            if (_allAgents[i].Team == Team.PLAYER)
                return _allAgents[i];
        }
        return null;
    }

    public List<ProgramModel> GetEnemies()
    {
        var result = new List<ProgramModel>();
        for (int i = 0, iMax = _allAgents.Count; i < iMax; i++)
        {
            if (_allAgents[i].Team == Team.ENEMY)
                result.Add(_allAgents[i]);
        }
        return result;
    }

    #endregion
}

/// <summary>
/// 고른 모듈과 대상
/// </summary>
public class ModulePick
{
    public CommandModel command;
    public List<ProgramModel> targets = new();

    public ModulePick(CommandModel command)
    {
        this.command = command;
    }
}
