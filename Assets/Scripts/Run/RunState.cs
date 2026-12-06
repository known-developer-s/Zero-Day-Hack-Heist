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

    /// <summary>
    /// 장착한 모듈 (플레이어 프로그램에 설치한 것과 같은 객체)
    /// </summary>
    public IReadOnlyList<ModuleModel> Modules => _modules;
    private readonly List<ModuleModel> _modules = new();

    /// <summary>
    /// 런 화폐 (CR)
    /// </summary>
    public int Chips => _chips;
    private int _chips = GameConstants.RunStartChips;

    // 결과 화면용 기록
    public int Kills => _kills;
    private int _kills;

    public int EarnedChips => _earnedChips;
    private int _earnedChips;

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
        var run = new RunState(seed, securityLevel, player);

        for (int i = 0, iMax = modules.Count; i < iMax; i++)
        {
            run.AddModule(modules[i]);
        }

        return run;
    }

    /// <summary>
    /// 다음 전투 시드
    /// </summary>
    public ulong NextBattleSeed()
    {
        return _random.NextULong();
    }

    /// <summary>
    /// 상점, 보상 목록 뽑기용 (전투 시드와 따로 씀)
    /// </summary>
    public SeededRandom CreateRandom()
    {
        return new SeededRandom(_random.NextULong());
    }

    #region Chips

    /// <param name="isEarned">결과 화면 획득 기록에 넣을지 (판매는 안 넣음)</param>
    public void AddChips(int amount, bool isEarned = true)
    {
        _chips += amount;

        if (isEarned)
            _earnedChips += amount;
    }

    public bool TrySpendChips(int amount)
    {
        if (_chips < amount)
            return false;

        _chips -= amount;
        return true;
    }

    public void RecordKill()
    {
        _kills++;
    }

    #endregion

    #region Build

    /// <summary>
    /// 기본 슬롯 + 패치로 늘어난 슬롯
    /// </summary>
    public int ModuleSlotCount
    {
        get
        {
            var count = GameConstants.DefaultModuleSlotCount;
            for (int i = 0, iMax = _modules.Count; i < iMax; i++)
            {
                count += _modules[i].GetModuleSlotAdder();
            }
            return count;
        }
    }

    public bool HasFreeSlot => _modules.Count < ModuleSlotCount;

    /// <summary>
    /// 런 중 최대 모듈 수에 닿았는지 (더 받으려면 언인스톨)
    /// </summary>
    public bool IsModuleFull => _modules.Count >= GameConstants.MaxModuleCount;

    public bool HasModule(string commandId)
    {
        for (int i = 0, iMax = _modules.Count; i < iMax; i++)
        {
            if (_modules[i].Command.Data.id == commandId)
                return true;
        }
        return false;
    }

    public void AddModule(CommandData data)
    {
        var module = new ModuleModel(data);
        _modules.Add(module);
        _player.InstallModule(module);
    }

    public void ReplaceModule(ModuleModel oldModule, CommandData data)
    {
        if (!_modules.Remove(oldModule))
            return;

        _player.UninstallModule(oldModule);
        AddModule(data);
    }

    public void RemoveModule(ModuleModel module)
    {
        if (_modules.Remove(module))
            _player.UninstallModule(module);
    }

    public void RemovePatch(ModuleModel module, PatchModel patch)
    {
        module.UninstallPatch(patch);
    }

    public static bool CanAddPatch(ModuleModel module)
    {
        return module.InstalledPatches.Count < GameConstants.DefaultMaxPatchesPerModule;
    }

    /// <summary>
    /// 자리도 있고 패치가 이 모듈 타입에 맞는지
    /// </summary>
    public static bool CanAddPatch(ModuleModel module, string patchId)
    {
        var data = DataLoader.GetPatchData(patchId);
        return CanAddPatch(module) && (data == null || data.CanInstallOn(module.Command.Data.type));
    }

    public void AddPatch(ModuleModel module, string patchId)
    {
        if (CanAddPatch(module))
            module.InstallPatch(patchId);
    }

    public void Repair(int amount)
    {
        _player.TryHeal(amount, out _);
    }

    #endregion
}
