using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상점, 보상 카드 하나 (버튼)
/// 호버: 포커스, 클릭: 구매/선택
/// </summary>
public class ShopItemView : MonoBehaviour
{
    private const string _MODULE_TAG = "module_tag";
    private const string _PATCH_TAG = "patch_tag";
    private const string _REPAIR = "repair";
    private const string _SOLD = "sold";
    private const string _INTEGRITY = "integrity_short";
    private const string _ATTACK = "payload";
    private const string _MODULE_PACK = "module_pack";
    private const string _PATCH_PACK = "patch_pack";
    private const string _PACK_DESC = "pack_desc";
    private const string MODULE_PACK_NAME = "random.so";
    private const string PATCH_PACK_NAME = "random.patch";
    private const string MODULE_FORMAT = "{0}.so";
    private const string PATCH_FORMAT = "{0}.patch";
    private const string PATCH_PREFIX = "patch_";
    private const string PRICE_FORMAT = "{0} CR";

    // 못 살 때 흔들림 (빌드 씬 배포 버튼과 같음)
    private const float SHAKE_DURATION = 0.3f;
    private const float SHAKE_POWER = 12f;
    private const float SHAKE_SPEED = 60f;

    [SerializeField] private Button _button;
    [SerializeField] private Image _background;
    [SerializeField] private Outline _outline;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Color _disabledText = new(0.29f, 0.25f, 0.27f, 1f);

    public event Action OnClick;
    public event Action OnHover;

    private bool _isFocused;
    private bool _isAvailable = true;

    private RectTransform _rect;
    private Vector2 _basePos;
    private float _shakeTimer;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _button.onClick.AddListener(() => OnClick?.Invoke());
        PointerInput.GetOrAdd(gameObject).OnEnter += () => OnHover?.Invoke();
    }

    /// <param name="isAvailable">살 수 있는지</param>
    /// <param name="soldText">판매/획득 후 글자 (없으면 판매됨)</param>
    public void SetOffer(RunOffer offer, bool isAvailable, string unavailableReason = null, string soldText = null)
    {
        gameObject.SetActive(offer != null);
        if (offer == null)
            return;

        var tagColor = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        // 보상, 팩 안 항목은 가격 0이라 가격 줄을 안 씀
        var price = offer.IsSold ? (soldText ?? UIText.Get(_SOLD))
            : offer.Price <= 0 ? string.Empty
            : string.Format(PRICE_FORMAT, offer.Price);

        if (!offer.IsSold && !string.IsNullOrEmpty(unavailableReason))
            price = unavailableReason;

        GetTexts(offer, out var tag, out var name, out var desc);
        var priceLine = string.IsNullOrEmpty(price) ? string.Empty : $"\n\n<b>{price}</b>";
        _label.text = $"<size=70%><color=#{tagColor}>[{tag}]</color></size>\n{name}\n<size=70%>{desc}</size>{priceLine}";

        _isAvailable = isAvailable && !offer.IsSold;
        Refresh();
    }

    /// <summary>
    /// 새로고침 같은 한 줄짜리 버튼
    /// </summary>
    public void SetText(string text, bool isAvailable)
    {
        gameObject.SetActive(true);
        _label.text = text;
        _isAvailable = isAvailable;
        Refresh();
    }

    /// <summary>
    /// 못 고를 때 에러음 + 좌우 흔들림
    /// </summary>
    public void Deny()
    {
        // 흔들리는 중에 또 누르면 원래 위치 기준으로 다시 시작
        if (_shakeTimer <= 0f)
            _basePos = _rect.anchoredPosition;

        _shakeTimer = SHAKE_DURATION;
        SoundPlayer.Play(SoundPlayer.ERROR);
    }

    private void Update()
    {
        if (_shakeTimer <= 0f)
            return;

        _shakeTimer -= Time.unscaledDeltaTime;
        if (_shakeTimer <= 0f)
        {
            _rect.anchoredPosition = _basePos;
            return;
        }

        // 남은 시간만큼 점점 약해짐
        var power = SHAKE_POWER * (_shakeTimer / SHAKE_DURATION);
        var offset = Mathf.Sin(_shakeTimer * SHAKE_SPEED) * power;
        _rect.anchoredPosition = _basePos + new Vector2(offset, 0f);
    }

    public void SetFocus(bool isFocused)
    {
        _isFocused = isFocused;
        Refresh();
    }

    private void Refresh()
    {
        _background.color = _isFocused && _isAvailable ? ColorPalette.CardSelectedBackground : ColorPalette.CardBackground;
        _outline.effectColor = _isFocused ? ColorPalette.Highlightened : ColorPalette.BorderDefault;
        // 못 사는 건 확실히 흐리게
        _label.color = _isAvailable ? ColorPalette.DefaultText : _disabledText;
    }

    private static void GetTexts(RunOffer offer, out string tag, out string name, out string desc)
    {
        switch (offer.Type)
        {
            case RunOfferType.MODULE_PACK:
                tag = UIText.Get(_MODULE_PACK);
                name = MODULE_PACK_NAME;
                desc = string.Format(UIText.Get(_PACK_DESC), GameConstants.PackChoiceCount);
                break;

            case RunOfferType.PATCH_PACK:
                tag = UIText.Get(_PATCH_PACK);
                name = PATCH_PACK_NAME;
                desc = string.Format(UIText.Get(_PACK_DESC), GameConstants.PackChoiceCount);
                break;

            case RunOfferType.MODULE:
            {
                var data = DataLoader.GetCommandData(offer.Id);
                tag = UIText.Get(_MODULE_TAG);
                name = string.Format(MODULE_FORMAT, data != null ? data.GetName() : offer.Id);
                var lines = data?.GetDesc();
                desc = lines != null && lines.Length > 0 ? lines[0] : $"{Colored(UIText.Get(_ATTACK) + " " + data?.payload, ColorPalette.TextPwr)} / CLOCK {data?.clockCost}";
                break;
            }
            case RunOfferType.PATCH:
            {
                var data = DataLoader.GetPatchData(offer.Id);
                tag = UIText.Get(_PATCH_TAG);
                name = string.Format(PATCH_FORMAT, offer.Id.Replace(PATCH_PREFIX, string.Empty));
                desc = data != null ? data.GetDescWithTarget() : string.Empty;
                break;
            }
            default:
                tag = UIText.Get(_REPAIR);
                name = "fsck";
                desc = Colored($"{UIText.Get(_INTEGRITY)} +{GameConstants.RepairAmount}", ColorPalette.TextInt);
                break;
        }
    }

    // 빌드 카드랑 같은 무결성, 공격력 색
    private static string Colored(string text, Color color)
    {
        return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }
}
