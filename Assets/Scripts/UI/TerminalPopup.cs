using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 공용 터미널 팝업 (딤 + 불투명 창 + 제목 표시줄 + 프롬프트)
/// 내용은 Content 밑에 두고, 각 팝업 스크립트가 Open/Close 호출
/// 바깥 딤, 닫기 버튼, ESC(TryCloseTop) 누르면 OnCloseRequested
/// 열린 순서대로 스택에 쌓여서 ESC는 맨 위 팝업부터 닫음
/// </summary>
public class TerminalPopup : MonoBehaviour
{
    private static readonly List<TerminalPopup> _openStack = new();

    [SerializeField] private GameObject _root;
    [SerializeField] private GameObject _dim;
    [SerializeField] private GameObject _closeButton;

    [Header("Window")]
    [SerializeField] private RectTransform _window;
    [SerializeField] private RectTransform _content;
    [SerializeField] private TMP_Text _windowTitle;
    [SerializeField] private TypingText _prompt;

    public event Action OnCloseRequested;

    public bool IsOpen => _root.activeSelf;

    public RectTransform Window => _window;
    public RectTransform Content => _content;

    public static bool IsAnyOpen => _openStack.Count > 0;

    /// <summary>
    /// 맨 위 팝업 닫기 요청 (ESC용), 열린 팝업이 없으면 false
    /// </summary>
    public static bool TryCloseTop()
    {
        if (_openStack.Count == 0)
            return false;

        _openStack[_openStack.Count - 1].RequestClose();
        return true;
    }

    private void Awake()
    {
        _root.SetActive(false);

        PointerInput.GetOrAdd(_dim).OnClick += RequestClose;
        PointerInput.GetOrAdd(_closeButton).OnClick += RequestClose;
    }

    private void OnDestroy()
    {
        // 씬이 바뀌면서 열린 채로 파괴될 수 있음
        _openStack.Remove(this);
    }

    public void Open(string windowTitle, string prompt)
    {
        _windowTitle.text = windowTitle;
        _root.SetActive(true);
        SoundPlayer.Play(SoundPlayer.SELECT);
        _prompt.Play(prompt);

        _openStack.Remove(this);
        _openStack.Add(this);
    }

    public void Close()
    {
        _root.SetActive(false);
        _openStack.Remove(this);
    }

    private void RequestClose()
    {
        // 처리하는 쪽이 없으면 그냥 닫음
        if (OnCloseRequested == null)
        {
            Close();
            return;
        }

        OnCloseRequested.Invoke();
    }
}
