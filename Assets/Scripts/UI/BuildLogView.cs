using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// 콘솔 로그 (빌드 씬, 런 씬)
/// 새 줄은 타이핑하면서 아래에 추가, 오래된 줄은 위로 밀려서 사라짐
/// </summary>
public class BuildLogView : MonoBehaviour
{
    private const int MAX_LINES = 4;

    [SerializeField] private TMP_Text _text;
    [SerializeField] private float _charsPerSecond = 80f;

    private readonly string[] _lines = new string[MAX_LINES];
    private readonly StringBuilder _builder = new();

    private int _lineCount;
    private int _totalChars;
    private float _visibleChars;
    private bool _isTyping;

    public void Clear()
    {
        _lineCount = 0;
        _isTyping = false;
        _text.text = string.Empty;
    }

    public void AddLine(string line)
    {
        // 꽉 차면 맨 위 줄 버림
        if (_lineCount == MAX_LINES)
        {
            for (int i = 1; i < MAX_LINES; i++)
                _lines[i - 1] = _lines[i];

            _lineCount--;
        }

        _lines[_lineCount] = line;
        _lineCount++;

        // 이전 줄들은 바로 보이고 새 줄만 타이핑
        _builder.Clear();
        for (int i = 0; i < _lineCount - 1; i++)
            _builder.Append(_lines[i]).Append('\n');

        _text.text = _builder.ToString();
        _text.ForceMeshUpdate();
        var startChars = _text.textInfo.characterCount;

        _builder.Append(line);
        _text.text = _builder.ToString();
        _text.ForceMeshUpdate();

        _totalChars = _text.textInfo.characterCount;
        _visibleChars = startChars;
        _text.maxVisibleCharacters = startChars;
        _isTyping = true;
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
