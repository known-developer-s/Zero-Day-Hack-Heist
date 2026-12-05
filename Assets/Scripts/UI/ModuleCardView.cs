using UnityEngine.UI;
using UnityEngine;
using System.Collections.Generic;

public class ModuleCardView : MonoBehaviour, IBindable<CommandData>
{
    [Header("BorderLine")]
    [SerializeField] private Image _border;
    [SerializeField] private Image _background;
    [SerializeField] private SelectPunch _punch;
    [SerializeField] private RectTransform _rect;
  
    [SerializeField] private CommandCardView _commandCard;
    [SerializeField] private Transform _patchParent;
    private List<PatchItemView> _patchList = new();
    private bool _wasSelected;

    public void Bind(CommandData data)
    {
        _commandCard.Bind(data);
        ClearPatchList();

        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
    }

    public float GetPreferredHeight()
    {
        var commandHeight = _commandCard.GetPreferredHeight();

        var patchHeight = 0f;
        if(_patchList.Count > 0)
        {
            // TODO
        }

        var padding = 20f;  // VLG padding 등

        return commandHeight + patchHeight + padding;
    }

    private void ClearPatchList()
    {
        for (int i = 0, iMax = _patchList.Count; i < iMax; i++)
        {
            PoolManager.Instance.ReleasePatchItem(_patchList[i]);
        }
        _patchList.Clear();
    }

    private void AddPatchItem(PatchModel patch)
    {
        var item = PoolManager.Instance.GetPatchItem();
        item.transform.SetParent(_patchParent, false);

        var effects = patch.Data.effects;
        for (int i = 0, iMax = effects.Length; i < iMax; i++)
        {
            item.SetDesc(effects[i]);
        }

        _patchList.Add(item);
    }

    // 선택: 배경, 포커스: 테두리
    public void SetState(bool isSelected, bool isFocused)
    {
        _background.color = isSelected ? ColorPalette.CardSelectedBackground : ColorPalette.CardBackground;

        if (isFocused)
            _border.color = ColorPalette.Highlightened;
        else
            _border.color = isSelected ? ColorPalette.Selected : ColorPalette.BorderDefault;

        if (isSelected && !_wasSelected)
            _punch.Play();

        _wasSelected = isSelected;
    }
}
