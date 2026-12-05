using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 전체 화면 로그 창
/// 확인 키, 클릭: 출력 중이면 이번 줄 바로 표시, 다 나왔으면 다음 줄 (마지막 줄이면 닫기)
/// 출력한 줄은 지우지 않고 아래로 쌓음
/// </summary>
public class LogView : MonoBehaviour, IStoryView
{
    [Header("Root")]
    [SerializeField] private GameObject _root;

    [Header("Text")]
    [SerializeField] private TMP_Text _body;

    [Tooltip("입력 기다릴 때 켜지는 안내 (없어도 됨)")]
    [SerializeField] private GameObject _continueHint;

    [Header("Typing")]
    [SerializeField] private float _charsPerSecond = 60f;

    public bool IsPlaying => _entry != null;

    private readonly StringBuilder _builder = new();

    private DialogueEntry _entry;
    private LANGUAGE _language;
    private Action _onFinished;

    private int _lineIndex;
    private int _totalChars;
    private float _visibleChars;
    private bool _isTyping;

    // 넘기기 키 (재생 중에만 켜짐)
    private InputAction _advanceAction;

    private void Awake()
    {
        PointerInput.GetOrAdd(_root).OnClick += Advance;
        _root.SetActive(false);

        _advanceAction = new InputAction("LogAdvance", InputActionType.Button);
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
        _totalChars = 0;
        _builder.Clear();

        _body.text = string.Empty;
        _body.color = ColorPalette.GetSpeakerColor(entry.Color);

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
        if (index > 0)
            _builder.Append('\n');

        _builder.Append(_entry.GetLine(index, _language));

        var startChars = _totalChars;
        _body.text = _builder.ToString();
        _body.maxVisibleCharacters = startChars;

        // 리치 텍스트 태그를 뺀 실제 글자 수
        _body.ForceMeshUpdate();
        _totalChars = _body.textInfo.characterCount;

        _visibleChars = startChars;
        _isTyping = true;
        SetHint(false);
    }

    private void CompleteLine()
    {
        _body.maxVisibleCharacters = _totalChars;
        _isTyping = false;
        SetHint(true);
    }

    private void SetHint(bool isOn)
    {
        if (_continueHint != null)
            _continueHint.SetActive(isOn);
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
