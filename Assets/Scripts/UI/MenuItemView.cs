using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 메뉴 한 줄 (텍스트 버튼)
/// 포커스되면 앞에 > 붙이고 하이라이트
/// </summary>
public class MenuItemView : MonoBehaviour
{
    private const string FOCUS_PREFIX = "> ";
    private const string NORMAL_PREFIX = "  ";

    [SerializeField] private TMP_Text _label;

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
        _label.text = (_isFocused ? FOCUS_PREFIX : NORMAL_PREFIX) + _text;

        if (!_isInteractable)
            _label.color = ColorPalette.TextLabel;
        else if (_isFocused)
            _label.color = ColorPalette.Highlightened;
        else
            _label.color = ColorPalette.DefaultText;
    }
}
