/// <summary>
/// 섹터 진입 시 평가하는 등장 슬롯
/// </summary>
public enum SectorEventSlot
{
    HINDER,     // 방해꾼
    HELP,       // 조력자
}

/// <summary>
/// 규칙이 뽑혔을 때의 동작
/// </summary>
public enum SectorEventMode
{
    FIXED,      // 정해진 대사로 등장
    RANDOM,     // 등장 (groupId 없으면 대사는 따로 정함)
    NONE,       // 이번 섹터에는 등장하지 않음
}

/// <summary>
/// SectorEventData.csv 한 줄
/// </summary>
public sealed class SectorEventRule
{
    public int Id => _id;
    private readonly int _id;

    public SectorEventSlot Slot => _slot;
    private readonly SectorEventSlot _slot;

    public int Priority => _priority;
    private readonly int _priority;

    public int CycleMin => _cycleMin;
    private readonly int _cycleMin;

    /// <summary>
    /// 0이면 제한 없음
    /// </summary>
    public int CycleMax => _cycleMax;
    private readonly int _cycleMax;

    /// <summary>
    /// 0이면 모든 섹터
    /// </summary>
    public int Sector => _sector;
    private readonly int _sector;

    /// <summary>
    /// 이번 회차 실패 횟수가 이 값 이상일 때만
    /// </summary>
    public int FailMin => _failMin;
    private readonly int _failMin;

    public SectorEventMode Mode => _mode;
    private readonly SectorEventMode _mode;

    public int Weight => _weight;
    private readonly int _weight;

    public string GroupId => _groupId;
    private readonly string _groupId;

    public SectorEventRule(int id, SectorEventSlot slot, int priority, int cycleMin, int cycleMax, int sector, int failMin, SectorEventMode mode, int weight, string groupId)
    {
        _id = id;
        _slot = slot;
        _priority = priority;
        _cycleMin = cycleMin;
        _cycleMax = cycleMax;
        _sector = sector;
        _failMin = failMin;
        _mode = mode;
        _weight = weight;
        _groupId = groupId ?? string.Empty;
    }

    public bool IsMatch(in StoryContext context)
    {
        if (context.Cycle < _cycleMin)
            return false;

        if (_cycleMax > 0 && context.Cycle > _cycleMax)
            return false;

        if (_sector > 0 && context.Sector != _sector)
            return false;

        return context.CycleFailCount >= _failMin;
    }
}
