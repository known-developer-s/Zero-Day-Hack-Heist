using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 클럭 칸 표시 (쓸 칸, 남은 칸, 초과 칸)
/// </summary>
public class ClockMeterView : MonoBehaviour
{
    [SerializeField] private Image[] _pips;
    [SerializeField] private TMP_Text _value;

    [Header("Color")]
    [SerializeField] private Color _usedColor = new(0.91f, 1f, 0.227f, 1f);
    [SerializeField] private Color _freeColor = new(0.29f, 0.247f, 0.271f, 1f);
    [SerializeField] private Color _overColor = new(0.878f, 0.353f, 0.275f, 1f);

    [Tooltip("넘쳤을 때 숫자 색")]
    [SerializeField] private Color _textColor = new(0.925f, 0.902f, 0.863f, 1f);

    /// <param name="capacity">이번 라운드 클럭</param>
    /// <param name="used">고른 모듈 코스트 합</param>
    public void Set(int capacity, int used)
    {
        var shown = Mathf.Max(capacity, used);

        for (int i = 0, iMax = _pips.Length; i < iMax; i++)
        {
            var pip = _pips[i];
            pip.gameObject.SetActive(i < shown);

            if (i >= capacity)
                pip.color = _overColor;
            else if (i < used)
                pip.color = _usedColor;
            else
                pip.color = _freeColor;
        }

        var isOver = used > capacity;
        _value.text = $"{used} / {capacity}";
        _value.color = isOver ? _overColor : _textColor;
    }
}
