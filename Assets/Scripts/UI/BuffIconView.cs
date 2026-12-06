using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상태이상 아이콘 한 칸 (아이콘 없으면 이름 첫 글자, 색은 이로운/해로운)
/// </summary>
public class BuffIconView : MonoBehaviour
{
    [SerializeField] private Image _background;
    [SerializeField] private Outline _frame;
    [SerializeField] private TMP_Text _letter;
    [SerializeField] private TMP_Text _stack;

    [SerializeField] private Color _positiveColor = new(0.4f, 0.9f, 0.55f, 1f);
    [SerializeField] private Color _negativeColor = new(1f, 0.4f, 0.35f, 1f);
    [SerializeField] private Color _neutralColor = new(0.75f, 0.8f, 0.78f, 1f);

    public void Bind(BuffModel buff)
    {
        var color = GetColor(buff.Data.type);
        var name = buff.Data.GetName();

        _frame.effectColor = color;
        _letter.color = color;
        _letter.text = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1);
        _stack.text = buff.Stack > 1 ? buff.Stack.ToString() : string.Empty;
        _background.color = new Color(color.r * 0.15f, color.g * 0.15f, color.b * 0.15f, 1f);
    }

    public Color GetColor(BuffType type)
    {
        return type switch
        {
            BuffType.Positive => _positiveColor,
            BuffType.Negative => _negativeColor,
            _ => _neutralColor,
        };
    }
}
