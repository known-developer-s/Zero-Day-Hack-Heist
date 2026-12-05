using System;
using System.Collections.Generic;
using UnityEngine;

public class ProgramSelectPanel : SelectPanel<ProgramData, ProgramCardView>
{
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
}
