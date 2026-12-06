using System;
using System.Collections.Generic;

public class RoundController
{
    private CombatController _combat;
    private BattleRandom _random;

    private List<ProgramModel> _participants = new();
    private List<ProgramModel> _currentLayerAgents = new();
    private int _currentRound;
    private int _currentLayer;
    private int _currentTurnIndex;
    private int _maxLayer = GameConstants.MaxLayer;
    private RoundPhase _phase = RoundPhase.IDLE;

    public CombatController Combat => _combat;
    public BattleRandom BattleRandom => _random;
    public int CurrentRound => _currentRound;
    public int CurrentLayer => _currentLayer;
    public int MaxLayer => _maxLayer;
    public IReadOnlyList<ProgramModel> Participants => _participants;
    public RoundPhase Phase => _phase;
    public ProgramModel CurrentActor => _currentLayerAgents.Count > 0 ? _currentLayerAgents[_currentTurnIndex] : null;

    // 이벤트
    public event Action<RoundPhase> OnPhaseChanged;

    /// <summary>
    /// 같은 레이어 순서 주사위 (낮은 순, 각자 굴린 값, 동점 재굴림인지)
    /// </summary>
    public event Action<IReadOnlyList<ProgramModel>, IReadOnlyList<int>, IReadOnlyList<int>, bool> OnInitiativeRolled;
    public event Action<ProgramModel> OnTurnStarted;

    /// <summary>
    /// 유닛이 있는 레이어 차례가 왔을 때 (빈 레이어는 안 부름)
    /// </summary>
    public event Action<int> OnLayerStarted;

    /// <summary>
    /// 라운드 끝났을 때 (다음 라운드 시작 전)
    /// </summary>
    public event Action<int> OnRoundEnded;

    /// <summary>
    /// 페이즈 변경 이벤트 안에서 전투가 끝났으면 false 리턴
    /// </summary>
    private bool SetPhase(RoundPhase phase)
    {
        _phase = phase;
        OnPhaseChanged?.Invoke(_phase);

        return _phase != RoundPhase.IDLE;
    }

    #region Battle Flow

    /// <param name="maxLayer">섹터별 최대 레이어</param>
    public void StartBattle(List<ProgramModel> participants, ulong seed, int maxLayer)
    {
        _maxLayer = maxLayer;
        _random = new BattleRandom(seed);
        _combat = new CombatController(_random.HitCheck);

        _participants = participants;
        _currentRound = 0;

        StartRound();
    }

    public void StartRound()
    {
        if (!SetPhase(RoundPhase.PROCESSING))
            return;

        // 1. 전원 BeforeRoundStart
        for (int i = 0, iMax = _participants.Count; i < iMax; i++)
        {
            _participants[i].BeforeRoundStart();
        }

        // 2. 라운드 증가
        _currentRound++;

        // 3. 적 레이어 결정 및 준비
        for (int i = 0, iMax = _participants.Count; i < iMax; i++)
        {
            if (_participants[i] is not EnemyProgramModel enemy)
                continue;

            enemy.DecideEnemyLayer(_maxLayer, _random.AI);
            enemy.DecideIntent(_currentRound);
        }

        // 4. 플레이어 입력 대기
        SetPhase(RoundPhase.LAYER_SELECT);
    }

    public void OnPlayerSelectLayer(int layer)
    {
        if (_phase != RoundPhase.LAYER_SELECT)
            return;

        // 5. 플레이어 라운드 준비 (공개 연출 전에 레이어 먼저 바꿈)
        for (int i = 0, iMax = _participants.Count; i < iMax; i++)
        {
            if (_participants[i].Team is not Team.PLAYER)
                continue;

            _participants[i].PrepareRound(layer);
        }

        // 6. 전원 OnRoundStart
        for (int i = 0, iMax = _participants.Count; i < iMax; i++)
        {
            _participants[i].OnRoundStart();
        }

        if (!SetPhase(RoundPhase.PROCESSING))
            return;

        // 7. 높은 레이어부터 턴 처리 (내 타이밍에 모듈 고르기)
        _currentLayer = GameConstants.MaxLayer + 1;
        ProcessNextLayer();
    }

    private void ProcessNextLayer()
    {
        _currentLayer--;
        _currentTurnIndex = 0;
        _currentLayerAgents.Clear();

        if (_currentLayer < GameConstants.MinLayer)
        {
            EndRound();
            return;
        }

        // 현재 레이어에 있는 유닛 수집
        for (int i = 0, iMax = _participants.Count; i < iMax; i++)
        {
            // 죽은 유닛은 제외
            if (_participants[i].CurrentIntegrity <= 0)
                continue;

            if (_participants[i].Combat.Layer == _currentLayer)
                _currentLayerAgents.Add(_participants[i]);
        }

        // 이 레이어에 유닛이 없으면 다음 레이어로
        if (_currentLayerAgents.Count == 0)
        {
            ProcessNextLayer();
            return;
        }

        OnLayerStarted?.Invoke(_currentLayer);

        // 같은 레이어 안에서 정렬
        SortCurrentLayerAgents();

        // 이 레이어의 첫 턴 시작
        StartCurrentTurn();
    }

    private void StartCurrentTurn()
    {
        var actor = CurrentActor;
        OnTurnStarted?.Invoke(actor);

        if (actor.Team == Team.PLAYER)
        {
            SetPhase(RoundPhase.TURN_ACTION);
        }
        else
        {
            SetPhase(RoundPhase.ENEMY_TURN);
        }
    }

    private void SortCurrentLayerAgents()
    {
        if (_currentLayerAgents.Count <= 1)
            return;

        // 굴린 합을 순서대로 쌓아둠 (동점이면 다시 굴려서 뒤에 붙임)
        var history = new Dictionary<ProgramModel, List<int>>();
        for (int i = 0, iMax = _currentLayerAgents.Count; i < iMax; i++)
        {
            history[_currentLayerAgents[i]] = new List<int>();
        }

        var rolling = new List<ProgramModel>(_currentLayerAgents);
        var attempt = 0;
        while (rolling.Count > 1)
        {
            RollInitiative(rolling, history, attempt);
            attempt++;

            // 지금까지 합이 완전히 같은 쪽만 다시
            var next = new List<ProgramModel>();
            for (int i = 0, iMax = rolling.Count; i < iMax; i++)
            {
                for (int k = 0; k < iMax; k++)
                {
                    if (i != k && IsSameHistory(history[rolling[i]], history[rolling[k]]))
                    {
                        next.Add(rolling[i]);
                        break;
                    }
                }
            }
            rolling = next;
        }

        _currentLayerAgents.Sort((a, b) =>
        {
            // 1. 우선권 먼저
            bool aPriority = a.HasPriority();
            bool bPriority = b.HasPriority();
            if (aPriority != bPriority)
                return bPriority.CompareTo(aPriority);

            // 2. 주사위가 낮은 쪽이 먼저 (동점이면 다시 굴린 값)
            return CompareHistory(history[a], history[b]);
        });
    }

    // 한 번 굴리고 연출용으로 낮은 순 정렬해서 알림
    private void RollInitiative(List<ProgramModel> rolling, Dictionary<ProgramModel, List<int>> history, int attempt)
    {
        var rolls = new List<(ProgramModel agent, int a, int b)>(rolling.Count);
        for (int i = 0, iMax = rolling.Count; i < iMax; i++)
        {
            DamageCalculator.RollDicePair(_random.TurnOrder, out var a, out var b);
            history[rolling[i]].Add(a + b);
            rolls.Add((rolling[i], a, b));
        }
        rolls.Sort((x, y) => (x.a + x.b).CompareTo(y.a + y.b));

        var order = new List<ProgramModel>(rolls.Count);
        var dieA = new List<int>(rolls.Count);
        var dieB = new List<int>(rolls.Count);
        for (int i = 0, iMax = rolls.Count; i < iMax; i++)
        {
            order.Add(rolls[i].agent);
            dieA.Add(rolls[i].a);
            dieB.Add(rolls[i].b);
        }
        OnInitiativeRolled?.Invoke(order, dieA, dieB, attempt > 0);
    }

    private static bool IsSameHistory(List<int> a, List<int> b)
    {
        return CompareHistory(a, b) == 0;
    }

    private static int CompareHistory(List<int> a, List<int> b)
    {
        for (int i = 0, iMax = Math.Min(a.Count, b.Count); i < iMax; i++)
        {
            if (a[i] != b[i])
                return a[i].CompareTo(b[i]);
        }
        return 0;
    }

    public void EndRound()
    {
        // 라운드 종료 트리거
        for (int i = 0, iMax = _participants.Count; i < iMax; i++)
        {
            _participants[i].OnRoundEnd();
        }

        OnRoundEnded?.Invoke(_currentRound);
        StartRound();
    }

    public void EndBattle()
    {
        _participants.Clear();
        _currentRound = 0;
        _currentTurnIndex = 0;
        SetPhase(RoundPhase.IDLE);
    }

    #endregion

    #region Turn Flow

    public void NextTurn()
    {
        // 전투가 이미 끝났으면 무시
        if (_phase == RoundPhase.IDLE)
            return;

        _currentTurnIndex++;

        if (_currentTurnIndex >= _currentLayerAgents.Count)
        {
            ProcessNextLayer();
        }
        else
        {
            StartCurrentTurn();
        }
    }

    public bool IsPlayerTurn()
    {
        return CurrentActor is PlayerProgramModel;
    }

    #endregion
}
