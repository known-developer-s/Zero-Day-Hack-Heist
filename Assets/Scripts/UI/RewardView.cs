using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 고르기 화면 (전투 승리 보상, 게이트웨이 팩 공용)
/// 승리 보상: 모듈/패치/무결성 설치 중 하나, 누르면 공개되고 되돌리기 없음
/// 설치 팝업 → 왼쪽 패널에서 설치된 모듈 포커스 → 다음 게이트웨이 버튼
/// 왼쪽은 지금 장착한 모듈, 오른쪽은 후보 목록 (위아래로 고름)
/// 모듈은 모듈 카드, 패치와 수리는 줄로 보여주고 누르면 바로 고름
/// 패치 설치나 교체처럼 모듈을 골라야 하면 왼쪽 패널에서 고름 (ESC로 취소)
/// ESC는 안 먹고 고를 개수 줄이 빨갛게 깜빡임
/// </summary>
public class RewardView : MonoBehaviour
{
    private const string _HACK_SUCCESS = "access_granted";
    private const string _SECTOR_PWNED = "sector_pwned";
    private const string _CREDIT_GAINED = "credit_gained";
    private const string _PICK_COUNT = "reward_pick_count";
    private const string _PACK_PICK_COUNT = "pack_pick_count";
    private const string _PATCH_TAG = "patch_tag";
    private const string _REPAIR = "repair";
    private const string _INTEGRITY = "integrity_short";

    private const string PATCH_FORMAT = "{0}.patch";
    private const string PATCH_ITEM_FORMAT = "+ {0}.patch  {1}";
    private const string PATCH_PREFIX = "patch_";
    private const string REPAIR_NAME = "fsck";
    private const string MODULE_FORMAT = "{0}.so";

    // 승리 보상
    private const string _REWARD_READY = "reward_ready";
    private const string _REWARD_DONE = "reward_done";
    private const string _INSTALL_MODULE = "install_module";
    private const string _INSTALL_MODULE_DESC = "install_module_desc";
    private const string _INSTALL_PATCH = "install_patch";
    private const string _INSTALL_PATCH_DESC = "install_patch_desc";
    private const string _INSTALL_REPAIR = "install_repair";
    private const string _NEXT_GATEWAY = "next_gateway";
    private const float REVEAL_DELAY = 0.3f;
    private const float PACK_DONE_HOLD = 0.5f;
    private const float PATCH_FOCUS_TINT = 0.25f;

    // ESC 눌렀을 때 고를 개수 줄 깜빡임
    private const float DENY_FLASH_DURATION = 0.5f;
    private const float DISABLED_ALPHA = 0.4f;
    private const string _PATCH_CONFIRM = "patch_install_confirm";
    private const string CONFIRM_TITLE = "root@null: ~";
    private const string CONFIRM_PROMPT = "$ patch --install";

    [SerializeField] private ConfirmPopup _confirmPopup;

    private static readonly Color DENY_COLOR = new(0.878f, 0.353f, 0.275f, 1f);

    [SerializeField] private GameObject _root;

    [Header("Text")]
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _subtitle;
    [SerializeField] private TMP_Text _counter;

    [Header("Left")]
    [SerializeField] private ProgramPanelView _programPanel;

    [Header("Right List")]
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _listContent;
    [SerializeField] private OfferRowView _rowTemplate;

    [Header("Hack Reward")]
    [SerializeField] private InstallPopupView _installPopup;
    [SerializeField] private Button _nextButton;
    [SerializeField] private Image _nextBackground;
    [SerializeField] private TMP_Text _nextLabel;
    [SerializeField] private Color _nextColor = new(0.91f, 1f, 0.227f, 1f);
    [SerializeField] private Color _nextIdle = new(0.059f, 0.051f, 0.055f, 1f);
    [SerializeField] private Color _nextFocusText = new(0.078f, 0.067f, 0.075f, 1f);

    public bool IsOpen => _root.activeSelf;

    private IReadOnlyList<RunOffer> _rewards;
    private Func<RunOffer, bool> _canPick;
    private Action<RunOffer> _onDeny;
    private Action<RunOffer, Action> _onPick;
    private Action _onDone;
    private RunState _run;

    private int _pickCount;
    private string _counterKey;
    private int _picked;
    private int _focus;
    private float _flashTimer;

    // 목록 한 칸 (모듈은 카드, 나머지는 줄)
    private class Entry
    {
        public RunOffer offer;
        public ModuleCardView card;
        public OfferRowView row;
        public PatchItemView patch;
        public RectTransform Rect => card != null ? (RectTransform)card.transform : (RectTransform)row.transform;
    }
    private readonly List<Entry> _entries = new();
    private readonly List<OfferRowView> _rowPool = new();

    // 왼쪽 패널에서 모듈 고르는 중
    private bool _isPickingModule;
    private string _pickHint;

    // 승리 보상 (고르면 공개, 설치 연출 중에는 입력 막음)
    private bool _isHackReward;
    private bool _isBusy;
    private bool _isWaitingNext;
    private bool _isNextFocused;

    // 지금 적용 중인 것 (패치면 왼쪽 패널에 미리 보기)
    private RunOffer _applying;

    private void Awake()
    {
        _rowTemplate.gameObject.SetActive(false);
        _nextButton.onClick.AddListener(PressNext);
        _nextButton.gameObject.SetActive(false);
        _root.SetActive(false);
    }

    /// <param name="rewards">모듈, 패치, 수리 (버튼으로만 보이고 고르면 공개)</param>
    /// <param name="canPick">고를 수 있는지 (무결성 가득 찬 수리 등)</param>
    /// <param name="onPick">고른 보상 적용 (패치처럼 모듈을 골라야 하면 끝났을 때 콜백)</param>
    /// <param name="onDeny">못 고를 때 (콘솔에 이유 찍기)</param>
    /// <param name="onDone">다 고르면 호출</param>
    public void Show(RunState run, bool isBoss, int chips, IReadOnlyList<RunOffer> rewards,
        Func<RunOffer, bool> canPick, Action<RunOffer> onDeny, Action<RunOffer, Action> onPick, Action onDone)
    {
        _onDeny = onDeny;
        _isHackReward = true;
        var ok = ColorUtility.ToHtmlStringRGB(ColorPalette.Selected);
        var title = $"<color=#{ok}>{UIText.Get(isBoss ? _SECTOR_PWNED : _HACK_SUCCESS)}</color>";
        _counterKey = _PICK_COUNT;
        OpenInternal(run, title, string.Format(UIText.Get(_CREDIT_GAINED), chips), rewards, 1, canPick, onPick, onDone);
    }

    /// <summary>
    /// 상점 팩 (제목, 부제를 직접 넣음)
    /// </summary>
    public void ShowPack(RunState run, string title, string subtitle, IReadOnlyList<RunOffer> offers,
        Func<RunOffer, bool> canPick, Action<RunOffer> onDeny, Action<RunOffer, Action> onPick, Action onDone)
    {
        _onDeny = onDeny;
        _isHackReward = false;
        _counterKey = _PACK_PICK_COUNT;
        OpenInternal(run, title, subtitle, offers, 1, canPick, onPick, onDone);
    }

    private void OpenInternal(RunState run, string title, string subtitle, IReadOnlyList<RunOffer> rewards, int pickCount,
        Func<RunOffer, bool> canPick, Action<RunOffer, Action> onPick, Action onDone)
    {
        _run = run;
        _rewards = rewards;
        _canPick = canPick;
        _onPick = onPick;
        _onDone = onDone;
        _pickCount = Mathf.Min(pickCount, rewards.Count);
        _picked = 0;
        _flashTimer = 0f;
        _isPickingModule = false;
        _isBusy = false;
        _isWaitingNext = false;
        _nextButton.gameObject.SetActive(false);

        _title.text = title;
        _subtitle.text = subtitle;

        _root.SetActive(true);
        _programPanel.SetPickMode(null);
        _programPanel.SetPanelFocus(false);
        _programPanel.Refresh(run);

        BuildList();
        _focus = 0;
        RefreshList();
        _scroll.verticalNormalizedPosition = 1f;

        // 고를 게 없으면 바로 넘어감
        if (_pickCount <= 0)
            Finish();
    }

    #region Input

    /// <summary>
    /// 위아래: 목록 이동 (모듈 고르는 중이면 왼쪽 패널 이동)
    /// </summary>
    public void MoveFocus(int direction)
    {
        if (!_root.activeSelf)
            return;

        if (_isPickingModule)
        {
            _programPanel.MoveFocus(direction);
            return;
        }

        // 설치 끝나면 아래로 다음 게이트웨이 버튼
        if (_isWaitingNext)
        {
            var isFocused = direction > 0;
            if (isFocused != _isNextFocused)
            {
                _isNextFocused = isFocused;
                RefreshNextButton();
                SoundPlayer.Play(SoundPlayer.TYPE);
            }
            return;
        }

        if (_isBusy || _entries.Count == 0)
            return;

        var next = Mathf.Clamp(_focus + direction, 0, _entries.Count - 1);
        if (next == _focus)
            return;

        _focus = next;
        RefreshList();
        ScrollToFocused();
        SoundPlayer.Play(SoundPlayer.TYPE);
    }

    /// <summary>
    /// Enter, Space
    /// </summary>
    public void PickFocused()
    {
        if (!_root.activeSelf)
            return;

        if (_isPickingModule)
            _programPanel.PickFocused();
        else if (_isWaitingNext)
            PressNext();
        else if (_isBusy)
            _installPopup.Skip();
        else
            Pick(_focus);
    }

    /// <summary>
    /// ESC: 모듈 고르는 중이면 취소, 아니면 못 닫는다는 걸 고를 개수 줄로 알려줌
    /// </summary>
    public void DenyCancel()
    {
        if (!_root.activeSelf)
            return;

        // 승리 보상은 고른 뒤 되돌리기 없음
        if (_isPickingModule && !_isHackReward)
        {
            _applying = null;
            _programPanel.SetPatchPreview(null);
            EndPickModule();
            return;
        }

        if (_isBusy && !_isPickingModule)
            return;

        _flashTimer = DENY_FLASH_DURATION;
        SoundPlayer.Play(SoundPlayer.ERROR);
    }

    #endregion

    /// <summary>
    /// 패치 설치, 꽉 찼을 때 교체처럼 장착 모듈을 골라야 할 때 (왼쪽 패널)
    /// </summary>
    /// <param name="onDeny">못 고르는 모듈 눌렀을 때 (콘솔에 이유)</param>
    private void ConfirmPick(ModuleModel module, Action<ModuleModel> onPick)
    {
        _programPanel.LockPatchPreview(module);
        EndPickModule();
        SoundPlayer.Play(SoundPlayer.SELECT);
        onPick?.Invoke(module);
    }

    public void PickModule(string hint, Func<ModuleModel, bool> canPick, Action<ModuleModel> onPick, Action<ModuleModel> onDeny = null)
    {
        _isPickingModule = true;
        _pickHint = hint;

        // 패치면 포커스 모듈 아래에 미리 보기 (고르면 그 자리에 고정)
        var isPatch = _applying != null && _applying.Type == RunOfferType.PATCH;
        _programPanel.SetPatchPreview(isPatch ? GetPatchLine(_applying.Id) : null, canPick);

        _programPanel.SetPickMode(module =>
        {
            if (!canPick(module))
            {
                SoundPlayer.Play(SoundPlayer.ERROR);
                // 못 넣는 패치는 미리 보기 줄 흔들기
                if (isPatch)
                    _programPanel.ShakePatchPreview(module);
                onDeny?.Invoke(module);
                return;
            }

            // 이미 패치가 있으면 한 번 더 확인
            if (isPatch && module.InstalledPatches.Count > 0)
            {
                _confirmPopup.Open(CONFIRM_TITLE, CONFIRM_PROMPT, UIText.Get(_PATCH_CONFIRM), () => ConfirmPick(module, onPick));
                return;
            }

            ConfirmPick(module, onPick);
        });
        _programPanel.SetPanelFocus(true);
        _programPanel.Enter();
        RefreshList();
    }

    private void EndPickModule()
    {
        _isPickingModule = false;
        _programPanel.SetPickMode(null);
        _programPanel.SetPanelFocus(false);
        RefreshList();
    }

    private void Update()
    {
        if (_flashTimer <= 0f)
            return;

        _flashTimer -= Time.unscaledDeltaTime;
        _counter.color = Color.Lerp(ColorPalette.TextLabel, DENY_COLOR, Mathf.Clamp01(_flashTimer / DENY_FLASH_DURATION));
    }

    private void Pick(int index)
    {
        if (_isPickingModule || _picked >= _pickCount || index < 0 || index >= _entries.Count)
            return;

        var offer = _entries[index].offer;
        if (offer.IsSold || !_canPick(offer))
        {
            SoundPlayer.Play(SoundPlayer.ERROR);
            if (!offer.IsSold)
                _onDeny?.Invoke(offer);
            return;
        }

        if (_isHackReward)
            StartCoroutine(PlayHackReward(offer));
        else
            Apply(offer);
    }

    // 공개 → 적용 (패치는 왼쪽에서 모듈 고름) → 설치 팝업 → 왼쪽으로 날아감 → 다음 게이트웨이
    private IEnumerator PlayHackReward(RunOffer offer)
    {
        _isBusy = true;
        _picked = 1;
        offer.MarkSold();
        SoundPlayer.Play(SoundPlayer.SELECT);

        _applying = offer;
        RefreshList();
        yield return new WaitForSecondsRealtime(REVEAL_DELAY);

        var before = SnapshotPatches();
        var integrityBefore = _run.Player.CurrentIntegrity;

        var isApplied = false;
        _onPick?.Invoke(offer, () => isApplied = true);
        while (!isApplied)
            yield return null;

        // 수리는 설치 팝업 없이 왼쪽 무결성 숫자가 오름
        var isInstalled = false;
        if (offer.Type == RunOfferType.REPAIR)
            _programPanel.PlayIntegrityUp(integrityBefore, () => isInstalled = true);
        else
            _installPopup.Play(GetInstallName(offer), () => isInstalled = true);
        while (!isInstalled)
            yield return null;

        _applying = null;
        _programPanel.SetPatchPreview(null);
        _programPanel.Refresh(_run);
        var installed = FindInstalled(before);
        if (installed != null)
            _programPanel.ShowFocus(installed);
        RefreshList();

        _isNextFocused = false;
        _isWaitingNext = true;
        _nextButton.gameObject.SetActive(true);
        RefreshNextButton();
    }

    // 실행 버튼과 같은 모양 (포커스면 채움)
    private void RefreshNextButton()
    {
        var label = UIText.Get(_NEXT_GATEWAY);
        _nextBackground.color = _isNextFocused ? _nextColor : _nextIdle;
        _nextLabel.color = _isNextFocused ? _nextFocusText : _nextColor;
        _nextLabel.text = _isNextFocused ? $"> {label} <" : label;
    }

    // 새 모듈이나 패치가 늘어난 모듈을 찾으려고 적용 전 상태 기억
    private Dictionary<ModuleModel, int> SnapshotPatches()
    {
        var before = new Dictionary<ModuleModel, int>();
        for (int i = 0, iMax = _run.Modules.Count; i < iMax; i++)
        {
            before[_run.Modules[i]] = _run.Modules[i].InstalledPatches.Count;
        }
        return before;
    }

    private ModuleModel FindInstalled(Dictionary<ModuleModel, int> before)
    {
        for (int i = 0, iMax = _run.Modules.Count; i < iMax; i++)
        {
            var module = _run.Modules[i];
            if (!before.TryGetValue(module, out var patchCount) || module.InstalledPatches.Count > patchCount)
                return module;
        }
        return null;
    }

    private void PressNext()
    {
        if (!_isWaitingNext)
            return;

        _isWaitingNext = false;
        SoundPlayer.Play(SoundPlayer.SELECT);
        Finish();
    }

    private static string GetInstallName(RunOffer offer)
    {
        switch (offer.Type)
        {
            case RunOfferType.MODULE:
                return string.Format(MODULE_FORMAT, offer.Id);
            case RunOfferType.PATCH:
                return string.Format(PATCH_FORMAT, offer.Id.Replace(PATCH_PREFIX, string.Empty));
            default:
                return REPAIR_NAME;
        }
    }

    // 팩: 적용 (패치는 왼쪽에서 모듈 고름) → 설치 팝업 → 설치된 모듈 포커스
    private void Apply(RunOffer offer)
    {
        SoundPlayer.Play(SoundPlayer.SELECT);
        var before = SnapshotPatches();
        var integrityBefore = _run.Player.CurrentIntegrity;
        _applying = offer;
        _onPick?.Invoke(offer, () => StartCoroutine(PlayInstall(offer, before, integrityBefore)));
    }

    private IEnumerator PlayInstall(RunOffer offer, Dictionary<ModuleModel, int> before, int integrityBefore)
    {
        _isBusy = true;
        offer.MarkSold();
        _picked++;
        RefreshList();

        var isInstalled = false;
        if (offer.Type == RunOfferType.REPAIR)
            _programPanel.PlayIntegrityUp(integrityBefore, () => isInstalled = true);
        else
            _installPopup.Play(GetInstallName(offer), () => isInstalled = true);
        while (!isInstalled)
            yield return null;

        _applying = null;
        _programPanel.SetPatchPreview(null);
        _programPanel.Refresh(_run);
        var installed = FindInstalled(before);
        if (installed != null)
            _programPanel.ShowFocus(installed);
        RefreshList();

        if (_picked < _pickCount)
        {
            _isBusy = false;
            yield break;
        }

        yield return new WaitForSecondsRealtime(PACK_DONE_HOLD);
        Finish();
    }

    private void Finish()
    {
        var onDone = _onDone;
        _isPickingModule = false;
        _isBusy = false;
        _isWaitingNext = false;
        _isHackReward = false;
        _applying = null;
        _programPanel.SetPatchPreview(null);
        _programPanel.SetPickMode(null);
        ReleaseList();
        _root.SetActive(false);
        _onPick = null;
        _onDone = null;
        onDone?.Invoke();
    }

    #region List

    private void BuildList()
    {
        ReleaseList();

        for (int i = 0, iMax = _rewards.Count; i < iMax; i++)
        {
            var offer = _rewards[i];
            var entry = new Entry { offer = offer };

            var command = !_isHackReward && offer.Type == RunOfferType.MODULE ? DataLoader.GetCommandData(offer.Id) : null;
            if (command != null)
            {
                entry.card = PoolManager.Instance.GetModuleCard();
                entry.card.transform.SetParent(_listContent, false);
                entry.card.Bind(command);
            }
            else
            {
                entry.row = GetRow();
                entry.row.SetText(_isHackReward ? GetHackRowText(offer) : GetRowText(offer));
                entry.row.SetBoxVisible(_isHackReward || offer.Type != RunOfferType.PATCH);
                if (!_isHackReward && offer.Type == RunOfferType.PATCH)
                    entry.patch = AddPatchItem(entry.row, offer.Id);
            }

            entry.Rect.SetAsLastSibling();
            var index = i;
            var input = PointerInput.GetOrAdd(entry.Rect.gameObject);
            input.OnEnter += () => Hover(index);
            input.OnClick += () => Pick(index);
            _entries.Add(entry);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_listContent);
    }

    private void Hover(int index)
    {
        if (_isPickingModule || _isBusy || index == _focus)
            return;

        _focus = index;
        RefreshList();
    }

    // 고른 건 선택 표시, 포커스는 테두리, 못 고르는 건 흐리게
    private void RefreshList()
    {
        var canPickMore = _picked < _pickCount;
        for (int i = 0, iMax = _entries.Count; i < iMax; i++)
        {
            var entry = _entries[i];
            var isSold = entry.offer.IsSold;
            var isAvailable = canPickMore && !isSold && _canPick(entry.offer);
            var isFocused = !_isPickingModule && i == _focus;

            if (entry.card != null)
            {
                entry.card.SetState(isSold, isFocused);
                SetAlpha(entry.card.gameObject, isAvailable || isSold ? 1f : DISABLED_ALPHA);
            }
            else
            {
                entry.row.SetState(isSold, isFocused, isAvailable);
                if (entry.patch != null)
                    entry.patch.SetBackground(GetPatchColor(entry.patch, isSold, isFocused));
            }
        }

        if (_isPickingModule)
            _counter.text = _pickHint;
        else if (_isHackReward)
            _counter.text = UIText.Get(_picked > 0 ? _REWARD_DONE : _REWARD_READY);
        else
            _counter.text = string.Format(UIText.Get(_counterKey), _picked, _pickCount);
        _counter.color = ColorPalette.TextLabel;
    }

    private static void SetAlpha(GameObject target, float alpha)
    {
        if (!target.TryGetComponent<CanvasGroup>(out var group))
            group = target.AddComponent<CanvasGroup>();
        group.alpha = alpha;
    }

    // 패치 줄: 고른 것 초록, 포커스는 살짝 밝게
    private static Color GetPatchColor(PatchItemView patch, bool isSelected, bool isFocused)
    {
        if (isSelected)
            return ColorPalette.CardSelectedBackground;

        var normal = patch.GetDefaultBackground();
        return isFocused ? Color.Lerp(normal, ColorPalette.Highlightened, PATCH_FOCUS_TINT) : normal;
    }

    // 승리 보상 버튼 (종류만, 뭐가 나올지는 고르면 공개)
    private static string GetHackRowText(RunOffer offer)
    {
        var dim = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        switch (offer.Type)
        {
            case RunOfferType.MODULE:
                return $"{UIText.Get(_INSTALL_MODULE)}\n<size=70%><color=#{dim}>{UIText.Get(_INSTALL_MODULE_DESC)}</color></size>";
            case RunOfferType.PATCH:
                return $"{UIText.Get(_INSTALL_PATCH)}\n<size=70%><color=#{dim}>{UIText.Get(_INSTALL_PATCH_DESC)}</color></size>";
            default:
                var intColor = ColorUtility.ToHtmlStringRGB(ColorPalette.TextInt);
                return $"{UIText.Get(_INSTALL_REPAIR)}\n<size=70%><color=#{intColor}>{UIText.Get(_INTEGRITY)} +{GameConstants.RepairAmount}</color></size>";
        }
    }

    private string GetRowText(RunOffer offer)
    {
        var dim = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        switch (offer.Type)
        {
            // 패치는 패치 줄만 (이름, 태그 없이)
            case RunOfferType.PATCH:
                return string.Empty;

            case RunOfferType.REPAIR:
                var desc = $"<color=#{ColorUtility.ToHtmlStringRGB(ColorPalette.TextInt)}>{UIText.Get(_INTEGRITY)} +{GameConstants.RepairAmount}</color>";
                return $"<size=70%><color=#{dim}>[{UIText.Get(_REPAIR)}]</color></size>\n{REPAIR_NAME}\n<size=80%>{desc}</size>";

            default:
                return offer.Id;
        }
    }

    // 모듈 카드에 붙는 것과 같은 패치 줄
    private static PatchItemView AddPatchItem(OfferRowView row, string patchId)
    {
        var item = PoolManager.Instance.GetPatchItem();
        item.transform.SetParent(row.Holder, false);
        item.SetDesc(GetPatchLine(patchId));
        return item;
    }

    private static string GetPatchLine(string patchId)
    {
        var data = DataLoader.GetPatchData(patchId);
        return string.Format(PATCH_ITEM_FORMAT, patchId.Replace(PATCH_PREFIX, string.Empty), data != null ? data.GetDescWithTarget() : string.Empty);
    }

    private OfferRowView GetRow()
    {
        OfferRowView row;
        if (_rowPool.Count > 0)
        {
            row = _rowPool[_rowPool.Count - 1];
            _rowPool.RemoveAt(_rowPool.Count - 1);
        }
        else
        {
            row = Instantiate(_rowTemplate, _listContent);
        }

        row.gameObject.SetActive(true);
        return row;
    }

    private void ReleaseList()
    {
        for (int i = 0, iMax = _entries.Count; i < iMax; i++)
        {
            var entry = _entries[i];
            if (entry.Rect.TryGetComponent<PointerInput>(out var input))
                Destroy(input);

            ReleaseEntry(entry);
        }
        _entries.Clear();
    }

    private void ReleaseEntry(Entry entry)
    {
        if (entry.card != null)
        {
            SetAlpha(entry.card.gameObject, 1f);
            PoolManager.Instance.ReleaseModuleCard(entry.card);
            return;
        }

        if (entry.patch != null)
        {
            entry.patch.ResetBackground();
            PoolManager.Instance.ReleasePatchItem(entry.patch);
        }

        entry.row.gameObject.SetActive(false);
        _rowPool.Add(entry.row);
    }

    // 포커스 칸이 안 보이면 스크롤
    private void ScrollToFocused()
    {
        if (_focus < 0 || _focus >= _entries.Count)
            return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(_listContent);
        var viewHeight = _scroll.viewport.rect.height;
        var scrollRange = _listContent.rect.height - viewHeight;
        if (scrollRange <= 0f)
            return;

        var item = _entries[_focus].Rect;
        var top = -item.anchoredPosition.y - item.rect.height * (1f - item.pivot.y);
        var bottom = top + item.rect.height;
        var viewTop = (1f - _scroll.verticalNormalizedPosition) * scrollRange;

        if (top < viewTop)
            viewTop = top;
        else if (bottom > viewTop + viewHeight)
            viewTop = bottom - viewHeight;
        else
            return;

        _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(viewTop / scrollRange);
    }

    #endregion
}
