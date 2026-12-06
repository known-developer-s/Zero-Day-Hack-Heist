using UnityEngine.UI;
using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class ModuleCardView : MonoBehaviour, IBindable<CommandData>
{
    [Header("BorderLine")]
    [SerializeField] private Image _border;
    [SerializeField] private Image _background;
    [SerializeField] private SelectPunch _punch;
    [SerializeField] private RectTransform _rect;
    [Tooltip("격자에 넣을 때는 끔")]
    [SerializeField] private ContentSizeFitter _fitter;
  
    [SerializeField] private CommandCardView _commandCard;
    [SerializeField] private Transform _patchParent;
    [SerializeField] private GameObject _patchSection;

    [Header("Target (전투)")]
    [Tooltip("카드 오른쪽 바깥 네모, 대상 지정 끝난 모듈만")]
    [SerializeField] private GameObject _targetBox;
    [SerializeField] private Outline _targetFrame;
    [SerializeField] private TMP_Text _targetText;
    private List<PatchItemView> _patchList = new();
    private readonly List<string> _patchTexts = new();

    // 패치 설치할 모듈 고를 때 맨 아래 미리 보기 줄
    private PatchItemView _previewItem;
    private bool _wasSelected;

    [Header("Color")]
    [SerializeField] private Color _focusBackground = new(0.12f, 0.1f, 0.11f, 1f);

    private const string PATCH_FORMAT = "{0}.patch  {1}";
    private const string PATCH_PREFIX = "patch_";

    public void Bind(CommandData data)
    {
        // 풀에서 접힌 채로 돌아왔을 수 있어서 펴서 시작
        _commandCard.SetCompact(false);
        _patchSection.SetActive(true);

        _commandCard.Bind(data);
        ClearPatchList();
        SetTarget(null, Color.clear);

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

    /// <summary>
    /// 격자 칸에 넣을 때는 높이 맞춤 끄기 (칸 크기를 따름)
    /// </summary>
    public void SetFitHeight(bool isFit)
    {
        _fitter.enabled = isFit;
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
        _patchTexts.Clear();
        SetPreviewPatch(null);
    }

    private static readonly Color PREVIEW_DENY_BACKGROUND = new(0.32f, 0.07f, 0.06f, 1f);

    /// <summary>
    /// 패치 미리 보기 (null이면 지움), 못 넣으면 빨갛게
    /// </summary>
    public void SetPreviewPatch(string text, bool canInstall = true)
    {
        if (string.IsNullOrEmpty(text))
        {
            if (_previewItem == null)
                return;

            _previewItem.ResetBackground();
            PoolManager.Instance.ReleasePatchItem(_previewItem);
            _previewItem = null;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
            return;
        }

        if (_previewItem == null)
        {
            _previewItem = PoolManager.Instance.GetPatchItem();
            _previewItem.transform.SetParent(_patchParent, false);
        }

        _previewItem.transform.SetAsLastSibling();
        if (canInstall)
        {
            _previewItem.SetDesc(text);
            _previewItem.SetBackground(ColorPalette.CardSelectedBackground);
        }
        else
        {
            var red = ColorUtility.ToHtmlStringRGB(ColorPalette.StoryRed);
            _previewItem.SetDesc($"<color=#{red}>{text}</color>");
            _previewItem.SetBackground(PREVIEW_DENY_BACKGROUND);
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
    }

    public void ShakePreviewPatch()
    {
        if (_previewItem != null)
            _previewItem.Shake();
    }

    private void AddPatchItem(PatchModel patch)
    {
        var item = PoolManager.Instance.GetPatchItem();
        item.transform.SetParent(_patchParent, false);

        // 이름과 설명 한 줄
        var name = patch.Data.id.Replace(PATCH_PREFIX, string.Empty);
        var text = string.Format(PATCH_FORMAT, name, patch.Data.GetDesc());
        item.SetDesc(text);

        _patchList.Add(item);
        _patchTexts.Add(text);
    }

    /// <summary>
    /// 언인스톨 판매 커서 (-1 없음, 0 모듈, 1부터 패치), 고른 줄 강조
    /// </summary>
    public void SetSellCursor(int cursor)
    {
        var hl = ColorUtility.ToHtmlStringRGB(ColorPalette.Highlightened);
        _commandCard.SetNameHighlight(cursor == 0);

        for (int i = 0, iMax = _patchList.Count; i < iMax; i++)
        {
            var text = _patchTexts[i];
            _patchList[i].SetDesc(cursor == i + 1 ? $"<color=#{hl}>{text}</color>" : text);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
    }

    /// <summary>
    /// 화면 좌표 아래 패치 줄 번호 (없으면 -1)
    /// </summary>
    public int GetPatchIndexAt(Vector2 screenPos, Camera cam)
    {
        if (!_patchSection.activeInHierarchy)
            return -1;

        for (int i = 0, iMax = _patchList.Count; i < iMax; i++)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_patchList[i].transform, screenPos, cam))
                return i;
        }
        return -1;
    }

    /// <summary>
    /// 대상 이름 네모 (null이면 숨김)
    /// </summary>
    public void SetTarget(string text, Color color)
    {
        if (_targetBox == null)
            return;

        var hasTarget = !string.IsNullOrEmpty(text);
        _targetBox.SetActive(hasTarget);
        if (!hasTarget)
            return;

        _targetText.text = text;
        _targetText.color = color;
        _targetFrame.effectColor = color;
    }

    // 선택: 배경 + 노란 이름, 포커스: 옅은 배경 (테두리 없음)
    public void SetState(bool isSelected, bool isFocused)
    {
        if (isSelected)
            _background.color = ColorPalette.CardSelectedBackground;
        else
            _background.color = isFocused ? _focusBackground : ColorPalette.CardBackground;

        _border.color = Color.clear;
        _commandCard.SetNameHighlight(isSelected);

        if (isSelected && !_wasSelected)
            _punch.Play();

        _wasSelected = isSelected;
    }
}
