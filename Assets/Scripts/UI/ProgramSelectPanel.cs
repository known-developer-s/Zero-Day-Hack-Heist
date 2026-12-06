using System;
using System.Collections.Generic;
using UnityEngine;

public class ProgramSelectPanel : SelectPanel<ProgramData, ProgramCardView>
{
    // 화살표 띄우는 여유 (반올림 오차)
    private const float EDGE_EPSILON = 1f;

    [Header("Scroll")]
    [Tooltip("보이는 영역 (마스크)")]
    [SerializeField] private RectTransform _viewport;
    [SerializeField] private GameObject _prevArrow;
    [SerializeField] private GameObject _nextArrow;

    /// <summary>
    /// 확정된 선택 인덱스 (-1 = 없음)
    /// </summary>
    private int _selectedIndex = -1;

    public override void Initialize(List<ProgramData> availableDatas, Action<ProgramData> onSelected, Action<ProgramData> onCancled)
    {
        _selectedIndex = -1;

        base.Initialize(availableDatas, onSelected, onCancled);

        _focusIndex = 0;
        RefreshCardsState();
    }

    protected override ProgramCardView GetCard()
    {
        return PoolManager.Instance.GetProgramCard();
    }

    protected override void ReleaseCard(ProgramCardView card)
    {
        PoolManager.Instance.ReleaseProgramCard(card);
    }

    /// <summary>
    /// 현재 포커스된 항목을 선택으로 확정<br/>
    /// 이미 선택된 항목이면 선택 해제<br/>
    /// 선택된 프로그램 데이터로 OnSelected 이벤트 호출
    /// </summary>
    public override void ConfirmSelection()
    {
        if (_focusIndex < 0 || _focusIndex >= _dataList.Count)
            return;

        if (_selectedIndex == _focusIndex)
        {
            CancleData(_dataList[_focusIndex]);
            _selectedIndex = -1;
            RefreshCardsState();
            return;
        }

        _selectedIndex = _focusIndex;

        base.ConfirmSelection();
    }

    protected override bool IsSelected(int index)
    {
        return _selectedIndex == index;
    }

    // 탭 폭이 고를 때마다 바뀌어서 매 프레임 맞춤
    private void LateUpdate()
    {
        if (_cards.Count == 0)
        {
            _prevArrow.SetActive(false);
            _nextArrow.SetActive(false);
            return;
        }

        var viewWidth = _viewport.rect.width;
        var last = (RectTransform)_cards[_cards.Count - 1].transform;
        var contentWidth = last.anchoredPosition.x + last.rect.width * (1f - last.pivot.x);

        var offset = _content.anchoredPosition.x;
        var minOffset = Mathf.Min(0f, viewWidth - contentWidth);

        // 포커스 탭이 안 보이면 밀어줌
        var focusIndex = _focusIndex >= 0 ? _focusIndex : _selectedIndex;
        if (focusIndex >= 0 && focusIndex < _cards.Count)
        {
            var card = (RectTransform)_cards[focusIndex].transform;
            var left = card.anchoredPosition.x - card.rect.width * card.pivot.x;
            var right = left + card.rect.width;

            if (left + offset < 0f)
                offset = -left;
            else if (right + offset > viewWidth)
                offset = viewWidth - right;
        }

        offset = Mathf.Clamp(offset, minOffset, 0f);
        _content.anchoredPosition = new Vector2(offset, _content.anchoredPosition.y);

        _prevArrow.SetActive(offset < -EDGE_EPSILON);
        _nextArrow.SetActive(offset > minOffset + EDGE_EPSILON);
    }
}
