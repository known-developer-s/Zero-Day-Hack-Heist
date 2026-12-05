using System;

/// <summary>
/// 전투 하나에서 쓰는 난수 묶음
/// 용도별로 스트림 분리 (판정이 추가돼도 다른 쪽 결과 안 바뀌게)
/// </summary>
public class BattleRandom
{
    public ulong Seed => _seed;
    private readonly ulong _seed;

    /// <summary>
    /// 같은 레이어 안의 행동 순서 주사위
    /// </summary>
    public IRandom TurnOrder => _turnOrder;
    private readonly IRandom _turnOrder;

    /// <summary>
    /// 명중 판정 주사위
    /// </summary>
    public IRandom HitCheck => _hitCheck;
    private readonly IRandom _hitCheck;

    /// <summary>
    /// 확률형 효과 (회피 등)
    /// </summary>
    public IRandom Effect => _effect;
    private readonly IRandom _effect;

    /// <summary>
    /// 적 AI 선택
    /// </summary>
    public IRandom AI => _ai;
    private readonly IRandom _ai;

    public BattleRandom(ulong seed)
    {
        _seed = seed;
        _turnOrder = new SeededRandom(DeriveSeed(seed, 1));
        _hitCheck = new SeededRandom(DeriveSeed(seed, 2));
        _effect = new SeededRandom(DeriveSeed(seed, 3));
        _ai = new SeededRandom(DeriveSeed(seed, 4));
    }

    /// <summary>
    /// 현재 시간 기준 시드
    /// </summary>
    public static ulong CreateSeed()
    {
        return (ulong)DateTime.UtcNow.Ticks;
    }

    private static ulong DeriveSeed(ulong seed, ulong streamId)
    {
        unchecked
        {
            return seed ^ (streamId * 0x9E3779B97F4A7C15UL);
        }
    }
}
