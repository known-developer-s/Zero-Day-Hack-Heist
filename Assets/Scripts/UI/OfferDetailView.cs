using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 보상, 팩 항목 상세 (모듈은 모듈 카드, 패치는 패치 줄)
/// 뒤로 / 선택, 좌우로 버튼 이동, ESC 뒤로
/// </summary>
public class OfferDetailView : MonoBehaviour
{
    private const string _MODULE_INFO = "module_info";
    private const string _PATCH_INFO = "patch_info";
    private const string _BACK = "back";
    private const string _SELECT = "select";
    private const string PATCH_FORMAT = "+ {0}.patch  {1}";
    private const string PATCH_PREFIX = "patch_";

    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _title;

    [Tooltip("모듈 카드, 패치 줄이 붙는 곳")]
    [SerializeField] private RectTransform _holder;

    [Header("Button")]
    [SerializeField] private ShopItemView _backButton;
    [SerializeField] private ShopItemView _selectButton;

    public bool IsOpen => _root.activeSelf;

    private Action _onSelect;
    private Action _onBack;
    private bool _isSelectFocused = true;

    private ModuleCardView _moduleCard;
    private PatchItemView _patchItem;

    private void Awake()
    {
        _backButton.OnClick += Back;
        _backButton.OnHover += () => SetFocus(false);
        _selectButton.OnClick += Select;
        _selectButton.OnHover += () => SetFocus(true);
        _root.SetActive(false);
    }

    public void Open(RunOffer offer, Action onSelect, Action onBack)
    {
        _onSelect = onSelect;
        _onBack = onBack;

        ReleaseContent();

        if (offer.Type == RunOfferType.MODULE)
        {
            _title.text = UIText.Get(_MODULE_INFO);
            _moduleCard = PoolManager.Instance.GetModuleCard();
            _moduleCard.transform.SetParent(_holder, false);
            _moduleCard.Bind(DataLoader.GetCommandData(offer.Id));
            _moduleCard.SetState(isSelected: false, isFocused: false);
        }
        else
        {
            var patch = DataLoader.GetPatchData(offer.Id);
            _title.text = UIText.Get(_PATCH_INFO);
            _patchItem = PoolManager.Instance.GetPatchItem();
            _patchItem.transform.SetParent(_holder, false);
            _patchItem.SetDesc(string.Format(PATCH_FORMAT, offer.Id.Replace(PATCH_PREFIX, string.Empty), patch?.GetDescWithTarget()));
        }

        _backButton.SetText(UIText.Get(_BACK), true);
        _selectButton.SetText(UIText.Get(_SELECT), true);
        SetFocus(true);

        _root.SetActive(true);
    }

    public void OnHorizontal(int direction)
    {
        SetFocus(direction > 0);
    }

    /// <summary>
    /// Enter, Space
    /// </summary>
    public void Activate()
    {
        if (_isSelectFocused)
            Select();
        else
            Back();
    }

    public void Back()
    {
        var onBack = _onBack;
        Close();
        onBack?.Invoke();
    }

    private void Select()
    {
        var onSelect = _onSelect;
        Close();
        onSelect?.Invoke();
    }

    private void Close()
    {
        _root.SetActive(false);
        _onSelect = null;
        _onBack = null;
        ReleaseContent();
    }

    private void SetFocus(bool isSelect)
    {
        _isSelectFocused = isSelect;
        _selectButton.SetFocus(isSelect);
        _backButton.SetFocus(!isSelect);
    }

    private void ReleaseContent()
    {
        if (_moduleCard != null)
        {
            PoolManager.Instance.ReleaseModuleCard(_moduleCard);
            _moduleCard = null;
        }

        if (_patchItem != null)
        {
            PoolManager.Instance.ReleasePatchItem(_patchItem);
            _patchItem = null;
        }
    }
}
