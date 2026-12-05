/// <summary>
/// 스토리 규칙을 평가하는 시점
/// </summary>
public enum StoryTrigger
{
    MAIN_BEFORE,    // 메인 메뉴 띄우기 전 (실행당 한 번)
    MAIN_AFTER,     // 메인 메뉴 띄운 후
    BUILD_ENTER,    // 빌드 씬 진입
    BUILD_TUTORIAL, // 빌드 씬 진입 스토리 끝난 뒤 튜토리얼 힌트
    RUN_START,      // 배포 직후
    SECTOR_ENTER,   // 섹터 첫 칸 진입
    BATTLE,         // 전투 중
    BATTLE_WIN,     // 전투 승리
    BATTLE_LOSE,    // 전투 패배
    SECTOR_CLEAR,   // 섹터 보스 승리
    RUN_FAIL,       // 런 실패
    RUN_CLEAR,      // 마지막 섹터 클리어
}

/// <summary>
/// 같은 시점에서 따로 평가하는 슬롯
/// </summary>
public enum StoryEventSlot
{
    MAIN,       // SECTOR_ENTER 외 나머지 시점
    HINDER,     // 방해꾼
    HELP,       // 조력자
}

/// <summary>
/// 규칙이 뽑혔을 때의 동작
/// </summary>
public enum StoryEventMode
{
    FIXED,      // 정해진 대사로 등장
    RANDOM,     // 등장 (groupId 없으면 대사는 따로 정함)
    NONE,       // 등장 안 함
}

/// <summary>
/// 스토리 출력 방식
/// </summary>
public enum StoryViewType
{
    DIALOGUE,   // 대사 창 (한 줄씩 넘김)
    LOG,        // 전체 화면 로그 (아래로 쌓임)
    HINT,       // 튜토리얼 말풍선 (입력 안 막음)
}

/// <summary>
/// 진행 플래그 조건 (빈 칸 = ANY)
/// </summary>
public enum StoryFlag
{
    ANY,
    YES,
    NO,
}

/// <summary>
/// StoryEventData.csv 한 줄
/// </summary>
public sealed class StoryEventRule
{
    public int Id => _id;
    private readonly int _id;

    public StoryTrigger Trigger => _trigger;
    private readonly StoryTrigger _trigger;

    public StoryEventSlot Slot => _slot;
    private readonly StoryEventSlot _slot;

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

    /// <summary>
    /// 최초 시작 스토리를 아직 안 봤는지
    /// </summary>
    public StoryFlag FirstPlay => _firstPlay;
    private readonly StoryFlag _firstPlay;

    /// <summary>
    /// 방해꾼을 만난 적 있는지
    /// </summary>
    public StoryFlag MetHinderer => _metHinderer;
    private readonly StoryFlag _metHinderer;

    public StoryEventMode Mode => _mode;
    private readonly StoryEventMode _mode;

    public int Weight => _weight;
    private readonly int _weight;

    public string GroupId => _groupId;
    private readonly string _groupId;

    public StoryViewType View => _view;
    private readonly StoryViewType _view;

    public StoryEventRule(int id, StoryTrigger trigger, StoryEventSlot slot, int priority, int cycleMin, int cycleMax, int sector, int failMin,
        StoryFlag firstPlay, StoryFlag metHinderer, StoryEventMode mode, int weight, string groupId, StoryViewType view)
    {
        _id = id;
        _trigger = trigger;
        _slot = slot;
        _priority = priority;
        _cycleMin = cycleMin;
        _cycleMax = cycleMax;
        _sector = sector;
        _failMin = failMin;
        _firstPlay = firstPlay;
        _metHinderer = metHinderer;
        _mode = mode;
        _weight = weight;
        _groupId = groupId ?? string.Empty;
        _view = view;
    }

    public bool IsMatch(in StoryContext context)
    {
        if (context.Cycle < _cycleMin)
            return false;

        if (_cycleMax > 0 && context.Cycle > _cycleMax)
            return false;

        if (_sector > 0 && context.Sector != _sector)
            return false;

        if (context.CycleFailCount < _failMin)
            return false;

        if (!IsFlagMatch(_firstPlay, context.IsFirstPlay))
            return false;

        return IsFlagMatch(_metHinderer, context.HasMetHinderer);
    }

    private static bool IsFlagMatch(StoryFlag flag, bool value)
    {
        switch (flag)
        {
            case StoryFlag.YES:
                return value;
            case StoryFlag.NO:
                return !value;
            default:
                return true;
        }
    }
}
