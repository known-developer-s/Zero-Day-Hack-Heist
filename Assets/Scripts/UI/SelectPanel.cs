using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 카드 선택 패널 공통
/// 데이터 수만큼 풀에서 카드를 받아서 Content 밑에 배치
/// </summary>
public abstract class SelectPanel<TData, TCardView> : MonoBehaviour
    where TCardView : MonoBehaviour, IBindable<TData>
{
    /// <summary>
    /// 카드가 붙는 부모 (레이아웃 그룹)
    /// </summary>
    [SerializeField] protected RectTransform _content;

    /// <summary>
    /// 선택 가능한 전체 데이터
    /// </summary>
    protected List<TData> _dataList;

    /// <summary>
    /// 데이터와 같은 순서의 카드 (풀에서 받음)
    /// </summary>
    protected readonly List<TCardView> _cards = new();

    protected event Action<TData> OnSelected;
    protected event Action<TData> OnCancled;

    /// <summary>
    /// 현재 하이라이트된 인덱스 (키보드/마우스 호버)
    /// </summary>
    protected int _focusIndex = -1;

    public int Count => _cards.Count;
    public int FocusIndex => _focusIndex;

    /// <summary>
    /// 포커스가 바뀔 때 (키보드, 마우스, 패널 진입/이탈)
    /// </summary>
    public event Action FocusChanged;

    private Action<int> _onHover;
    private Action<int> _onClick;

    // 풀로 돌려줄 때 이벤트를 떼기 위해 카드별로 보관
    private readonly List<Action> _enterHandlers = new();
    private readonly List<Action> _clickHandlers = new();

    protected abstract TCardView GetCard();
    protected abstract void ReleaseCard(TCardView card);

    /// <summary>
    /// 카드 마우스 호버/클릭 연결 (인자는 카드 인덱스)
    /// </summary>
    public void BindPointer(Action<int> onHover, Action<int> onClick)
    {
        _onHover = onHover;
        _onClick = onClick;
    }

    /// <summary>
    /// 카드 인덱스로 포커스 이동 (마우스 호버용)
    /// </summary>
    public void SetFocusBySlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _cards.Count)
            return;

        _focusIndex = slotIndex;
        RefreshCardsState();
        FocusChanged?.Invoke();
    }

    /// <summary>
    /// 포커스된 카드 (설명 창 위치용)
    /// </summary>
    public bool TryGetFocused(out TData data, out RectTransform card)
    {
        if (_focusIndex < 0 || _focusIndex >= _cards.Count)
        {
            data = default;
            card = null;
            return false;
        }

        data = _dataList[_focusIndex];
        card = (RectTransform)_cards[_focusIndex].transform;
        return true;
    }

    public virtual void Initialize(List<TData> availableDatas, Action<TData> onSelected, Action<TData> onCancled)
    {
        _dataList = availableDatas;

        OnSelected = onSelected;
        OnCancled = onCancled;

        ClearCards();
        CreateCards();
    }

    public void MoveFocus(int direction)
    {
        if (_cards.Count == 0)
            return;

        var newFocus = Mathf.Clamp(_focusIndex + direction, 0, _cards.Count - 1);
        if (newFocus == _focusIndex)
            return;

        _focusIndex = newFocus;

        RefreshCardsState();
        OnFocusChanged();
        FocusChanged?.Invoke();
    }

    /// <summary>
    /// 키보드로 포커스 바뀌었을 때 호출
    /// 마우스 호버는 제외 (스크롤 움직이면 커서 아래 카드가 바뀜)
    /// </summary>
    protected virtual void OnFocusChanged()
    {
    }

    private void CreateCards()
    {
        for (int i = 0, iMax = _dataList.Count; i < iMax; i++)
        {
            var card = GetCard();
            card.transform.SetParent(_content, false);
            card.transform.SetAsLastSibling();
            card.Bind(_dataList[i]);

            var index = i;
            Action onEnter = () => _onHover?.Invoke(index);
            Action onClick = () => _onClick?.Invoke(index);

            var input = PointerInput.GetOrAdd(card.gameObject);
            input.OnEnter += onEnter;
            input.OnClick += onClick;

            _cards.Add(card);
            _enterHandlers.Add(onEnter);
            _clickHandlers.Add(onClick);
        }
    }

    private void ClearCards()
    {
        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            var input = PointerInput.GetOrAdd(_cards[i].gameObject);
            input.OnEnter -= _enterHandlers[i];
            input.OnClick -= _clickHandlers[i];

            ReleaseCard(_cards[i]);
        }

        _cards.Clear();
        _enterHandlers.Clear();
        _clickHandlers.Clear();
    }

    protected void RefreshCardsState()
    {
        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            _cards[i].SetState(
               isSelected: IsSelected(i),
               isFocused: i == _focusIndex
           );
        }
    }

    protected abstract bool IsSelected(int index);

    public virtual void ConfirmSelection()
    {
        if (_focusIndex < 0 || _focusIndex >= _dataList.Count)
            return;

        SoundPlayer.Play(SoundPlayer.SELECT);
        OnSelected?.Invoke(_dataList[_focusIndex]);

        RefreshCardsState();
    }

    protected void CancleData(TData data)
    {
        SoundPlayer.Play(SoundPlayer.SELECT);
        OnCancled?.Invoke(data);
    }

    /// <summary>
    /// 이 패널이 활성화될 때 호출
    /// </summary>
    public void OnEnter()
    {
        if (_focusIndex < 0 && _cards.Count > 0)
            _focusIndex = 0;

        RefreshCardsState();
        OnFocusChanged();
        FocusChanged?.Invoke();
    }

    /// <summary>
    /// 이 패널을 떠날 때 호출
    /// </summary>
    public void OnExit()
    {
        _focusIndex = -1;
        RefreshCardsState();
        FocusChanged?.Invoke();
    }

    private void OnDestroy()
    {
        // 씬이 바뀌어도 카드는 풀로 돌려줌
        if (PoolManager.HasInstance)
            ClearCards();
    }
}
