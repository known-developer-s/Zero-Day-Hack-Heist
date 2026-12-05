using TMPro;
using UnityEngine;

/// <summary>
/// 터미널 프롬프트처럼 한 글자씩 출력
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class TypingText : MonoBehaviour
{
    [SerializeField] private float _charsPerSecond = 40f;

    private TMP_Text _text;
    private int _totalChars;
    private float _visibleChars;
    private bool _isTyping;

    private void Awake()
    {
        _text = GetComponent<TMP_Text>();
    }

    public void Play(string text)
    {
        _text.text = text;
        _text.maxVisibleCharacters = 0;
        _text.ForceMeshUpdate();

        _totalChars = _text.textInfo.characterCount;
        _visibleChars = 0f;
        _isTyping = _totalChars > 0;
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
            _text.maxVisibleCharacters = _totalChars;
            _isTyping = false;
            return;
        }

        _text.maxVisibleCharacters = count;
    }
}
