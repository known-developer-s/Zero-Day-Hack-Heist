using System;
using System.Text;
using System.Text.RegularExpressions;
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

    // [PROGRESS:78] 한 줄이면 진행바 (0%에서 78%까지 차고 100 미만이면 멈추고 빨갛게)
    private static readonly Regex PROGRESS_LINE = new(@"^\s*\[PROGRESS:(\d+(?:\.\d+)?)\]\s*$");
    private static readonly Regex RICH_TAG = new(@"<[^>]*>");
    private const int PROGRESS_CELLS = 20;
    private const float PROGRESS_SPEED = 60f;
    private const int PROGRESS_SOUND_STEP = 5;
    private const char PROGRESS_FILL = '■';
    private const char PROGRESS_EMPTY = '□';

    // 스토리 데이터 전용 태그 (진짜 색 이름 아님, 팔레트에서 가져옴)
    private const string TAG_RED_OPEN = "<red>";
    private const string TAG_RED_CLOSE = "</red>";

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

    // 진행바 줄 (목표 0 미만이면 일반 줄)
    private float _progressTarget = -1f;
    private float _progressValue;
    private int _lastProgressSound;
    private string _progressPrefix = string.Empty;
    private Color _progressColor;

    // 시작한 프레임의 확인 키는 무시 (메뉴에서 누른 키로 첫 줄이 넘어가는 것 막기)
    private int _startFrame;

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
        _startFrame = Time.frameCount;
        ShowLine(_lineIndex);
    }

    public void Advance()
    {
        if (!IsPlaying || Time.frameCount == _startFrame)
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

        if (_isTyping && _progressTarget >= 0f)
        {
            UpdateProgress();
            return;
        }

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

        var line = _entry.GetLine(index, _language);
        var match = PROGRESS_LINE.Match(line);
        if (match.Success)
        {
            StartProgress(index, float.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
            return;
        }

        _progressTarget = -1f;
        AppendLine(index, line);
        _printedText = _builder.ToString();

        var startChars = _totalChars;
        _body.text = _printedText;
        _body.maxVisibleCharacters = startChars;

        // 리치 텍스트 태그를 뺀 실제 글자 수 (메쉬 갱신 전이라도 맞게 직접 셈)
        _totalChars = RICH_TAG.Replace(_printedText, string.Empty).Length;

        _visibleChars = startChars;
        _lastSoundChar = startChars;
        _isTyping = true;
    }

    // 화자 색으로 감싸서 추가
    private void AppendLine(int index, string line)
    {
        var color = ColorUtility.ToHtmlStringRGB(ColorPalette.GetSpeakerColor(_entry.GetLineColor(index)));
        _builder.Append("<color=#").Append(color).Append('>');
        _builder.Append(ApplyTags(line));
        _builder.Append("</color>");
    }

    // <red> 같은 우리 태그를 팔레트 색으로 바꿈
    private static string ApplyTags(string line)
    {
        var red = ColorUtility.ToHtmlStringRGB(ColorPalette.StoryRed);
        return line.Replace(TAG_RED_OPEN, $"<color=#{red}>").Replace(TAG_RED_CLOSE, "</color>");
    }

    #region Progress

    private void StartProgress(int index, float target)
    {
        _progressTarget = Mathf.Clamp(target, 0f, 100f);
        _progressValue = 0f;
        _lastProgressSound = 0;
        _progressPrefix = _builder.ToString();
        _progressColor = ColorPalette.GetSpeakerColor(_entry.GetLineColor(index));
        _isTyping = true;
        RenderProgress();
    }

    private void UpdateProgress()
    {
        _progressValue += PROGRESS_SPEED * Time.unscaledDeltaTime;
        if (_progressValue >= _progressTarget)
        {
            FinishProgress();
            return;
        }

        var step = (int)_progressValue / PROGRESS_SOUND_STEP;
        if (step != _lastProgressSound)
        {
            _lastProgressSound = step;
            SoundPlayer.Play(SoundPlayer.TYPE);
        }
        RenderProgress();
    }

    // 목표까지 채우고 줄 확정 (100 미만이면 빨갛게 멈춤)
    private void FinishProgress()
    {
        _progressValue = _progressTarget;
        _builder.Append(GetProgressText());
        _printedText = _builder.ToString();
        _totalChars = RICH_TAG.Replace(_printedText, string.Empty).Length;
        _progressTarget = -1f;
        CompleteLine();
    }

    private void RenderProgress()
    {
        _body.text = _progressPrefix + GetProgressText();
        _body.maxVisibleCharacters = int.MaxValue;
    }

    private string GetProgressText()
    {
        var isStopped = _progressValue >= _progressTarget && _progressTarget < 100f;
        var color = ColorUtility.ToHtmlStringRGB(isStopped ? ColorPalette.StoryRed : _progressColor);
        var filled = Mathf.RoundToInt(PROGRESS_CELLS * _progressValue / 100f);

        var bar = new StringBuilder(PROGRESS_CELLS + 16);
        bar.Append("<color=#").Append(color).Append('>');
        bar.Append(PROGRESS_FILL, filled);
        bar.Append(PROGRESS_EMPTY, PROGRESS_CELLS - filled);
        bar.Append(' ').Append(Mathf.FloorToInt(_progressValue)).Append("%</color>");
        return bar.ToString();
    }

    #endregion

    private void CompleteLine()
    {
        if (_progressTarget >= 0f)
        {
            FinishProgress();
            return;
        }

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
