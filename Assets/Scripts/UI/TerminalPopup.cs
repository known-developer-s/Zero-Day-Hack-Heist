using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 공용 터미널 팝업 (딤 + 불투명 창 + 제목 표시줄 + 프롬프트)
/// 내용은 Content 밑에 두고, 각 팝업 스크립트가 Open/Close 호출
/// 바깥 딤이나 닫기 버튼 누르면 OnCloseRequested
/// </summary>
public class TerminalPopup : MonoBehaviour
{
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

    private void Awake()
    {
        _root.SetActive(false);

        PointerInput.GetOrAdd(_dim).OnClick += RequestClose;
        PointerInput.GetOrAdd(_closeButton).OnClick += RequestClose;
    }

    public void Open(string windowTitle, string prompt)
    {
        _windowTitle.text = windowTitle;
        _root.SetActive(true);
        _prompt.Play(prompt);
    }

    public void Close()
    {
        _root.SetActive(false);
    }

    private void RequestClose()
    {
        OnCloseRequested?.Invoke();
    }
}
