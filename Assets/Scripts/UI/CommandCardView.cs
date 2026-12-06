using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 모듈 카드 내용 (두 줄)
/// 윗줄: 종류 | 이름 | 클럭 칸 | 사거리
/// 아랫줄: 피해 | 효과 (기본값이 아닌 침투, 크리, 쿨타임만)
/// </summary>
public class CommandCardView : MonoBehaviour, IBindable<CommandData>
{
    private const string _ATTACK = "module_attack";
    private const string _SUPPORT = "module_support";
    private const string _RANGE = "range";
    private const string _DAMAGE = "module_damage";
    private const string _PEN = "module_pen";
    private const string _CRIT = "module_crit";
    private const string _COOLDOWN = "module_cooldown";
    private const string SEPARATOR = " | ";
    private const float DEFAULT_CRIT = 1.5f;

    [SerializeField] private RectTransform _rect;

    [Header("Head")]
    [SerializeField] private TMP_Text _kind;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _clockDots;
    [SerializeField] private TMP_Text _range;

    [Header("Detail")]
    [SerializeField] private TMP_Text _detail;

    [Header("Color")]
    [SerializeField] private Color _nameColor = new(0.93f, 0.9f, 0.86f, 1f);
    [SerializeField] private Color _nameHighlight = new(0.91f, 1f, 0.23f, 1f);

    private readonly List<string> _parts = new();
    private bool _isCompact;

    public void Bind(CommandData data)
    {
        if (data == null)
        {
            Debug.LogError("Tried to bind but data is null");
            return;
        }

        var isAttack = data.type == CommandType.Attack;
        _kind.text = UIText.Get(isAttack ? _ATTACK : _SUPPORT);
        _kind.color = ColorPalette.GetModuleTypeColor(data.type);

        _name.text = data.GetName();
        _name.color = _nameColor;
        _clockDots.text = data.GetClockDots();
        _range.text = isAttack ? $"{UIText.Get(_RANGE)} {data.GetRange()}" : string.Empty;

        _detail.text = BuildDetail(data, isAttack);
        _detail.gameObject.SetActive(!_isCompact && !string.IsNullOrEmpty(_detail.text));

        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
    }

    private string BuildDetail(CommandData data, bool isAttack)
    {
        _parts.Clear();

        if (isAttack)
        {
            _parts.Add($"{UIText.Get(_DAMAGE)} {data.payload}");
            if (data.penModifier != 0)
                _parts.Add($"{UIText.Get(_PEN)} {data.penModifier:+0;-0}");
            if (data.criticalMultiplier > 0f && !Mathf.Approximately(data.criticalMultiplier, DEFAULT_CRIT))
                _parts.Add($"{UIText.Get(_CRIT)} x{data.criticalMultiplier}");
        }

        if (data.GetDesc() is { } effects)
        {
            for (int i = 0, iMax = effects.Length; i < iMax; i++)
            {
                if (!string.IsNullOrWhiteSpace(effects[i]))
                    _parts.Add(effects[i].Trim());
            }
        }

        if (!isAttack && data.GetCooldown() > 1)
            _parts.Add($"{UIText.Get(_COOLDOWN)} {data.GetCooldown()}");

        return string.Join(SEPARATOR, _parts);
    }

    /// <summary>
    /// 접힌 상태: 윗줄만 (런 씬 왼쪽 패널)
    /// </summary>
    public void SetCompact(bool isCompact)
    {
        _isCompact = isCompact;
        _detail.gameObject.SetActive(!isCompact && !string.IsNullOrEmpty(_detail.text));
        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
    }

    /// <summary>
    /// 이름 강조 (고른 모듈, 언인스톨에서 판매 고른 줄)
    /// </summary>
    public void SetNameHighlight(bool isHighlighted)
    {
        _name.color = isHighlighted ? _nameHighlight : _nameColor;
    }

    public float GetPreferredHeight()
    {
        return LayoutUtility.GetPreferredHeight(_rect);
    }

    public void SetState(bool isSelected, bool isFocused)
    {
        // 사용 안 함
        throw new System.NotImplementedException();
    }
}
