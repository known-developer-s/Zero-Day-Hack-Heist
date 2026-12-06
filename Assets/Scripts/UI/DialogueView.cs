using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 대사 창 (타자기 효과)
/// 확인 키, 클릭: 출력 중이면 전부 표시, 다 나왔으면 다음 줄
/// 줄이 다 나오면 다음 줄에 계속 안내 표시
/// 재생 중에는 뒤에 딤을 깔아서 다른 조작을 막음
/// </summary>
public class DialogueView : MonoBehaviour, IStoryView
{
    // 닉네임 줄 아래에 대사
    private const string NICKNAME_FORMAT = "<color=#{0}>{1}</color>\n{2}";
    private const string _LOG_CONTINUE = "log_continue";

    // 몇 글자마다 타자음 (로그 창과 같음)
    private const int TYPE_SOUND_INTERVAL = 2;

    [Header("Root")]
    [SerializeField] private GameObject _root;
    [SerializeField] private GameObject _dim;

    [Header("Panel")]
    [SerializeField] private Image _background;
    [SerializeField] private Outline _outline;

    [Header("Text")]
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
    private int _lastSoundChar;
    private bool _isTyping;
    private string _lineText = string.Empty;

    // 대사 넘기기 키 (재생 중에만 켜짐)
    private InputAction _advanceAction;

    private void Awake()
    {
        PointerInput.GetOrAdd(_root).OnClick += Advance;
        PointerInput.GetOrAdd(_dim).OnClick += Advance;
        SetVisible(false);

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


        SetVisible(true);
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
            UpdateTyping();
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

    private void ShowLine(int index)
    {
        // 줄마다 화자가 바뀔 수 있음
        var nickname = PlayerProfile.ResolveSpeaker(_entry.GetLineNickname(index));
        var speaker = _entry.GetLineColor(index);
        var color = ColorPalette.GetSpeakerColor(speaker);
        SetPanelColor(speaker);

        // 닉네임은 화자 색으로 윗줄, 대사는 아랫줄
        var line = _entry.GetLine(index, _language);
        var hasNickname = !string.IsNullOrEmpty(nickname);
        _lineText = hasNickname ? string.Format(NICKNAME_FORMAT, ColorUtility.ToHtmlStringRGB(color), nickname, line) : line;
        _body.color = hasNickname ? ColorPalette.DefaultText : color;
        _body.text = _lineText;

        // 리치 텍스트 태그를 뺀 실제 글자 수
        _body.ForceMeshUpdate();
        _totalChars = _body.textInfo.characterCount;

        // 닉네임 줄은 바로 보이고 대사만 타자
        _visibleChars = hasNickname ? nickname.Length + 1 : 0f;
        _body.maxVisibleCharacters = (int)_visibleChars;
        _lastSoundChar = (int)_visibleChars;
        _isTyping = true;
    }

    private void CompleteLine()
    {
        _isTyping = false;

        // 다 나온 줄 + 다음 줄에 계속 안내
        var hintColor = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        _body.text = $"{_lineText}\n<color=#{hintColor}>{UIText.Get(_LOG_CONTINUE)}</color>";
        _body.maxVisibleCharacters = int.MaxValue;
    }

    // 배경은 팔레트, 테두리는 화자 색
    private void SetPanelColor(SpeakerColor speaker)
    {
        if (_background != null)
            _background.color = ColorPalette.StoryBackground;

        if (_outline != null)
            _outline.effectColor = ColorPalette.GetSpeakerOutlineColor(speaker);
    }

    private void SetVisible(bool isVisible)
    {
        _root.SetActive(isVisible);
        _dim.SetActive(isVisible);
    }

    private void Finish()
    {
        SetVisible(false);
        _advanceAction.Disable();

        // 콜백에서 바로 다음 Play 할 수 있게 먼저 정리
        var onFinished = _onFinished;
        _entry = null;
        _onFinished = null;

        onFinished?.Invoke();
    }
}
