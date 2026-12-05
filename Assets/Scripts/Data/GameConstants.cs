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

    // 런 화폐 (CR)
    public const int RunStartChips = 4;
    public const int NormalBattleChips = 3;
    public const int BossBattleChips = 6;

    // 승리 보상 고르는 개수
    public const int RewardPickCount = 1;

    // 상점 가격
    public const int ShopModulePackPrice = 6;
    public const int ShopPatchPackPrice = 4;
    public const int ShopRepairPrice = 3;
    public const int ShopRerollPrice = 2;
    public const int RepairAmount = 20;

    // 팩 하나에서 고를 후보 수
    public const int PackChoiceCount = 3;

    // 언인스톨 판매 가격
    public const int ModuleSellPrice = 3;
    public const int PatchSellPrice = 2;

    // 런 중 최대 모듈 수 (넘으면 언인스톨 필요)
    public const int MaxModuleCount = 5;

    // 주사위
    public const int DICE_COUNT = 2;
    public const int DICE_SIDES = 6;
    public const int DEFAULT_TARGET = 10;
    public const int DIVIDE_NUMBER = 2;
    public const int FUMBLE = 12;
    public const int CRITICAL = 2;
}
