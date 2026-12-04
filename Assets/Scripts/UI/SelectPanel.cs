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

    /// <summary>
    /// 카드에 마우스 호버/클릭 연결 (인자는 카드 슬롯 인덱스)
    /// </summary>
    public void BindPointer(Action<int> onHover, Action<int> onClick)
    {
        for (int i = 0, iMax = _cards.Length; i < iMax; i++)
        {
            var slotIndex = i;
            var input = PointerInput.GetOrAdd(_cards[i].gameObject);
            input.OnEnter += () => onHover(slotIndex);
            input.OnClick += () => onClick(slotIndex);
        }
    }

    /// <summary>
    /// 카드 슬롯 인덱스로 포커스 이동 (마우스 호버용)
    /// </summary>
    public void SetFocusBySlot(int slotIndex)
    {
        var newFocus = _scrollOffset + slotIndex;
        if (newFocus < 0 || newFocus >= _dataList.Count)
            return;

        _focusIndex = newFocus;
        RefreshCardsState();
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
        OnFocusChanged();
    }

    /// <summary>
    /// 키보드로 포커스가 바뀌었을 때 호출 (스크롤 따라가기 등)
    /// 마우스 호버에서는 호출하지 않음 (스크롤이 움직이면 커서 아래 카드가 바뀌어서 흔들림)
    /// </summary>
    protected virtual void OnFocusChanged()
    {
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
        OnCancled?.Invoke(data);
    }

    /// <summary>
    /// 이 패널이 활성화될 때 호출
    /// </summary>
    public void OnEnter()
    {
        _focusIndex = _scrollOffset;
        RefreshCardsState();
        OnFocusChanged();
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
