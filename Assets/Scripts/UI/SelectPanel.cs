using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class SelectPanel<TData, TCardView> : MonoBehaviour
    where TCardView : MonoBehaviour, IBindable<TData>
{
    /// <summary>
    ///
    /// </summary>
    [SerializeField] protected TCardView[] _cards;

    /// <summary>
    ///  선택 가능한 전체 데이터
    /// </summary>
    protected List<TData> _dataList;

    protected event Action<TData> OnSelected;
    protected event Action<TData> OnCancled;

    /// <summary>
    /// 스크롤 위치 (0부터 시작)
    /// </summary>
    protected int _scrollOffset;
    /// <summary>
    /// 현재 하이라이트된 인덱스 (키보드/마우스 호버)
    /// </summary>
    protected int _focusIndex = -1;

    private int _count = 0;
    public int Count
    {
        get
        {
            if (_count == 0)
            {
                _count = _cards.Length;
            }

            return _count;
        }
    }

    public virtual void Initialize(List<TData> availableDatas, Action<TData> onSelected, Action<TData> onCancled)
    {
        _dataList = availableDatas;

        _scrollOffset = 0;

        OnSelected = onSelected;
        OnCancled = onCancled;
    }

    public void MoveFocus(int direction)
    {
        var newFocus = Mathf.Clamp(_focusIndex + direction, 0, _dataList.Count - 1);
        if (newFocus == _focusIndex)
            return;

        var isChanged = false;
        if (_scrollOffset > newFocus)
        {
            _scrollOffset = newFocus;
            isChanged = true;
        }
        else if (newFocus >= _scrollOffset + Count)
        {
            _scrollOffset = newFocus - Count + 1;
            isChanged = true;
        }

        if (isChanged)
        {
            BindCards();
        }

        _focusIndex = newFocus;

        RefreshCardsState();
    }

    protected void BindCards()
    {
        for (int i = 0, iMax = Count; i < iMax; i++)
        {
            var targetIndex = _scrollOffset + i;

            var data = _dataList[targetIndex];
            _cards[i].Bind(data);
        }
    }

    protected void RefreshCardsState()
    {
        for (int i = 0, iMax = Count; i < iMax; i++)
        {
            var targetIndex = _scrollOffset + i;
            _cards[i].SetState(
               isSelected: IsSelected(targetIndex),
               isFocused: targetIndex == _focusIndex
           );
        }
    }

    protected abstract bool IsSelected(int targetIndex);

    public virtual void ConfirmSelection()
    {
        OnSelected?.Invoke(_dataList[_focusIndex]);

        RefreshCardsState();
    }

    protected void CancleData(TData data)
    {
        OnSelected?.Invoke(data);
    }

    /// <summary>
    /// 이 패널이 활성화될 때 호출
    /// </summary>
    public void OnEnter()
    {
        _focusIndex = _scrollOffset;
        RefreshCardsState();
    }

    /// <summary>
    /// 이 패널을 떠날 때 호출
    /// </summary>
    public void OnExit()
    {
        _focusIndex = -1;
        RefreshCardsState();
    }
}
