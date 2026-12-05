using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 예/아니오 확인 팝업 (터미널 창)
/// 종료, 배포, 제작 중지 등 공용
/// </summary>
public class ConfirmPopup : MonoBehaviour
{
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

    /// <param name="defaultYes">true면 예에 포커스 (실수로 눌러도 되는 경우만)</param>
    public void Open(string windowTitle, string prompt, string message, Action onYes, bool defaultYes = false)
    {
        _onYes = onYes;

        _message.text = message;
        _yesItem.SetText(UIText.Get(_YES));
        _noItem.SetText(UIText.Get(_NO));

        _popup.Open(windowTitle, prompt);
        SetFocus(defaultYes ? 0 : 1);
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
        SoundPlayer.Play(SoundPlayer.SELECT);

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
