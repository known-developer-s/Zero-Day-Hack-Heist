using TMPro;
using UnityEngine;

/// <summary>
/// 행동 순서 한 줄 (이름, 주사위 두 개, 합)
/// </summary>
public class DiceRowView : MonoBehaviour
{
    private const string UNKNOWN = "?";
    private const string TIE = "=";

    [SerializeField] private TMP_Text _order;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _dieA;
    [SerializeField] private TMP_Text _dieB;
    [SerializeField] private TMP_Text _sum;
    [SerializeField] private UnityEngine.UI.Outline _frameA;
    [SerializeField] private UnityEngine.UI.Outline _frameB;

    public void Set(string name, Color color)
    {
        _name.text = name;
        _name.color = color;
        _frameA.effectColor = color;
        _frameB.effectColor = color;
        _order.text = string.Empty;
        _dieA.text = _dieB.text = UNKNOWN;
        _sum.text = string.Empty;
    }

    public void SetFaces(int a, int b)
    {
        _dieA.text = a.ToString();
        _dieB.text = b.ToString();
    }

    public void SetResult(int order, int a, int b, bool isTie)
    {
        SetFaces(a, b);
        _order.text = isTie ? TIE : $"{order}.";
        _sum.text = $"= {a + b}";
    }
}
