using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 튜토리얼 말풍선
/// 입력을 막지 않고 앵커 위치에 띄움
/// </summary>
public class HintView : MonoBehaviour
{
    private const string NICKNAME_FORMAT = "{0}: {1}";

    // 몇 글자마다 타자음 (다른 창과 같음)
    private const int TYPE_SOUND_INTERVAL = 2;

    // 글자 위아래 여백
    private const float BUBBLE_PADDING = 20f;

    [SerializeField] private RectTransform _bubble;
    [SerializeField] private Image _background;
    [SerializeField] private Outline _outline;
    [SerializeField] private TMP_Text _text;

    [Header("Typing")]
    [SerializeField] private float _charsPerSecond = 40f;

    [Header("Bob")]
    [SerializeField] private float _bobHeight = 4f;
    [SerializeField] private float _bobSpeed = 3f;

    private RectTransform _anchor;
    private Vector3 _basePosition;

    private int _totalChars;
    private float _visibleChars;
    private int _lastSoundChar;
    private bool _isTyping;

    private void Awake()
    {
        Hide();
    }

    public void Show(string nickname, string line, SpeakerColor speaker, RectTransform anchor)
    {
        _anchor = anchor;
        _bubble.gameObject.SetActive(true);

        // 대사 창과 같은 배경, 테두리는 화자 색
        _background.color = ColorPalette.StoryBackground;
        _outline.effectColor = ColorPalette.GetSpeakerOutlineColor(speaker);
        _text.color = ColorPalette.GetSpeakerColor(speaker);
        _text.text = string.IsNullOrEmpty(nickname) ? line : string.Format(NICKNAME_FORMAT, nickname, line);
        _text.maxVisibleCharacters = 0;

        // 리치 텍스트 태그를 뺀 실제 글자 수
        _text.ForceMeshUpdate();
        _totalChars = _text.textInfo.characterCount;

        // 줄 수에 맞춰 말풍선 높이
        _bubble.sizeDelta = new Vector2(_bubble.sizeDelta.x, _text.preferredHeight + BUBBLE_PADDING);

        _visibleChars = 0f;
        _lastSoundChar = 0;
        _isTyping = true;

        UpdatePosition();
    }

    public void Hide()
    {
        _anchor = null;
        _isTyping = false;
        _bubble.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (_anchor == null)
            return;

        if (_isTyping)
            UpdateTyping();

        UpdatePosition();
    }

    private void UpdateTyping()
    {
        _visibleChars += _charsPerSecond * Time.unscaledDeltaTime;

        var count = (int)_visibleChars;
        if (count >= _totalChars)
        {
            _isTyping = false;
            _text.maxVisibleCharacters = int.MaxValue;
            return;
        }

        _text.maxVisibleCharacters = count;

        if (count - _lastSoundChar >= TYPE_SOUND_INTERVAL)
        {
            _lastSoundChar = count;
            SoundPlayer.Play(SoundPlayer.TYPE);
        }
    }

    // 앵커 따라가면서 위아래로 살짝 흔들림
    private void UpdatePosition()
    {
        _basePosition = _anchor.position;
        _bubble.position = _basePosition;
        _bubble.anchoredPosition += Vector2.up * (Mathf.Sin(Time.unscaledTime * _bobSpeed) * _bobHeight);
    }
}
