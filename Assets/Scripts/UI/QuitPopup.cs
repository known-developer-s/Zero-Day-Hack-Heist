using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 종료 확인 팝업 (터미널 창)
/// </summary>
public class QuitPopup : MonoBehaviour
{
    private const string WINDOW_TITLE = "root@null: ~";
    private const string PROMPT = "$ sudo shutdown now";
    private const string _QUIT_CONFIRM = "quit_confirm";
    private const string _YES = "yes";
    private const string _NO = "no";

    [SerializeField] private TerminalPopup _popup;

    [Header("Text")]
    [SerializeField] private TMP_Text _message;

    [Header("Menu")]
    [SerializeField] private MenuItemView _yesItem;
    [SerializeField] private MenuItemView _noItem;

    public bool IsOpen => _popup.IsOpen;

    // 0: 예 1: 아니오
    private int _focusIndex;

    private Action _onYes;

    private void Awake()
    {
        _popup.OnCloseRequested += Close;

        _yesItem.Initialize(onHover: () => SetFocus(0), onClick: Yes);
        _noItem.Initialize(onHover: () => SetFocus(1), onClick: Close);
    }

    public void Open(Action onYes)
    {
        _onYes = onYes;

        _message.text = UIText.Get(_QUIT_CONFIRM);
        _yesItem.SetText(UIText.Get(_YES));
        _noItem.SetText(UIText.Get(_NO));

        _popup.Open(WINDOW_TITLE, PROMPT);

        // 실수로 꺼지지 않게 아니오가 기본
        SetFocus(1);
    }

    public void Close()
    {
        _popup.Close();
        _onYes = null;
    }

    public void OnNavigate(int direction)
    {
        SetFocus(Mathf.Clamp(_focusIndex + direction, 0, 1));
    }

    public void OnConfirm()
    {
        if (_focusIndex == 0)
            Yes();
        else
            Close();
    }

    private void Yes()
    {
        var onYes = _onYes;
        Close();
        onYes?.Invoke();
    }

    private void SetFocus(int index)
    {
        _focusIndex = index;
        _yesItem.SetFocus(index == 0);
        _noItem.SetFocus(index == 1);
    }
}
