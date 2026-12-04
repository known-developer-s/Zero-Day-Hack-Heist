/// <summary>
/// 난수 생성기 인터페이스
/// 전투 로직이 UnityEngine.Random에 직접 의존하지 않게 하고, 테스트에서 고정값을 주입할 수 있게 분리
/// </summary>
public interface IRandom
{
    /// <summary>
    /// [minInclusive, maxExclusive) 범위의 정수 (UnityEngine.Random.Range(int, int)와 같은 규칙)
    /// </summary>
    int Range(int minInclusive, int maxExclusive);
}
