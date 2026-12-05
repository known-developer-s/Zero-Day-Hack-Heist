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
    [SerializeField] private GameObject _patchSection;
    private List<PatchItemView> _patchList = new();
    private bool _wasSelected;

    private const string PATCH_FORMAT = "+ {0}.patch  {1}";
    private const string PATCH_PREFIX = "patch_";

    public void Bind(CommandData data)
    {
        // 풀에서 접힌 채로 돌아왔을 수 있어서 펴서 시작
        _commandCard.SetCompact(false);
        _patchSection.SetActive(true);

        _commandCard.Bind(data);
        ClearPatchList();

        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
    }

    /// <summary>
    /// 런 씬: 장착된 패치까지 표시
    /// </summary>
    public void Bind(ModuleModel module)
    {
        Bind(module.Command.Data);

        var patches = module.InstalledPatches;
        for (int i = 0, iMax = patches.Count; i < iMax; i++)
        {
            AddPatchItem(patches[i]);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
    }

    /// <summary>
    /// 접으면 이름과 클럭 줄만 남김
    /// </summary>
    public void SetExpanded(bool isExpanded)
    {
        _commandCard.SetCompact(!isExpanded);
        _patchSection.SetActive(isExpanded);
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

        // 이름과 설명 한 줄
        var name = patch.Data.id.Replace(PATCH_PREFIX, string.Empty);
        item.SetDesc(string.Format(PATCH_FORMAT, name, patch.Data.GetDesc()));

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
