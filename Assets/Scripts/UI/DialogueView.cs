using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 대사 창 (타자기 효과)
/// 확인 키, 클릭: 출력 중이면 전부 표시, 다 나왔으면 다음 줄
/// </summary>
public class DialogueView : MonoBehaviour, IStoryView
{
    private const string SYSTEM_SPEAKER = "SYSTEM";

    [Header("Root")]
    [SerializeField] private GameObject _root;

    [Header("Text")]
    [SerializeField] private TMP_Text _speaker;
    [SerializeField] private TMP_Text _body;

    [Header("Typing")]
    [SerializeField] private float _charsPerSecond = 40f;

    public bool IsPlaying => _entry != null;

    private DialogueEntry _entry;
    private LANGUAGE _language;
    private Action _onFinished;

    private int _lineIndex;
    private int _totalChars;
    private float _visibleChars;
    private bool _isTyping;

    // 대사 넘기기 키 (재생 중에만 켜짐)
    private InputAction _advanceAction;

    private void Awake()
    {
        PointerInput.GetOrAdd(_root).OnClick += Advance;
        _root.SetActive(false);

        _advanceAction = new InputAction("DialogueAdvance", InputActionType.Button);
        _advanceAction.AddBinding("<Keyboard>/space");
        _advanceAction.AddBinding("<Keyboard>/enter");
        _advanceAction.AddBinding("<Keyboard>/numpadEnter");
        _advanceAction.performed += OnAdvancePerformed;
    }

    private void OnDestroy()
    {
        _advanceAction.performed -= OnAdvancePerformed;
        _advanceAction.Dispose();
    }

    private void OnAdvancePerformed(InputAction.CallbackContext ctx)
    {
        Advance();
    }

    public void Play(DialogueEntry entry, Action onFinished)
    {
        _entry = entry;
        _language = SettingManager.Instance.Language;
        _onFinished = onFinished;
        _lineIndex = 0;

        _speaker.text = string.IsNullOrEmpty(entry.Nickname) ? SYSTEM_SPEAKER : entry.Nickname;
        _speaker.color = ColorPalette.GetSpeakerColor(entry.Color);

        _root.SetActive(true);
        _advanceAction.Enable();
        ShowLine(_lineIndex);
    }

    public void Advance()
    {
        if (!IsPlaying)
            return;

        // 출력 중이면 이번 줄을 바로 끝까지 표시
        if (_isTyping)
        {
            CompleteLine();
            return;
        }

        _lineIndex++;
        if (_lineIndex < _entry.LineCount)
        {
            ShowLine(_lineIndex);
            return;
        }

        Finish();
    }

    private void Update()
    {
        if (!_isTyping)
            return;

        // timeScale 무시
        _visibleChars += _charsPerSecond * Time.unscaledDeltaTime;

        var count = (int)_visibleChars;
        if (count >= _totalChars)
        {
            CompleteLine();
            return;
        }

        _body.maxVisibleCharacters = count;
    }

    private void ShowLine(int index)
    {
        _body.text = _entry.GetLine(index, _language);
        _body.maxVisibleCharacters = 0;

        // 리치 텍스트 태그를 뺀 실제 글자 수
        _body.ForceMeshUpdate();
        _totalChars = _body.textInfo.characterCount;

        _visibleChars = 0f;
        _isTyping = _totalChars > 0;
    }

    private void CompleteLine()
    {
        _body.maxVisibleCharacters = _totalChars;
        _isTyping = false;
    }

    private void Finish()
    {
        _root.SetActive(false);
        _advanceAction.Disable();

        // 콜백에서 바로 다음 Play 할 수 있게 먼저 정리
        var onFinished = _onFinished;
        _entry = null;
        _onFinished = null;

        onFinished?.Invoke();
    }
}
