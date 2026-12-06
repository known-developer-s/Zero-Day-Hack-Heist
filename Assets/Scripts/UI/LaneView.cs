using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 레이어 한 줄 (번호, 선, 설명)
/// </summary>
public class LaneView : MonoBehaviour
{
    [SerializeField] private Image _background;
    [SerializeField] private TMP_Text _number;
    [SerializeField] private Image _line;
    [SerializeField] private TMP_Text _info;
    [SerializeField] private Button _button;

    public event Action OnClick;
    public event Action OnHover;

    public RectTransform Rect => (RectTransform)transform;

    private void Awake()
    {
        _button.onClick.AddListener(() => OnClick?.Invoke());
        PointerInput.GetOrAdd(gameObject).OnEnter += () => OnHover?.Invoke();
    }

    /// <summary>
    /// 최대 레이어에 맞춰 판을 나눠 씀
    /// </summary>
    public void SetLayout(float centerY, float height)
    {
        Rect.anchoredPosition = new Vector2(Rect.anchoredPosition.x, centerY);
        Rect.sizeDelta = new Vector2(Rect.sizeDelta.x, height);
    }

    public void Set(string number, string info, Color numberColor, Color lineColor, Color background)
    {
        _number.text = number;
        _number.color = numberColor;
        _info.text = info;
        _info.color = lineColor;
        _line.color = lineColor;
        _background.color = background;
    }
}
