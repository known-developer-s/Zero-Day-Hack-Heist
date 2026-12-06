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
    public const int MaxModuleCount = 4;

    // 주사위
    public const int DICE_COUNT = 2;
    public const int DICE_SIDES = 6;
    // 2d6이 목표값 이상이면 성공 (높을수록 좋음)
    public const int DEFAULT_TARGET = 5;
    public const int DIVIDE_NUMBER = 2;
    // 펌블 기본치, 자기 레이어 이하도 펌블 (그 라운드 행동 불가)
    public const int FUMBLE = 2;
    public const int CRITICAL = 12;

    // 스페셜(12) 나오면 굴린 쪽 무결성 회복
    public const int SpecialHealMin = 1;
    public const int SpecialHealMax = 3;

    // 회피 판정: 방어자 2d6이 (이 값 - 회피 보정) 이상이면 회피
    // 회피 펌블은 레이어 상관없이 2만
    public const int DODGE_BASE = 8;

    // 연속 실패 보정 (플레이어만)
    public const int MaxMissBonus = 2;

    // 체인 (라운드를 넘어 연속 명중)
    public const int MaxChain = 4;
    public const float ChainStep = 0.25f;

    // 라운드당 고르는 수
    public const int AttackPerRound = 1;
    public const int SupportPerRound = 1;
}
