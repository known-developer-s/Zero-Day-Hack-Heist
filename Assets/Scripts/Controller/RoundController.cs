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
    private RoundPhase _phase = RoundPhase.IDLE;

    public CombatController Combat => _combat;
    public BattleRandom BattleRandom => _random;
    public int CurrentRound => _currentRound;
    public int CurrentLayer => _currentLayer;
    public RoundPhase Phase => _phase;
    public ProgramModel CurrentActor => _currentLayerAgents.Count > 0 ? _currentLayerAgents[_currentTurnIndex] : null;

    // 이벤트
    public event Action<RoundPhase> OnPhaseChanged;
    public event Action<ProgramModel> OnTurnStarted;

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

    public void StartBattle(List<ProgramModel> participants, ulong seed)
    {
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

            enemy.DecideEnemyLayer();
        }

        // 4. 플레이어 입력 대기
        SetPhase(RoundPhase.LAYER_SELECT);
    }

    public void OnPlayerSelectLayer(int layer)
    {
        if (!SetPhase(RoundPhase.PROCESSING))
            return;

        // 5. 플레이어 라운드 준비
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

        // 7. 턴 처리 시작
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
            // TODO: AI 행동
        }
    }

    private void SortCurrentLayerAgents()
    {
        if (_currentLayerAgents.Count <= 1)
            return;

        // 정렬 중에 다시 굴리지 않도록 주사위 값을 먼저 정해둠
        var rollValues = new Dictionary<ProgramModel, int>();
        for (int i = 0, iMax = _currentLayerAgents.Count; i < iMax; i++)
        {
            rollValues[_currentLayerAgents[i]] = DamageCalculator.RollDice(_random.TurnOrder);
        }

        _currentLayerAgents.Sort((a, b) =>
        {
            // 1. 우선권 먼저
            bool aPriority = a.HasPriority();
            bool bPriority = b.HasPriority();
            if (aPriority != bPriority)
                return bPriority.CompareTo(aPriority);

            // 2. 주사위가 낮은 쪽이 먼저
            return rollValues[a].CompareTo(rollValues[b]);
        });
    }

    public void EndRound()
    {
        // 라운드 종료 트리거
        for (int i = 0, iMax = _participants.Count; i < iMax; i++)
        {
            _participants[i].OnRoundEnd();
        }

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
