using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 노드 화면 왼쪽 모듈 한 줄
/// 클릭하면 접기/펴기
/// </summary>
public class ModuleRowView : MonoBehaviour
{
    private const string MODULE_FORMAT = "{0}.so";
    private const string PATCH_FORMAT = "{0}.patch";
    private const string PATCH_PREFIX = "patch_";
    private const string EXPANDED_MARK = "[-]";
    private const string COLLAPSED_MARK = "[+]";
    private const string _ATTACK = "payload";
    private const string _RANGE = "range";
    private const string _PEN = "penetration";
    private const string _CRIT = "crit";
    private const string CLOCK_COLUMN = "<pos=68%>";

    [SerializeField] private Image _background;
    [SerializeField] private TMP_Text _text;

    public event Action OnClick;

    private void Awake()
    {
        PointerInput.GetOrAdd(gameObject).OnClick += () => OnClick?.Invoke();
    }

    public void Bind(ModuleModel module, bool isExpanded)
    {
        var dim = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        var data = module.Command.Data;
        var patches = module.InstalledPatches;
        var name = string.Format(MODULE_FORMAT, data.GetName());

        if (!isExpanded)
        {
            var patchCount = patches.Count > 0 ? $"  <color=#{dim}>(+{patches.Count})</color>" : string.Empty;
            _text.text = $"{COLLAPSED_MARK} {name}{patchCount}{CLOCK_COLUMN}{data.GetClockDots()}";
            return;
        }

        var text = $"{EXPANDED_MARK} {name}{CLOCK_COLUMN}{data.GetClockDots()}\n<indent=6%><color=#{dim}>"
            + $"{UIText.Get(_RANGE)} {data.GetRange()}  {UIText.Get(_ATTACK)} {data.payload}  {UIText.Get(_PEN)} {data.penModifier}  {UIText.Get(_CRIT)} {data.GetCriticalMultiplier()}";

        var desc = data.GetDesc();
        if (desc != null && desc.Length > 0)
            text += $"\n{desc[0]}";
        text += "</color>";

        // 패치는 이름과 설명 한 줄씩
        for (int i = 0, iMax = patches.Count; i < iMax; i++)
        {
            var patch = patches[i].Data;
            var patchName = string.Format(PATCH_FORMAT, patch.id.Replace(PATCH_PREFIX, string.Empty));
            text += $"\n+ {patchName}  <color=#{dim}>{patch.GetDesc()}</color>";
        }

        _text.text = text + "</indent>";
    }

    public void SetFocus(bool isFocused)
    {
        _background.color = isFocused ? ColorPalette.CardSelectedBackground : Color.clear;
    }
}
