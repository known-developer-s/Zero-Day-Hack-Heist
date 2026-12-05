using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 전체 화면 로그 창
/// 확인 키, 클릭: 출력 중이면 이번 줄 바로 표시, 다 나왔으면 다음 줄 (마지막 줄이면 닫기)
/// 출력한 줄은 지우지 않고 아래로 쌓음
/// 줄이 다 나오면 끝에 커서가 깜빡이고 다음 줄에 계속 안내 표시
/// </summary>
public class LogView : MonoBehaviour, IStoryView
{
    private const string _LOG_CONTINUE = "log_continue";
    private const string CURSOR = "_";
    private const float CURSOR_BLINK = 0.5f;

    // 몇 글자마다 타자음 (매 글자는 너무 빽빽함)
    private const int TYPE_SOUND_INTERVAL = 2;

    [Header("Root")]
    [SerializeField] private GameObject _root;

    [Header("Text")]
    [SerializeField] private TMP_Text _body;

    [Tooltip("예전 안내 오브젝트 (이제 글자로 표시해서 안 씀, 연결돼 있으면 꺼둠)")]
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
    private int _lastSoundChar;
    private bool _isTyping;

    private float _blinkTimer;
    private bool _isCursorOn;

    // 출력이 끝난 줄까지의 본문 (커서/안내 붙이기 전)
    private string _printedText = string.Empty;

    // 넘기기 키 (재생 중에만 켜짐)
    private InputAction _advanceAction;

    private void Awake()
    {
        PointerInput.GetOrAdd(_root).OnClick += Advance;
        _root.SetActive(false);

        if (_continueHint != null)
            _continueHint.SetActive(false);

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

        // 색은 줄마다 태그로 넣음
        _body.text = string.Empty;
        _body.color = Color.white;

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
        if (!IsPlaying)
            return;

        if (_isTyping)
        {
            UpdateTyping();
            return;
        }

        UpdateCursor();
    }

    private void UpdateTyping()
    {
        // timeScale 무시
        _visibleChars += _charsPerSecond * Time.unscaledDeltaTime;

        var count = (int)_visibleChars;
        if (count >= _totalChars)
        {
            CompleteLine();
            return;
        }

        _body.maxVisibleCharacters = count;

        if (count - _lastSoundChar >= TYPE_SOUND_INTERVAL)
        {
            _lastSoundChar = count;
            SoundPlayer.Play(SoundPlayer.TYPE);
        }
    }

    private void UpdateCursor()
    {
        _blinkTimer -= Time.unscaledDeltaTime;
        if (_blinkTimer > 0f)
            return;

        _blinkTimer = CURSOR_BLINK;
        _isCursorOn = !_isCursorOn;
        RefreshWaitingText();
    }

    private void ShowLine(int index)
    {
        if (index > 0)
            _builder.Append('\n');

        AppendLine(index);
        _printedText = _builder.ToString();

        var startChars = _totalChars;
        _body.text = _printedText;
        _body.maxVisibleCharacters = startChars;

        // 리치 텍스트 태그를 뺀 실제 글자 수
        _body.ForceMeshUpdate();
        _totalChars = _body.textInfo.characterCount;

        _visibleChars = startChars;
        _lastSoundChar = startChars;
        _isTyping = true;
    }

    // 화자 색으로 감싸서 추가
    private void AppendLine(int index)
    {
        var color = ColorUtility.ToHtmlStringRGB(ColorPalette.GetSpeakerColor(_entry.GetLineColor(index)));
        _builder.Append("<color=#").Append(color).Append('>');
        _builder.Append(_entry.GetLine(index, _language));
        _builder.Append("</color>");
    }

    private void CompleteLine()
    {
        _isTyping = false;
        _isCursorOn = true;
        _blinkTimer = CURSOR_BLINK;

        RefreshWaitingText();
    }

    // 다 나온 본문 + 깜빡이는 커서 + 다음 줄에 계속 안내
    private void RefreshWaitingText()
    {
        var hintColor = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        var cursor = _isCursorOn ? CURSOR : " ";

        _body.text = $"{_printedText}{cursor}\n<color=#{hintColor}>{UIText.Get(_LOG_CONTINUE)}</color>";
        _body.maxVisibleCharacters = int.MaxValue;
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
