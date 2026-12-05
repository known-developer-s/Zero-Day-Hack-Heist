using System;
using System.Runtime.CompilerServices;

/// <summary>
/// 런 진행 상태 관리
/// 섹터 하나에 일반 전투 2번, 보스 1번
/// 순서에 안 맞는 호출은 예외 던짐
/// </summary>
public class RunFlow
{
    public const int NODES_PER_SECTOR = 3;
    public const int BOSS_NODE_INDEX = NODES_PER_SECTOR - 1;

    public event Action<RunPhase> OnPhaseChanged;

    public RunPhase Phase => _phase;
    private RunPhase _phase = RunPhase.NONE;

    /// <summary>
    /// 현재 섹터 (1부터)
    /// </summary>
    public int Sector => _sector;
    private int _sector;

    /// <summary>
    /// 섹터 안의 칸 (0, 1 일반 / 2 보스)
    /// </summary>
    public int NodeIndex => _nodeIndex;
    private int _nodeIndex;

    public int TotalSectors => _totalSectors;
    private readonly int _totalSectors;

    public bool IsBossNode => _nodeIndex == BOSS_NODE_INDEX;
    public bool IsFirstNodeOfSector => _nodeIndex == 0;

    public RunFlow(int totalSectors)
    {
        _totalSectors = totalSectors;
    }

    public void Start()
    {
        Require(RunPhase.NONE);

        _sector = 1;
        _nodeIndex = 0;
        SetPhase(RunPhase.SECTOR_ENTRY);
    }

    public void EnterBattle()
    {
        Require(RunPhase.SECTOR_ENTRY);
        SetPhase(RunPhase.BATTLE);
    }

    public void WinBattle()
    {
        Require(RunPhase.BATTLE);

        if (!IsBossNode)
        {
            SetPhase(RunPhase.REWARD);
            return;
        }

        if (_sector >= _totalSectors)
        {
            SetPhase(RunPhase.RUN_CLEAR);
            return;
        }

        SetPhase(RunPhase.SECTOR_CLEAR);
    }

    public void LoseBattle()
    {
        Require(RunPhase.BATTLE);
        SetPhase(RunPhase.RUN_FAIL);
    }

    public void FinishReward()
    {
        Require(RunPhase.REWARD);

        _nodeIndex++;
        SetPhase(RunPhase.SECTOR_ENTRY);
    }

    public void FinishSectorClear()
    {
        Require(RunPhase.SECTOR_CLEAR);

        _sector++;
        _nodeIndex = 0;
        SetPhase(RunPhase.SECTOR_ENTRY);
    }

    private void SetPhase(RunPhase phase)
    {
        _phase = phase;
        OnPhaseChanged?.Invoke(_phase);
    }

    private void Require(RunPhase expected, [CallerMemberName] string caller = null)
    {
        if (_phase != expected)
            throw new InvalidOperationException($"[RunFlow] {caller}: 현재 단계 {_phase}, 필요한 단계 {expected}");
    }
}
