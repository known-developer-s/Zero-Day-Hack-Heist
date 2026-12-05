public static class GameConstants
{
    // 레이어
    public const int MinLayer = 1;
    public const int MaxLayer = 6;

    // 섹터
    public const int TotalSectors = 7;

    // 보안 등급 (난이도)
    public const int MinSecurityLevel = 1;
    public const int MaxSecurityLevel = 5;

    /// <summary>
    /// 섹터별 최대 레이어 수
    /// </summary>
    public static int GetMaxLayerBySector(int sector)
    {
        return sector switch
        {
            1 or 2 => 3,
            3 or 4 => 4,
            5 or 6 => 5,
            7 => 6,
            _ => 3
        };
    }

    // 모듈/패치
    public const int DefaultMaxPatchesPerModule = 3;
    public const int DefaultModuleSlotCount = 2;   // 시작 모듈 슬롯 수

    // 주사위
    public const int DICE_COUNT = 2;
    public const int DICE_SIDES = 6;
    public const int DEFAULT_TARGET = 10;
    public const int DIVIDE_NUMBER = 2;
    public const int FUMBLE = 12;
    public const int CRITICAL = 2;
}
