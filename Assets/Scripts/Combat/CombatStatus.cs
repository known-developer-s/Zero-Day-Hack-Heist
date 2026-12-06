using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CombatStatus : IReadOnlyCombatStatus
{
    public int Layer => _layer;
    private int _layer;
    public int Clock => _clock;
    private int _clock;
    public int RemainingClock => _clock - _usedClock;
    private int _usedClock;
    private int _carriedClock;

    /// <summary>
    /// 라운드를 넘어 이어진 연속 명중 수
    /// </summary>
    public int ChainCount => _chainCount;
    private int _chainCount;

    /// <summary>
    /// 연속 실패 수 (명중하면 0)
    /// </summary>
    public int MissStreak => _missStreak;
    private int _missStreak;

    private bool _hasAttackedThisRound;

    /// <summary>
    /// 펌블 뜨면 그 라운드 동안 행동 불가, 회피도 못 함
    /// </summary>
    public bool IsFumbled => _isFumbled;
    private bool _isFumbled;

    public void SetFumbled()
    {
        _isFumbled = true;
    }

    public static int GetDistance(ProgramModel a, ProgramModel b)
    {
        return Mathf.Abs(a.Combat.Layer - b.Combat.Layer);
    }

    public void SetLayer(int layer)
    {
        _layer = layer;
    }

    public void SetClock(int clock)
    {
        _clock = _carriedClock + clock;
        _carriedClock = 0;
    }

    public void ResetUsedClock()
    {
        _usedClock = 0;
    }

    public void AddCarriedClock(int clock)
    {
        _carriedClock += clock;
    }

    public bool IsSufficient(int needCost)
    {
        return RemainingClock >= needCost;
    }

    public void OnAttackHit()
    {
        _hasAttackedThisRound = true;
        _missStreak = 0;
        if (_chainCount < GameConstants.MaxChain)
            _chainCount++;
    }

    public void OnAttackMiss()
    {
        _hasAttackedThisRound = true;
        _missStreak++;
        _chainCount = 0;
    }

    /// <summary>
    /// 공격 안 한 라운드가 있으면 체인 끊김
    /// </summary>
    public void EndRoundChain()
    {
        if (!_hasAttackedThisRound)
            _chainCount = 0;

        _hasAttackedThisRound = false;
        _isFumbled = false;
    }

    public bool UseClock(int clock)
    {
        if (IsSufficient(clock))
        {
            _usedClock += clock;
            return true;
        }

        return false;
    }

}

public interface IReadOnlyCombatStatus
{
    int Layer { get; }
    int Clock { get; }
    int RemainingClock { get; }
    int ChainCount { get; }
    int MissStreak { get; }
    bool IsFumbled { get; }
}