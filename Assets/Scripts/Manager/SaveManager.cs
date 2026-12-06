using System.Collections.Generic;
using System.IO;
using NaughtyAttributes;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    private const string SAVE_FILE_NAME = "save.json";

    private SaveData _saveData;

    // 기본 해금 프로그램
    private readonly string[] DEFAULT_UNLOCKED_PROGRAMS = { "proc_ghost" };

#if UNITY_EDITOR
    // 에디터 테스트용 추가 해금
    private readonly string[] TEST_UNLOCKED_PROGRAMS = { "proc_daemon", "proc_proxy" };
    private readonly string[] TEST_UNLOCKED_MODULES = { "cmd_inject", "cmd_snipe", "cmd_bruteforce", "cmd_firewall", "cmd_overclock", "cmd_cookie" };
#endif

    // 기본 해금 모듈 (튜토리얼에서 둘 다 장착)
    private readonly string[] DEFAULT_UNLOCKED_MODULES = { "cmd_ping", "cmd_scan" };

    private string SavePath => Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);

    private void Awake()
    {
        Load();
    }

    #region Save/Load

    public void Save()
    {
        // SaveData를 JSON 문자열로 변환
        var json = JsonUtility.ToJson(_saveData, true);

        // 파일에 쓰기
        File.WriteAllText(SavePath, json);

        Debug.Log($"[SaveManager] Saved to {SavePath}");
    }

    public void Load()
    {
        // 파일 존재 여부 체크
        if (!File.Exists(SavePath))
        {
            Debug.Log("[SaveManager] No save file found, creating new save");
            CreateNewSave();
            return;
        }

        // 파일에서 JSON 읽기
        var json = File.ReadAllText(SavePath);

        // JSON을 SaveData로 파싱
        _saveData = JsonUtility.FromJson<SaveData>(json);

        // 예전 세이브에는 스토리 진행이 없음
        _saveData.storyProgress ??= new StoryProgress();
        UnlockDefaultPrograms();
        UnlockDefaultModules();

        Debug.Log("[SaveManager] Loaded save file");
    }

    private void CreateNewSave()
    {
        _saveData = new SaveData();

        // 기본 프로그램 해금
        UnlockDefaultPrograms();
        UnlockDefaultModules();

        Save();
    }

    public void DeleteSave()
    {
        if (File.Exists(SavePath))
        {
            File.Delete(SavePath);
            Debug.Log("[SaveManager] Save file deleted");
        }

        CreateNewSave();
    }

#if UNITY_EDITOR

    // 테스트용 인스펙터 버튼
    [Button("스토리 진행 초기화")]
    private void ResetStoryProgress()
    {
        if (_saveData == null)
            Load();

        _saveData.storyProgress = new StoryProgress();
        Save();
        Debug.Log("[SaveManager] 스토리 진행 초기화");
    }

    [Button("세이브 삭제")]
    private void DeleteSaveForDebug()
    {
        DeleteSave();
    }

#endif

    #endregion

    #region Program Unlock

    public bool IsProgramUnlocked(string programId)
    {
        return _saveData.unlockedPrograms.Contains(programId);
    }

    public bool IsProgramDiscovered(string programId)
    {
        return _saveData.discoveredPrograms.Contains(programId);
    }

    public void DiscoverProgram(string programId)
    {
        if (_saveData.discoveredPrograms.Contains(programId))
            return;

        _saveData.discoveredPrograms.Add(programId);
        Save();
    }

    public void UnlockProgram(string programId)
    {
        if (_saveData.unlockedPrograms.Contains(programId))
            return;

        _saveData.unlockedPrograms.Add(programId);
        Save();
    }

    public List<string> GetUnlockedPrograms()
    {
        return _saveData.unlockedPrograms;
    }

    public List<string> GetDiscoveredPrograms()
    {
        return _saveData.discoveredPrograms;
    }

    #endregion

    #region Module Unlock

    public bool IsModuleUnlocked(string moduleId)
    {
        return _saveData.unlockedCommands.Contains(moduleId);
    }

    public bool IsModuleDiscovered(string moduleId)
    {
        return _saveData.discoveredCommands.Contains(moduleId);
    }

    public void DiscoverModule(string moduleId)
    {
        if (_saveData.discoveredCommands.Contains(moduleId))
            return;

        _saveData.discoveredCommands.Add(moduleId);
        Save();
    }

    public void UnlockModule(string moduleId)
    {
        if (_saveData.unlockedCommands.Contains(moduleId))
            return;

        _saveData.unlockedCommands.Add(moduleId);
        Save();
    }

    public List<string> GetUnlockedModules()
    {
        return _saveData.unlockedCommands;
    }

    // 기본 프로그램이 빠진 예전 세이브도 채워줌
    private void UnlockDefaultPrograms()
    {
        foreach (var programId in DEFAULT_UNLOCKED_PROGRAMS)
        {
            if (!_saveData.unlockedPrograms.Contains(programId))
                _saveData.unlockedPrograms.Add(programId);
        }

#if UNITY_EDITOR
        foreach (var programId in TEST_UNLOCKED_PROGRAMS)
        {
            if (!_saveData.unlockedPrograms.Contains(programId))
                _saveData.unlockedPrograms.Add(programId);
        }
#endif
    }

    private void UnlockDefaultModules()
    {
        foreach (var moduleId in DEFAULT_UNLOCKED_MODULES)
        {
            if (!_saveData.unlockedCommands.Contains(moduleId))
                _saveData.unlockedCommands.Add(moduleId);
        }

#if UNITY_EDITOR
        foreach (var moduleId in TEST_UNLOCKED_MODULES)
        {
            if (!_saveData.unlockedCommands.Contains(moduleId))
                _saveData.unlockedCommands.Add(moduleId);
        }
#endif
    }

    public List<string> GetDiscoveredModules()
    {
        return _saveData.discoveredCommands;
    }

    #endregion

    #region Cache (해금용 재화)

    public int GetCache()
    {
        return _saveData.cache;
    }

    public void AddCache(int amount)
    {
        _saveData.cache += amount;
        Save();
    }

    public bool SpendCache(int amount)
    {
        if (_saveData.cache < amount)
            return false;

        _saveData.cache -= amount;
        Save();
        return true;
    }

    #endregion

    #region Story Progress

    public StoryContext GetStoryContext(int sector = 0)
    {
        var progress = _saveData.storyProgress;

        return new StoryContext(
            cycle: progress.clearCount + 1,
            sector: sector,
            cycleFailCount: progress.cycleFailCount,
            isFirstPlay: !progress.hasSeenFirstOpening,
            hasMetHinderer: progress.hasMetHinderer);
    }

    /// <summary>
    /// 이어할 진행이 있는지 (오프닝을 봤거나 런 기록이 있음)
    /// </summary>
    public bool HasProgress()
    {
        return _saveData.storyProgress.hasSeenFirstOpening || (_saveData.runHistory != null && _saveData.runHistory.Count > 0);
    }

    public void MarkFirstOpeningSeen()
    {
        if (_saveData.storyProgress.hasSeenFirstOpening)
            return;

        _saveData.storyProgress.hasSeenFirstOpening = true;
        Save();
    }

    public void MarkHindererMet()
    {
        if (_saveData.storyProgress.hasMetHinderer)
            return;

        _saveData.storyProgress.hasMetHinderer = true;
        Save();
    }

    public void MarkHelperMet()
    {
        if (_saveData.storyProgress.hasMetHelper)
            return;

        _saveData.storyProgress.hasMetHelper = true;
        Save();
    }

    public void RecordRunFail()
    {
        _saveData.storyProgress.cycleFailCount++;
        Save();
    }

    public void RecordRunClear()
    {
        _saveData.storyProgress.clearCount++;
        _saveData.storyProgress.cycleFailCount = 0;
        Save();
    }

    #endregion

    #region Security Level

    /// <summary>
    /// 선택 가능한 최고 보안 등급 (클리어한 등급 + 1)
    /// </summary>
    public int GetMaxUnlockedSecurity()
    {
        var level = _saveData.highestClearedSecurity + 1;
        return Mathf.Clamp(level, GameConstants.MinSecurityLevel, GameConstants.MaxSecurityLevel);
    }

    public void RecordSecurityClear(int level)
    {
        if (level <= _saveData.highestClearedSecurity)
            return;

        _saveData.highestClearedSecurity = level;
        Save();
    }

    #endregion

    #region Run History

    public void AddRunRecord(RunRecord record)
    {
        _saveData.runHistory.Add(record);
        Save();
    }

    public List<RunRecord> GetRunHistory()
    {
        return _saveData.runHistory;
    }

    #endregion
}
