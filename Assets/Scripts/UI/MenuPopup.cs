using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 메뉴 목록 팝업 (터미널 창)
/// 위아래로 고르고 확인하면 창 닫고 실행
/// </summary>
public class MenuPopup : MonoBehaviour
{
    [SerializeField] private TerminalPopup _popup;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private MenuItemView[] _items;

    public bool IsOpen => _popup.IsOpen;

    private Action[] _actions;
    private int _focus;

    private void Awake()
    {
        _popup.OnCloseRequested += Close;

        for (int i = 0, iMax = _items.Length; i < iMax; i++)
        {
            var index = i;
            _items[i].Initialize(onHover: () => SetFocus(index), onClick: () => Select(index));
        }
    }

    /// <summary>
    /// labels, actions는 _items 순서대로 (남는 항목은 숨김)
    /// </summary>
    public void Open(string windowTitle, string prompt, string title, string[] labels, Action[] actions)
    {
        _actions = actions;
        _title.text = title;

        for (int i = 0, iMax = _items.Length; i < iMax; i++)
        {
            var isUsed = i < labels.Length;
            _items[i].gameObject.SetActive(isUsed);

            if (isUsed)
                _items[i].SetText(labels[i]);
        }

        SetFocus(0);
        _popup.Open(windowTitle, prompt);
    }

    public void Close()
    {
        _popup.Close();
    }

    public void OnNavigate(int direction)
    {
        var count = Mathf.Min(_items.Length, _actions.Length);
        SetFocus(Mathf.Clamp(_focus + direction, 0, count - 1));
    }

    public void OnConfirm()
    {
        SoundPlayer.Play(SoundPlayer.SELECT);
        Select(_focus);
    }

    private void SetFocus(int index)
    {
        _focus = index;

        for (int i = 0, iMax = _items.Length; i < iMax; i++)
        {
            _items[i].SetFocus(i == _focus);
        }
    }

    private void Select(int index)
    {
        if (_actions == null || index >= _actions.Length)
            return;

        // 다음 팝업이 바로 열릴 수 있게 먼저 닫음
        Close();
        _actions[index]?.Invoke();
    }
}
