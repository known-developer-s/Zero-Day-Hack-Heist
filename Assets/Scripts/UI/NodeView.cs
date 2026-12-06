using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 노드 (내 프로그램, 적), 대상 고를 때 클릭
/// </summary>
public class NodeView : MonoBehaviour
{
    private const string HIDDEN = "?";

    public enum MARK
    {
        NORMAL,
        TARGETABLE,
        TARGETED,
        FOCUSED,
    }

    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _sub;
    [SerializeField] private Outline _frame;
    [SerializeField] private Button _button;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private Image _fill;
    [Tooltip("남은 체력만큼 아래부터 채움")]
    [SerializeField] private Image _hpFill;

    [Header("Buff")]
    [Tooltip("네모 위 작은 상태이상 아이콘 (첫 번째만, 더 있으면 +N)")]
    [SerializeField] private BuffIconView _buffIcon;
    [SerializeField] private TMP_Text _buffMore;

    [Header("Color")]
    [SerializeField] private Color _normalColor = new(0.29f, 0.247f, 0.271f, 1f);
    [SerializeField] private Color _targetableColor = new(0.71f, 0.682f, 0.643f, 1f);
    [SerializeField] private Color _targetedColor = new(0.91f, 1f, 0.227f, 1f);
    [SerializeField] private Color _hitColor = new(0.55f, 0.08f, 0.06f, 1f);

    public event Action OnClick;

    public RectTransform Rect => (RectTransform)transform;
    public ProgramModel Program => _program;

    private ProgramModel _program;
    private string _displayName;
    private bool _isHidden;
    private Color _fillColor;
    private Color _hpColor;

    private void Awake()
    {
        _button.onClick.AddListener(() => OnClick?.Invoke());
        _fillColor = _fill.color;
        _hpColor = _hpFill.color;
    }

    public void Bind(ProgramModel program, string displayName)
    {
        _program = program;
        _displayName = displayName;
        _name.text = displayName;
        _sub.text = string.Empty;
        SetMark(MARK.NORMAL);
        RefreshBuffs();
        RefreshHp();
    }

    public void RefreshHp()
    {
        if (_program == null || _program.MaxIntegrity <= 0)
        {
            _hpFill.fillAmount = 0f;
            return;
        }

        _hpFill.fillAmount = Mathf.Clamp01((float)_program.CurrentIntegrity / _program.MaxIntegrity);
    }

    public void RefreshBuffs()
    {
        var count = _program != null ? _program.Buffs.Count : 0;

        _buffIcon.gameObject.SetActive(count > 0);
        if (count > 0)
            _buffIcon.Bind(_program.Buffs[0]);

        _buffMore.gameObject.SetActive(count > 1);
        _buffMore.text = $"+{count - 1}";
    }

    /// <summary>
    /// 적 레이어 공개 전에는 ?
    /// </summary>
    public void SetHidden(bool isHidden)
    {
        _isHidden = isHidden;
        _name.text = isHidden ? HIDDEN : _displayName;
    }

    /// <summary>
    /// 맞았을 때 이름 깨짐 (null이면 원래대로)
    /// </summary>
    public void SetGlitch(string text)
    {
        _name.text = text ?? (_isHidden ? HIDDEN : _displayName);
    }

    public void Flash(bool isOn)
    {
        _fill.color = isOn ? _hitColor : _fillColor;
        _hpFill.color = isOn ? _hitColor : _hpColor;
    }

    public void SetSub(string text)
    {
        _sub.text = text;
    }

    public void SetMark(MARK mark)
    {
        _frame.effectColor = mark switch
        {
            MARK.TARGETABLE => _targetableColor,
            MARK.TARGETED or MARK.FOCUSED => _targetedColor,
            _ => _normalColor
        };
        _frame.effectDistance = mark == MARK.NORMAL ? new Vector2(1f, -1f) : new Vector2(3f, -3f);
    }

    public void SetDead(bool isDead)
    {
        _group.alpha = isDead ? 0.25f : 1f;
    }
}
