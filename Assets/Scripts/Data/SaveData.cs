using System;
using System.Collections.Generic;

[Serializable]
public class SaveData
{
    // 해금
    public List<string> unlockedPrograms = new();
    public List<string> unlockedCommands = new();

    // 발견 (소스코드 획득, 해금 가능)
    public List<string> discoveredPrograms = new();
    public List<string> discoveredCommands = new();

    // 해금용 재화
    public int cache;

    // 런 기록
    public List<RunRecord> runHistory = new();

    // 스토리 진행
    public StoryProgress storyProgress = new();

    // 클리어한 최고 보안 등급 (0이면 없음)
    public int highestClearedSecurity;
}

[Serializable]
public class StoryProgress
{
    public int clearCount;          // 회차 = clearCount + 1
    public int cycleFailCount;      // 이번 회차 실패 횟수 (클리어하면 0)
    public bool hasSeenFirstOpening;
    public bool hasMetHinderer;
    public bool hasMetHelper;
}

[Serializable]
public class RunRecord
{
    public string programId;
    public int reachedSector;
    public bool cleared;
    public int earnedChips;
    public List<BattleRecord> battles = new();
}

[Serializable]
public class BattleRecord
{
    public int battleId;
    public int sector;
    public int clearedRound;  // -1이면 실패
}
