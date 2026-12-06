using TMPro;
using UnityEngine;

/// <summary>
/// 판정 한쪽 (이름, 공격/회피, 주사위 두 개, 합, 목표)
/// </summary>
public class DiceSideView : MonoBehaviour
{
    private const string UNKNOWN = "?";
    private const string SKIP = "-";

    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _role;
    [SerializeField] private TMP_Text _dieA;
    [SerializeField] private TMP_Text _dieB;
    [SerializeField] private TMP_Text _sum;
    [SerializeField] private TMP_Text _target;
    [SerializeField] private GameObject _boxA;
    [SerializeField] private GameObject _boxB;

    public void Setup(string name, string role, string target, Color color)
    {
        _name.text = name;
        _name.color = color;
        _role.text = role;
        _target.text = target;
        _dieA.text = _dieB.text = UNKNOWN;
        _sum.text = string.Empty;
        _boxA.SetActive(true);
        _boxB.SetActive(true);
    }

    /// <summary>
    /// 서포트 대상 쪽 (이름만)
    /// </summary>
    public void SetNameOnly()
    {
        _role.text = string.Empty;
        _target.text = string.Empty;
        _sum.text = string.Empty;
        _boxA.SetActive(false);
        _boxB.SetActive(false);
    }

    /// <summary>
    /// 펌블로 행동 불가라 회피 못 함
    /// </summary>
    public void SetStunned(string stunText)
    {
        SetSkipped();
        _target.text = stunText;
    }

    public void SetFaces(int a, int b)
    {
        _dieA.text = a.ToString();
        _dieB.text = b.ToString();
    }

    public void SetResult(int a, int b, Color color)
    {
        SetFaces(a, b);
        _sum.text = $"= {a + b}";
        _dieA.color = _dieB.color = _sum.color = color;
    }

    public void ResetColor(Color color)
    {
        _dieA.color = _dieB.color = _sum.color = color;
    }

    /// <summary>
    /// 굴릴 필요 없을 때 (공격 실패라 회피 안 함)
    /// </summary>
    public void SetSkipped()
    {
        _dieA.text = _dieB.text = SKIP;
        _sum.text = string.Empty;
    }
}
