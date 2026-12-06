using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 모듈 카드 (공격, 서포트)
/// </summary>
public class BattleCardView : MonoBehaviour
{
    private const float DISABLED_ALPHA = 0.35f;

    [SerializeField] private Button _button;
    [SerializeField] private Image _typeBar;
    [SerializeField] private Outline _outline;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _big;
    [SerializeField] private TMP_Text _sub;
    [SerializeField] private TMP_Text _dots;

    [Header("Outline")]
    [SerializeField] private Color _idleColor = new(0.17f, 0.29f, 0.22f, 1f);
    [SerializeField] private Color _focusColor = new(0.75f, 0.95f, 0.8f, 1f);
    [SerializeField] private Color _selectColor = new(1f, 0.8f, 0.3f, 1f);

    public event Action OnClick;
    public event Action OnHover;

    public CommandModel Command => _command;
    private CommandModel _command;

    private void Awake()
    {
        _button.onClick.AddListener(() => OnClick?.Invoke());
        PointerInput.GetOrAdd(gameObject).OnEnter += () => OnHover?.Invoke();
    }

    public void Bind(CommandModel command, string big)
    {
        _command = command;
        _name.text = command.Data.GetName();
        _big.text = big;
        _dots.text = command.Data.GetClockDots();

        var color = ColorPalette.GetModuleTypeColor(command.Data.type);
        _typeBar.color = color;
        _big.color = color;
    }

    public void SetState(string sub, bool isUsable, bool isSelected, bool isFocused)
    {
        _sub.text = sub;
        _group.alpha = isUsable || isSelected ? 1f : DISABLED_ALPHA;
        _outline.effectColor = isSelected ? _selectColor : isFocused ? _focusColor : _idleColor;
        _outline.effectDistance = isSelected || isFocused ? new Vector2(3f, -3f) : new Vector2(1f, -1f);
    }
}
