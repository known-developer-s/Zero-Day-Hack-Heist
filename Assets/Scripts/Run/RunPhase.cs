/// <summary>
/// 런 진행 단계
/// </summary>
public enum RunPhase
{
    NONE,
    SECTOR_ENTRY,   // 섹터 진입 화면
    BATTLE,
    REWARD,         // 일반 전투 승리 후 성장
    SECTOR_CLEAR,   // 보스 승리 후 섹터 클리어 스토리
    RUN_CLEAR,      // 마지막 섹터 보스 승리
    RUN_FAIL,
}
