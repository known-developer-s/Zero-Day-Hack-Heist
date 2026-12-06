using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메뉴 한 줄 (이름, 설명), 포커스면 노랗게 채움
/// 타이틀 메뉴, 데스크톱 애플리케이션 공용
/// </summary>
public class MenuRowView : MonoBehaviour
{
    [SerializeField] private Image _background;
    [SerializeField] private TMP_Text _label;
    [Tooltip("없어도 됨")]
    [SerializeField] private TMP_Text _sub;

    [Header("Color")]
    [SerializeField] private Color _focusBackground = new(0.91f, 1f, 0.23f, 1f);
    [SerializeField] private Color _normalText = new(0.93f, 0.9f, 0.86f, 1f);
    [SerializeField] private Color _focusText = new(0.08f, 0.07f, 0.07f, 1f);
    [SerializeField] private Color _subText = new(0.71f, 0.68f, 0.64f, 1f);
    [SerializeField] private Color _focusSubText = new(0.29f, 0.29f, 0.13f, 1f);
    [SerializeField] private Color _disabledText = new(0.29f, 0.25f, 0.27f, 1f);

    public bool IsInteractable => _isInteractable;

    private bool _isFocused;
    private bool _isInteractable = true;

    public void Initialize(Action onHover, Action onClick)
    {
        var pointer = PointerInput.GetOrAdd(gameObject);
        pointer.OnEnter += () => onHover?.Invoke();
        pointer.OnClick += () => onClick?.Invoke();
        Refresh();
    }

    public void SetText(string label, string sub = null)
    {
        _label.text = label;
        if (_sub == null)
            return;

        _sub.text = sub ?? string.Empty;
        _sub.gameObject.SetActive(!string.IsNullOrEmpty(sub));
    }

    public void SetFocus(bool isFocused)
    {
        _isFocused = isFocused;
        Refresh();
    }

    public void SetInteractable(bool isInteractable)
    {
        _isInteractable = isInteractable;
        Refresh();
    }

    private void Refresh()
    {
        var isFilled = _isFocused && _isInteractable;
        _background.color = isFilled ? _focusBackground : Color.clear;
        _label.color = !_isInteractable ? _disabledText : isFilled ? _focusText : _normalText;

        if (_sub != null)
            _sub.color = isFilled ? _focusSubText : _subText;
    }
}
