using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 적 정보 패널 한 줄: 네모, 이름, 무결성, 상태이상 아이콘 (최대 3개, 넘으면 +N)
/// </summary>
public class EnemyRowView : MonoBehaviour
{
    private const string _INTEGRITY = "integrity_short";
    private const string _STUNNED = "detail_stunned";
    private const float DEAD_ALPHA = 0.35f;

    [SerializeField] private Button _button;
    [SerializeField] private Outline _frame;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _integrity;
    [SerializeField] private BuffIconView[] _icons;
    [SerializeField] private TMP_Text _more;

    public event Action OnClick;
    public event Action OnHover;

    public ProgramModel Program => _program;
    private ProgramModel _program;

    private void Awake()
    {
        _button.onClick.AddListener(() => OnClick?.Invoke());
        PointerInput.GetOrAdd(gameObject).OnEnter += () => OnHover?.Invoke();
    }

    public void Bind(ProgramModel program, string displayName)
    {
        _program = program;
        _name.text = displayName;
        Refresh();
    }

    public void Refresh()
    {
        if (_program == null)
            return;

        var intColor = ColorUtility.ToHtmlStringRGB(ColorPalette.TextInt);
        var text = $"{UIText.Get(_INTEGRITY)} <color=#{intColor}>{Mathf.Max(0, _program.CurrentIntegrity)} / {_program.MaxIntegrity}</color>";
        if (_program.TempIntegrity > 0)
            text += $" <color=#{intColor}>(+{_program.TempIntegrity})</color>";
        if (_program.Combat.IsFumbled)
            text += $"  <color=#{ColorUtility.ToHtmlStringRGB(ColorPalette.StoryRed)}>{UIText.Get(_STUNNED)}</color>";
        _integrity.text = text;

        _group.alpha = _program.CurrentIntegrity > 0 ? 1f : DEAD_ALPHA;

        RefreshIcons(_program.Buffs);
    }

    // 앞에서부터 아이콘 칸 수만큼, 남은 건 +N
    private void RefreshIcons(IReadOnlyList<BuffModel> buffs)
    {
        for (int i = 0, iMax = _icons.Length; i < iMax; i++)
        {
            var hasBuff = i < buffs.Count;
            _icons[i].gameObject.SetActive(hasBuff);
            if (hasBuff)
                _icons[i].Bind(buffs[i]);
        }

        var rest = buffs.Count - _icons.Length;
        _more.gameObject.SetActive(rest > 0);
        _more.text = $"+{rest}";
    }

    public void SetFocus(bool isFocused)
    {
        _frame.effectColor = isFocused ? ColorPalette.Highlightened : ColorPalette.LogEnemy;
    }
}
