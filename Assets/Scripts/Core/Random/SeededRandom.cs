using System;

/// <summary>
/// 시드 고정 난수 생성기 (xorshift128+)
/// 같은 시드면 항상 같은 값
/// </summary>
public class SeededRandom : IRandom
{
    private ulong _s0;
    private ulong _s1;

    public ulong Seed => _seed;
    private readonly ulong _seed;

    public SeededRandom(ulong seed)
    {
        _seed = seed;

        // splitmix64로 상태 초기화 (전부 0이면 0만 나옴)
        var x = seed;
        _s0 = SplitMix64(ref x);
        _s1 = SplitMix64(ref x);
    }

    public int Range(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), $"max({maxExclusive})는 min({minInclusive})보다 커야 함");

        var range = (ulong)((long)maxExclusive - minInclusive);

        // 모듈로 편향 방지 (배수 구간 넘으면 다시 뽑음)
        var limit = ulong.MaxValue / range * range;
        ulong value;
        do
        {
            value = NextULong();
        }
        while (value >= limit);

        return (int)(minInclusive + (long)(value % range));
    }

    /// <summary>
    /// 64비트 난수 (시드 만들 때)
    /// </summary>
    public ulong NextULong()
    {
        unchecked
        {
            var x = _s0;
            var y = _s1;
            _s0 = y;
            x ^= x << 23;
            _s1 = x ^ y ^ (x >> 17) ^ (y >> 26);
            return _s1 + y;
        }
    }

    private static ulong SplitMix64(ref ulong x)
    {
        unchecked
        {
            x += 0x9E3779B97F4A7C15UL;
            var z = x;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
