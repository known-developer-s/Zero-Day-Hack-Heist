using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 메인 게임 매니저
/// 초기화와 핵심 게임 로직 담당
/// </summary>
public class GameManager : Singleton<GameManager>
{
    public SaveManager SaveManager => _saveManager;
    [SerializeField] private SaveManager _saveManager;

    public StoryDatabase Story => _story;
    private StoryDatabase _story;

    public StoryPlayer StoryPlayer => _storyPlayer;
    private StoryPlayer _storyPlayer;

    /// <summary>
    /// 진행 중인 런 (없으면 null)
    /// </summary>
    public RunState CurrentRun => _currentRun;
    private RunState _currentRun;

    /// <summary>
    /// 메인 메뉴에서 고른 보안 등급 (다음 런에 적용)
    /// </summary>
    public int SelectedSecurityLevel => _selectedSecurityLevel;
    private int _selectedSecurityLevel = GameConstants.MinSecurityLevel;

    protected override void Awake()
    {
        base.Awake();

        // 중복이면 파괴됐으니 리턴
        if (Instance != this)
            return;

        // 게임 시작 시 데이터 전부 로드
        DataLoader.LoadAll();

        _story = new StoryDatabase();
        _story.Load(BattleRandom.CreateSeed());
        _storyPlayer = new StoryPlayer(_story);
    }

    public void SelectSecurityLevel(int level)
    {
        _selectedSecurityLevel = Mathf.Clamp(level, GameConstants.MinSecurityLevel, GameConstants.MaxSecurityLevel);
    }

    public void BeginRun(ProgramData program, IReadOnlyList<CommandData> modules)
    {
        _currentRun = RunState.Create(program, modules, BattleRandom.CreateSeed(), _selectedSecurityLevel);
        Debug.Log($"[Game] Run Seed: {_currentRun.Seed}, Security: {_currentRun.SecurityLevel}");
    }

    public void EndRun()
    {
        _currentRun = null;
    }
}
