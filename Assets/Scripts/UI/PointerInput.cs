using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 마우스 호버/클릭을 이벤트로 넘겨주는 컴포넌트
/// 카드처럼 Button이 아닌 UI도 마우스로 조작할 수 있게 함
/// (자식 Graphic의 레이캐스트가 부모로 올라오므로 루트에 붙이면 됨)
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
