using UnityEngine;
using UnityEngine.Pool;

public class PoolManager : Singleton<PoolManager>
{
    [Header("Prefabs")]
    [SerializeField] private EffectItemView _effectItemPrefab;
    [SerializeField] private PatchItemView _patchItemPrefab;
    [SerializeField] private ModuleCardView _moduleCardPrefab;
    [SerializeField] private ProgramCardView _programCardPrefab;

    private ObjectPool<EffectItemView> _effectItemPool;
    private ObjectPool<PatchItemView> _patchItemPool;
    private ObjectPool<ModuleCardView> _moduleCardPool;
    private ObjectPool<ProgramCardView> _programCardPool;


    protected override void Awake()
    {
        base.Awake();

        InitEffectItemPool();
        InitPatchItemPool();
        InitModuleCardPool();
        InitProgramCardPool();
    }

    private void InitEffectItemPool()
    {
        _effectItemPool = new ObjectPool<EffectItemView>(
            createFunc: CreateEffectItem,
            actionOnGet: OnGetEffectItem,
            actionOnRelease: ReturnToPool,
            defaultCapacity: 10
        );
    }

    private EffectItemView CreateEffectItem()
    {
        var item = Instantiate(_effectItemPrefab, transform);
        return item;
    }

    private void OnGetEffectItem(EffectItemView item)
    {
        // 씬 바뀔 때 카드째 파괴된 건 건너뜀
        if (item == null)
            return;

        item.gameObject.SetActive(true);
    }

    public EffectItemView GetEffectItem()
    {
        var item = _effectItemPool.Get();
        while (item == null)
            item = _effectItemPool.Get();
        return item;
    }

    public void ReleaseEffectItem(EffectItemView item)
    {
        _effectItemPool.Release(item);
    }

    #region Patch Item

    // 패치 풀 생성
    private void InitPatchItemPool()
    {
        _patchItemPool = new ObjectPool<PatchItemView>(
            createFunc: () => Instantiate(_patchItemPrefab, transform),
            actionOnGet: item => item.gameObject.SetActive(true),
            actionOnRelease: ReturnToPool,
            defaultCapacity: 10
        );
    }

    public PatchItemView GetPatchItem()
    {
        return _patchItemPool.Get();
    }

    public void ReleasePatchItem(PatchItemView item)
    {
        _patchItemPool.Release(item);
    }

    #endregion

    #region Module Card

    private void InitModuleCardPool()
    {
        _moduleCardPool = new ObjectPool<ModuleCardView>(
            createFunc: () => Instantiate(_moduleCardPrefab, transform),
            actionOnGet: item => item.gameObject.SetActive(true),
            actionOnRelease: ReturnToPool,
            defaultCapacity: GameConstants.DefaultModuleSlotCount
        );
    }

    public ModuleCardView GetModuleCard()
    {
        return _moduleCardPool.Get();
    }

    public void ReleaseModuleCard(ModuleCardView item)
    {
        _moduleCardPool.Release(item);
    }

    #endregion

    #region Program Card

    private void InitProgramCardPool()
    {
        _programCardPool = new ObjectPool<ProgramCardView>(
            createFunc: () => Instantiate(_programCardPrefab, transform),
            actionOnGet: item => item.gameObject.SetActive(true),
            actionOnRelease: ReturnToPool,
            defaultCapacity: 4
        );
    }

    public ProgramCardView GetProgramCard()
    {
        return _programCardPool.Get();
    }

    public void ReleaseProgramCard(ProgramCardView item)
    {
        _programCardPool.Release(item);
    }

    #endregion

    // 씬 바뀔 때 같이 파괴되지 않게 풀 밑으로 옮김
    private void ReturnToPool(MonoBehaviour item)
    {
        item.gameObject.SetActive(false);
        item.transform.SetParent(transform, false);
    }
}
