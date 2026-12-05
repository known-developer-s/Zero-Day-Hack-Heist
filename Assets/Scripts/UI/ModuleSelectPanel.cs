using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.UI;

public class ModuleSelectPanel : SelectPanel<CommandData, ModuleCardView>
{
    [SerializeField] private ScrollRect _scroll;

    private int _maxSelection = GameConstants.DefaultModuleSlotCount;

    private List<int> _selectedIndices;

    /// <summary>
    /// 선택 가능한 최대 모듈 수 (Initialize 전에 호출)
    /// </summary>
    public void SetMaxSelection(int maxSelection)
    {
        _maxSelection = maxSelection;
    }

    public override void Initialize(List<CommandData> availableDatas, Action<CommandData> onSelected, Action<CommandData> onCancled)
    {
        _selectedIndices ??= new List<int>(_maxSelection);
        _selectedIndices.Clear();

        base.Initialize(availableDatas, onSelected, onCancled);

        RefreshCardsState();

        // 레이아웃 갱신 후 스크롤 맨 위로
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
        _scroll.verticalNormalizedPosition = 1f;
    }

    protected override ModuleCardView GetCard()
    {
        return PoolManager.Instance.GetModuleCard();
    }

    protected override void ReleaseCard(ModuleCardView card)
    {
        PoolManager.Instance.ReleaseModuleCard(card);
    }

    protected override void OnFocusChanged()
    {
        ScrollToFocused();
    }

    // 포커스 카드가 안 보이면 스크롤
    private void ScrollToFocused()
    {
        if (_focusIndex < 0 || _focusIndex >= _cards.Count)
            return;

        var viewHeight = _scroll.viewport.rect.height;
        var scrollRange = _content.rect.height - viewHeight;
        if (scrollRange <= 0f)
            return;

        // 레이아웃 그룹 자식은 Content 위쪽 기준으로 배치됨
        var card = (RectTransform)_cards[_focusIndex].transform;
        var cardTop = -card.anchoredPosition.y - card.rect.height * (1f - card.pivot.y);
        var cardBottom = cardTop + card.rect.height;

        var viewTop = (1f - _scroll.verticalNormalizedPosition) * scrollRange;
        var viewBottom = viewTop + viewHeight;

        if (cardTop < viewTop)
        {
            viewTop = cardTop;
        }
        else if (cardBottom > viewBottom)
        {
            viewTop = cardBottom - viewHeight;
        }
        else
        {
            return;
        }

        _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(viewTop / scrollRange);
    }

    public override void ConfirmSelection()
    {
        if (_focusIndex < 0 || _focusIndex >= _dataList.Count)
            return;

        if (IsSelected(_focusIndex))
        {
            CancleData(_dataList[_focusIndex]);
            _selectedIndices.Remove(_focusIndex);
            RefreshCardsState();
            return;
        }

        if (_selectedIndices.Count >= _maxSelection)
        {
            CancleData(_dataList[_selectedIndices[0]]);
            _selectedIndices.RemoveAt(0);
        }

        _selectedIndices.Add(_focusIndex);

        base.ConfirmSelection();
    }

    protected override bool IsSelected(int index)
    {
        return _selectedIndices.Contains(index);
    }
}
