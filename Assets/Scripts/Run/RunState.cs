using System.Collections.Generic;

/// <summary>
/// 한 판 동안 유지되는 데이터
/// 플레이어 프로그램은 전투가 끝나도 그대로 이어서 씀
/// </summary>
public class RunState
{
    /// <summary>
    /// 런 시드
    /// </summary>
    public ulong Seed => _seed;
    private readonly ulong _seed;

    public int SecurityLevel => _securityLevel;
    private readonly int _securityLevel;

    /// <summary>
    /// 배포된 프로세스 번호 (런 시드 그대로, 발라트로 시드처럼 공유/재현용)
    /// </summary>
    public string Pid => $"0x{_seed:X16}";

    public PlayerProgramModel Player => _player;
    private readonly PlayerProgramModel _player;

    private readonly SeededRandom _random;

    public RunState(ulong seed, int securityLevel, PlayerProgramModel player)
    {
        _seed = seed;
        _securityLevel = securityLevel;
        _player = player;
        _random = new SeededRandom(seed);
    }

    public static RunState Create(ProgramData program, IReadOnlyList<CommandData> modules, ulong seed, int securityLevel)
    {
        var player = new PlayerProgramModel(program);
        for (int i = 0, iMax = modules.Count; i < iMax; i++)
        {
            player.InstallCommand(modules[i].id);
        }

        return new RunState(seed, securityLevel, player);
    }

    /// <summary>
    /// 다음 전투 시드
    /// </summary>
    public ulong NextBattleSeed()
    {
        return _random.NextULong();
    }
}
