/// <summary>
/// 스토리 선택용 진행 상황
/// </summary>
public readonly struct StoryContext
{
    /// <summary>
    /// 회차 = 클리어 횟수 + 1
    /// </summary>
    public readonly int Cycle;

    /// <summary>
    /// 현재 섹터 (섹터 진입 판정용)
    /// </summary>
    public readonly int Sector;

    /// <summary>
    /// 이번 회차 실패 횟수
    /// </summary>
    public readonly int CycleFailCount;

    /// <summary>
    /// 최초 시작 스토리를 아직 안 봤는지
    /// </summary>
    public readonly bool IsFirstPlay;

    /// <summary>
    /// 방해꾼을 만난 적이 있는지
    /// </summary>
    public readonly bool HasMetHinderer;

    public StoryContext(int cycle, int sector, int cycleFailCount, bool isFirstPlay, bool hasMetHinderer)
    {
        Cycle = cycle;
        Sector = sector;
        CycleFailCount = cycleFailCount;
        IsFirstPlay = isFirstPlay;
        HasMetHinderer = hasMetHinderer;
    }

    public StoryContext WithSector(int sector)
    {
        return new StoryContext(Cycle, sector, CycleFailCount, IsFirstPlay, HasMetHinderer);
    }
}
