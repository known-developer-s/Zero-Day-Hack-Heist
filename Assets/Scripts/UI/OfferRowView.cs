using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보상, 팩 목록 한 줄 (패치, 수리 같은 모듈 카드가 아닌 항목)
/// 위에 글자, 아래 패치 줄 자리
/// </summary>
public class OfferRowView : MonoBehaviour
{
    [SerializeField] private Image _background;
    [SerializeField] private Outline _frame;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private RectTransform _holder;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private VerticalLayoutGroup _layout;

    public RectTransform Holder => _holder;

    // 테두리 없는 줄 (패치): 여백 없이 패치 줄만, 표시는 패치 줄 배경으로
    private bool _isBoxless;
    private RectOffset _boxPadding;

    /// <summary>
    /// 비우면 글자 줄 숨김 (패치는 패치 줄만)
    /// </summary>
    public void SetText(string text)
    {
        _label.text = text;
        _label.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    /// <summary>
    /// false면 테두리, 배경, 여백 없이 (패치 줄)
    /// </summary>
    public void SetBoxVisible(bool isVisible)
    {
        _boxPadding ??= new RectOffset(_layout.padding.left, _layout.padding.right, _layout.padding.top, _layout.padding.bottom);

        _isBoxless = !isVisible;
        _frame.enabled = isVisible;
        _layout.padding = isVisible ? _boxPadding : new RectOffset();
    }

    /// <summary>
    /// 모듈 카드와 같은 규칙 (고른 것: 배경, 포커스: 테두리)
    /// </summary>
    public void SetState(bool isSelected, bool isFocused, bool isAvailable)
    {
        _group.alpha = isAvailable || isSelected ? 1f : 0.4f;

        if (_isBoxless)
        {
            _background.color = Color.clear;
            return;
        }

        _background.color = isSelected ? ColorPalette.CardSelectedBackground : ColorPalette.CardBackground;

        if (isFocused)
            _frame.effectColor = ColorPalette.Highlightened;
        else
            _frame.effectColor = isSelected ? ColorPalette.Selected : ColorPalette.BorderDefault;
    }
}
