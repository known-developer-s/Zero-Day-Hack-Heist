using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 적 자세히 팝업 (왼쪽 무결성, 공격력, 상태이상, 오른쪽 모듈 카드)
/// ESC나 바깥 클릭으로 닫음
/// </summary>
public class EnemyDetailPopup : MonoBehaviour
{
    private const string _INTEGRITY = "integrity";
    private const string _PAYLOAD = "payload";
    private const string _CHAIN = "detail_chain";
    private const string _STUNNED = "detail_stunned";
    private const string _STATUS = "detail_status";
    private const string _NONE = "detail_none";
    private const string _ROUNDS = "detail_rounds";
    private const string _HINT = "detail_hint";
    private const string COL_VALUE = "<pos=32%>";

    [SerializeField] private GameObject _root;
    [SerializeField] private Button _dim;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _body;
    [SerializeField] private TMP_Text _hint;

    [Header("Modules")]
    [SerializeField] private ScrollRect _moduleScroll;
    [SerializeField] private RectTransform _moduleRoot;

    public bool IsOpen => _root.activeSelf;

    private ProgramModel _program;
    private readonly StringBuilder _builder = new();
    private readonly List<ModuleCardView> _cards = new();

    private void Awake()
    {
        _dim.onClick.AddListener(Close);
        _root.SetActive(false);
    }

    public void Show(ProgramModel program, string displayName)
    {
        _program = program;
        _title.text = displayName;
        _hint.text = UIText.Get(_HINT);
        _root.SetActive(true);
        Refresh();
        BuildCards(program);
    }

    public void Close()
    {
        _program = null;
        ReleaseCards();
        _root.SetActive(false);
    }

    private void OnDestroy()
    {
        if (PoolManager.HasInstance)
            ReleaseCards();
    }

    // 모듈은 모듈 카드 프리팹 (패치까지)
    private void BuildCards(ProgramModel program)
    {
        ReleaseCards();

        var modules = program.Modules;
        for (int i = 0, iMax = modules.Count; i < iMax; i++)
        {
            var card = PoolManager.Instance.GetModuleCard();
            card.transform.SetParent(_moduleRoot, false);
            card.Bind(modules[i]);
            card.SetState(isSelected: false, isFocused: false);
            _cards.Add(card);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_moduleRoot);
        _moduleScroll.verticalNormalizedPosition = 1f;
    }

    private void ReleaseCards()
    {
        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            PoolManager.Instance.ReleaseModuleCard(_cards[i]);
        }
        _cards.Clear();
    }

    public void Refresh()
    {
        if (_program != null)
            _body.text = BuildBody(_program);
    }

    private string BuildBody(ProgramModel program)
    {
        var dim = Hex(ColorPalette.TextLabel);
        var intColor = Hex(ColorPalette.TextInt);
        var pwrColor = Hex(ColorPalette.TextPwr);
        var red = Hex(ColorPalette.StoryRed);
        var hl = Hex(ColorPalette.Highlightened);

        _builder.Clear();

        // 기본 수치
        _builder.Append($"<color=#{intColor}>{UIText.Get(_INTEGRITY)}{COL_VALUE}{Mathf.Max(0, program.CurrentIntegrity)} / {program.MaxIntegrity}");
        if (program.TempIntegrity > 0)
            _builder.Append($"  (+{program.TempIntegrity})");
        _builder.Append("</color>\n");

        var payload = program.GetPayloadAdder();
        _builder.Append($"<color=#{pwrColor}>{UIText.Get(_PAYLOAD)}{COL_VALUE}{(payload >= 0 ? "+" : string.Empty)}{payload}</color>\n");

        _builder.Append($"{UIText.Get(_CHAIN)}{COL_VALUE}{program.Combat.ChainCount}\n");

        if (program.Combat.IsFumbled)
            _builder.Append($"<color=#{red}>{UIText.Get(_STUNNED)}</color>\n");

        // 상태이상
        _builder.Append($"\n<color=#{dim}>{UIText.Get(_STATUS)}</color>\n");
        var buffs = program.Buffs;
        if (buffs.Count == 0)
            _builder.Append($"<color=#{dim}>{UIText.Get(_NONE)}</color>\n");

        for (int i = 0, iMax = buffs.Count; i < iMax; i++)
        {
            var buff = buffs[i];
            var color = buff.Data.type == BuffType.Negative ? red : buff.Data.type == BuffType.Positive ? Hex(ColorPalette.Selected) : hl;
            _builder.Append($"<color=#{color}>{buff.Data.GetName()}</color>");
            if (buff.Stack > 1)
                _builder.Append($" x{buff.Stack}");
            if (!buff.Data.isVolatile && buff.Duration > 0)
                _builder.Append($"<color=#{dim}>  {UIText.Format(_ROUNDS, buff.Duration)}</color>");
            _builder.Append('\n');

            var desc = buff.Data.GetDesc();
            if (!string.IsNullOrEmpty(desc))
                _builder.Append($"<size=85%><color=#{dim}>  {desc}</color></size>\n");
        }

        return _builder.ToString();
    }

    private static string Hex(Color color)
    {
        return ColorUtility.ToHtmlStringRGB(color);
    }
}
