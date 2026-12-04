using UnityEngine;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

public class ModuleSelectPanel : SelectPanel<CommandData, ModuleCardView>
{
    /// <summary>
    /// 카드가 들어있는 ScrollView의 Content
    /// </summary>
    [SerializeField] protected RectTransform _rect;
    private ScrollRect _scroll;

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
        base.Initialize(availableDatas, onSelected, onCancled);

        _selectedIndices ??= new List<int>(_maxSelection);
        _selectedIndices.Clear();

        BindCards();

        RefreshCardsState();

        // 카드 크기가 정해진 다음 스크롤을 맨 위로 (처음 열었을 때 위쪽 카드가 잘리는 문제)
        if (_scroll == null)
            _scroll = _rect.GetComponentInParent<ScrollRect>();

        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
        _scroll.verticalNormalizedPosition = 1f;
    }

    protected override void OnFocusChanged()
    {
        ScrollToFocused();
    }

    // 포커스된 카드가 뷰포트 밖에 있으면 보이는 위치까지 스크롤
    private void ScrollToFocused()
    {
        var slot = _focusIndex - _scrollOffset;
        if (slot < 0 || slot >= Count)
            return;

        var viewHeight = _scroll.viewport.rect.height;
        var scrollRange = _rect.rect.height - viewHeight;
        if (scrollRange <= 0f)
            return;

        // 레이아웃 그룹 자식은 Content 위쪽 기준으로 배치됨
        var card = (RectTransform)_cards[slot].transform;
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

    protected override bool IsSelected(int targetIndex)
    {
        return _selectedIndices.Contains(targetIndex);
    }
}
