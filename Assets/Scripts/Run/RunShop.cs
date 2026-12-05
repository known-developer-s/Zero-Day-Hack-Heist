using System.Collections.Generic;

/// <summary>
/// 노드 상점 목록, 팩 후보, 승리 보상 목록
/// 상점은 모듈 팩, 패치 팩, 수리 고정 (노드마다 새로 한 번씩 살 수 있음, 새로고침하면 다시 살 수 있음)
/// </summary>
public class RunShop
{
    public IReadOnlyList<RunOffer> Offers => _offers;
    private readonly List<RunOffer> _offers = new();

    private readonly RunState _run;

    public RunShop(RunState run)
    {
        _run = run;
    }

    /// <summary>
    /// 새 노드 들어갈 때
    /// </summary>
    public void Restock()
    {
        _offers.Clear();
        _offers.Add(new RunOffer(RunOfferType.MODULE_PACK, string.Empty, GameConstants.ShopModulePackPrice));
        _offers.Add(new RunOffer(RunOfferType.PATCH_PACK, string.Empty, GameConstants.ShopPatchPackPrice));
        _offers.Add(new RunOffer(RunOfferType.REPAIR, string.Empty, GameConstants.ShopRepairPrice));
    }

    /// <summary>
    /// 새로고침할 게 있는지 (산 칸이 있어야 의미 있음)
    /// </summary>
    public bool HasSold()
    {
        for (int i = 0, iMax = _offers.Count; i < iMax; i++)
        {
            if (_offers[i].IsSold)
                return true;
        }
        return false;
    }

    /// <summary>
    /// 아직 없는 모듈 중에서 후보 (겹치지 않게)
    /// </summary>
    public List<RunOffer> CreateModulePack()
    {
        var ids = new List<string>();
        foreach (var id in DataLoader.GetCommandIds())
        {
            if (!_run.HasModule(id))
                ids.Add(id);
        }

        return CreatePack(RunOfferType.MODULE, ids);
    }

    /// <summary>
    /// 모듈 팩에서 뽑을 모듈이 남아 있는지
    /// </summary>
    public bool HasModuleCandidate()
    {
        foreach (var id in DataLoader.GetCommandIds())
        {
            if (!_run.HasModule(id))
                return true;
        }
        return false;
    }

    public List<RunOffer> CreatePatchPack()
    {
        return CreatePack(RunOfferType.PATCH, new List<string>(DataLoader.GetPatchIds()));
    }

    /// <summary>
    /// 승리 보상 (모듈 1, 패치 1, 수리 1, 전부 무료)
    /// </summary>
    public List<RunOffer> CreateRewards()
    {
        var random = _run.CreateRandom();
        var rewards = new List<RunOffer>(3);

        var moduleIds = new List<string>();
        foreach (var id in DataLoader.GetCommandIds())
        {
            if (!_run.HasModule(id))
                moduleIds.Add(id);
        }

        var moduleId = moduleIds.RandomSelect(random);
        if (moduleId != null)
            rewards.Add(new RunOffer(RunOfferType.MODULE, moduleId, 0));

        var patchId = new List<string>(DataLoader.GetPatchIds()).RandomSelect(random);
        if (patchId != null)
            rewards.Add(new RunOffer(RunOfferType.PATCH, patchId, 0));

        rewards.Add(new RunOffer(RunOfferType.REPAIR, string.Empty, 0));
        return rewards;
    }

    // 후보 목록에서 겹치지 않게 뽑기
    private List<RunOffer> CreatePack(RunOfferType type, List<string> ids)
    {
        var random = _run.CreateRandom();
        var count = System.Math.Min(GameConstants.PackChoiceCount, ids.Count);
        var pack = new List<RunOffer>(count);

        for (int i = 0; i < count; i++)
        {
            var index = random.Range(0, ids.Count);
            pack.Add(new RunOffer(type, ids[index], 0));
            ids.RemoveAt(index);
        }

        return pack;
    }
}
