using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 고르기 화면 (전투 승리 보상, 상점 팩 공용)
/// 후보 중 정해진 개수만큼 고르면 바로 닫힘
/// 모듈, 패치는 누르면 상세(뒤로/선택)를 먼저 보여줌
/// ESC는 안 먹고 고를 개수 줄이 빨갛게 깜빡임
/// </summary>
public class RewardView : MonoBehaviour
{
    private const string _HACK_SUCCESS = "access_granted";
    private const string _SECTOR_PWNED = "sector_pwned";
    private const string _CREDIT_GAINED = "credit_gained";
    private const string _PICK_COUNT = "reward_pick_count";
    private const string _PACK_PICK_COUNT = "pack_pick_count";
    private const string _ACQUIRED = "acquired";

    // ESC 눌렀을 때 고를 개수 줄 깜빡임
    private const float DENY_FLASH_DURATION = 0.5f;
    private static readonly Color DENY_COLOR = new(1f, 0.35f, 0.35f, 1f);

    [SerializeField] private GameObject _root;

    [Header("Text")]
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _subtitle;
    [SerializeField] private TMP_Text _counter;

    [Header("Choice")]
    [SerializeField] private ShopItemView[] _choices;
    [SerializeField] private OfferDetailView _detail;

    public bool IsOpen => _root.activeSelf;

    private IReadOnlyList<RunOffer> _rewards;
    private Func<RunOffer, bool> _canPick;
    private Action<RunOffer> _onDeny;
    private Action<RunOffer, Action> _onPick;
    private Action _onDone;

    private int _pickCount;
    private string _counterKey;
    private int _picked;
    private int _focus;
    private float _flashTimer;

    private void Awake()
    {
        for (int i = 0, iMax = _choices.Length; i < iMax; i++)
        {
            var index = i;
            _choices[i].OnHover += () => SetFocus(index);
            _choices[i].OnClick += () => Pick(index);
        }

        _root.SetActive(false);
    }

    /// <param name="pickCount">고를 수 있는 개수</param>
    /// <param name="canPick">고를 수 있는지 (무결성 가득 찬 수리 등)</param>
    /// <param name="onPick">고른 보상 적용 (패치처럼 모듈을 골라야 하면 끝났을 때 콜백)</param>
    /// <param name="onDeny">못 고를 때 (콘솔에 이유 찍기)</param>
    /// <param name="onDone">다 고르면 호출</param>
    public void Show(bool isBoss, int chips, IReadOnlyList<RunOffer> rewards, int pickCount,
        Func<RunOffer, bool> canPick, Action<RunOffer> onDeny, Action<RunOffer, Action> onPick, Action onDone)
    {
        _onDeny = onDeny;
        var ok = ColorUtility.ToHtmlStringRGB(ColorPalette.Selected);
        var title = $"<color=#{ok}>{UIText.Get(isBoss ? _SECTOR_PWNED : _HACK_SUCCESS)}</color>";
        _counterKey = _PICK_COUNT;
        OpenInternal(title, string.Format(UIText.Get(_CREDIT_GAINED), chips), rewards, pickCount, canPick, onPick, onDone);
    }

    /// <summary>
    /// 상점 팩 (제목, 부제를 직접 넣음)
    /// </summary>
    public void ShowPack(string title, string subtitle, IReadOnlyList<RunOffer> offers,
        Func<RunOffer, bool> canPick, Action<RunOffer> onDeny, Action<RunOffer, Action> onPick, Action onDone)
    {
        _onDeny = onDeny;
        _counterKey = _PACK_PICK_COUNT;
        OpenInternal(title, subtitle, offers, 1, canPick, onPick, onDone);
    }

    private void OpenInternal(string title, string subtitle, IReadOnlyList<RunOffer> rewards, int pickCount,
        Func<RunOffer, bool> canPick, Action<RunOffer, Action> onPick, Action onDone)
    {
        _rewards = rewards;
        _canPick = canPick;
        _onPick = onPick;
        _onDone = onDone;
        _pickCount = Mathf.Min(pickCount, rewards.Count);
        _picked = 0;
        _flashTimer = 0f;

        _title.text = title;
        _subtitle.text = subtitle;

        RefreshChoices();
        SetFocus(0);
        _root.SetActive(true);

        // 고를 게 없으면 바로 넘어감
        if (_pickCount <= 0)
            Finish();
    }

    public void MoveFocus(int direction)
    {
        if (_detail.IsOpen)
            _detail.OnHorizontal(direction);
        else if (_root.activeSelf)
            SetFocus(Mathf.Clamp(_focus + direction, 0, _choices.Length - 1));
    }

    /// <summary>
    /// Enter, Space
    /// </summary>
    public void PickFocused()
    {
        if (_detail.IsOpen)
            _detail.Activate();
        else if (_root.activeSelf)
            Pick(_focus);
    }

    /// <summary>
    /// ESC: 상세면 뒤로, 아니면 못 닫는다는 걸 고를 개수 줄로 알려줌
    /// </summary>
    public void DenyCancel()
    {
        if (_detail.IsOpen)
        {
            _detail.Back();
            return;
        }

        if (!_root.activeSelf)
            return;

        _flashTimer = DENY_FLASH_DURATION;
        SoundPlayer.Play(SoundPlayer.ERROR);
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
        if (_picked >= _pickCount || index < 0 || index >= _rewards.Count)
            return;

        var offer = _rewards[index];
        if (offer.IsSold || !_canPick(offer))
        {
            _choices[index].Deny();
            if (!offer.IsSold)
                _onDeny?.Invoke(offer);
            return;
        }

        // 모듈, 패치는 상세 보고 고르기
        if (offer.Type == RunOfferType.MODULE || offer.Type == RunOfferType.PATCH)
        {
            _detail.Open(offer, onSelect: () => Apply(offer), onBack: null);
            return;
        }

        Apply(offer);
    }

    private void Apply(RunOffer offer)
    {
        _onPick?.Invoke(offer, () =>
        {
            offer.MarkSold();
            _picked++;
            RefreshChoices();

            if (_picked >= _pickCount)
                Finish();
        });
    }

    private void Finish()
    {
        var onDone = _onDone;
        _root.SetActive(false);
        _onPick = null;
        _onDone = null;
        onDone?.Invoke();
    }

    private void SetFocus(int index)
    {
        _focus = index;
        for (int i = 0, iMax = _choices.Length; i < iMax; i++)
        {
            _choices[i].SetFocus(i == _focus);
        }
    }

    private void RefreshChoices()
    {
        var acquired = UIText.Get(_ACQUIRED);
        var canPickMore = _picked < _pickCount;

        for (int i = 0, iMax = _choices.Length; i < iMax; i++)
        {
            var offer = i < _rewards.Count ? _rewards[i] : null;
            _choices[i].SetOffer(offer, canPickMore && offer != null && _canPick(offer), soldText: acquired);
        }

        _counter.text = string.Format(UIText.Get(_counterKey), _picked, _pickCount);
        _counter.color = ColorPalette.TextLabel;
    }
}
