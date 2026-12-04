using UnityEngine;
using UnityEngine.Pool;

public class PoolManager : Singleton<PoolManager>
{
    [Header("Prefabs")]
    [SerializeField] private EffectItemView _effectItemPrefab;
    [SerializeField] private PatchItemView _patchItemPrefab;
    [SerializeField] private ModuleCardView _moduleCardPrefab;

    private ObjectPool<EffectItemView> _effectItemPool;
    private ObjectPool<PatchItemView> _patchItemPool;
    private ObjectPool<ModuleCardView> _moduleCardPool;


    protected override void Awake()
    {
        base.Awake();

        InitEffectItemPool();
        InitPatchItemPool();
        InitModuleCardPool();
    }

    private void InitEffectItemPool()
    {
        _effectItemPool = new ObjectPool<EffectItemView>(
            createFunc: CreateEffectItem,
            actionOnGet: OnGetEffectItem,
            actionOnRelease: OnReleaseEffectItem,
            defaultCapacity: 10
        );
    }

    private EffectItemView CreateEffectItem()
    {
        var item = Instantiate(_effectItemPrefab);
        return item;
    }

    private void OnGetEffectItem(EffectItemView item)
    {
        item.gameObject.SetActive(true);
    }

    private void OnReleaseEffectItem(EffectItemView item)
    {
        item.gameObject.SetActive(false);
    }

    public EffectItemView GetEffectItem()
    {
        return _effectItemPool.Get();
    }

    public void ReleaseEffectItem(EffectItemView item)
    {
        _effectItemPool.Release(item);
    }

    #region Patch Item

    // 패치 풀은 선언만 되고 생성이 안 돼서 GetPatchItem에서 NRE가 나던 문제 수정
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

    // 반납한 오브젝트는 풀 매니저 밑으로 옮겨서 씬이 바뀌어도 같이 파괴되지 않게 함
    private void ReturnToPool(MonoBehaviour item)
    {
        item.gameObject.SetActive(false);
        item.transform.SetParent(transform, false);
    }
}
