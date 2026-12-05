/// <summary>
/// 난수 생성기 인터페이스
/// </summary>
public interface IRandom
{
    /// <summary>
    /// min 이상 max 미만
    /// </summary>
    int Range(int minInclusive, int maxExclusive);
}
