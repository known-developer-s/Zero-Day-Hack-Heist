using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메뉴 한 줄 (텍스트 버튼)
/// 포커스되면 앞에 > 붙이고 하이라이트
/// 배경이 연결돼 있으면 > 없이 배경을 채움
/// </summary>
public class MenuItemView : MonoBehaviour
{
    private const string FOCUS_PREFIX = "> ";
    private const string NORMAL_PREFIX = "  ";

    [SerializeField] private TMP_Text _label;
    [Tooltip("없어도 됨")]
    [SerializeField] private Image _background;

    [Header("Color (배경 있을 때)")]
    [SerializeField] private Color _focusBackground = new(0.91f, 1f, 0.23f, 1f);
    [SerializeField] private Color _normalText = new(0.93f, 0.9f, 0.86f, 1f);
    [SerializeField] private Color _focusText = new(0.08f, 0.07f, 0.07f, 1f);
    [SerializeField] private Color _disabledText = new(0.29f, 0.25f, 0.27f, 1f);

    private string _text;
    private bool _isFocused;
    private bool _isInteractable = true;

    public bool IsInteractable => _isInteractable;

    public void Initialize(Action onHover, Action onClick)
    {
        var pointer = PointerInput.GetOrAdd(gameObject);
        pointer.OnEnter += () => onHover?.Invoke();
        pointer.OnClick += () =>
        {
            if (!_isInteractable)
                return;

            SoundPlayer.Play(SoundPlayer.SELECT);
            onClick?.Invoke();
        };
    }

    public void SetText(string text)
    {
        _text = text;
        Refresh();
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
        if (_background != null)
        {
            RefreshFilled();
            return;
        }

        _label.text = (_isFocused ? FOCUS_PREFIX : NORMAL_PREFIX) + _text;

        if (!_isInteractable)
            _label.color = ColorPalette.TextLabel;
        else if (_isFocused)
            _label.color = ColorPalette.Highlightened;
        else
            _label.color = ColorPalette.DefaultText;
    }

    private void RefreshFilled()
    {
        var filled = _isFocused && _isInteractable;
        _label.text = _text;
        _background.color = filled ? _focusBackground : Color.clear;

        if (!_isInteractable)
            _label.color = _disabledText;
        else
            _label.color = filled ? _focusText : _normalText;
    }
}
