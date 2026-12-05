using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 마우스 호버/클릭 이벤트
/// Button 아닌 카드용 (루트에 붙이면 됨)
/// </summary>
public class PointerInput : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public event Action OnEnter;
    public event Action OnClick;

    public static PointerInput GetOrAdd(GameObject target)
    {
        if (!target.TryGetComponent<PointerInput>(out var input))
            input = target.AddComponent<PointerInput>();

        return input;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        OnEnter?.Invoke();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        OnClick?.Invoke();
    }
}
