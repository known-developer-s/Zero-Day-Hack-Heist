using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 바탕화면/상단 바 아이콘
/// 호버: 포커스, 클릭: 실행
/// </summary>
public class DesktopIconView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Tooltip("없어도 됨")]
    [SerializeField] private TMP_Text _label;
    [SerializeField] private GameObject _selection;

    public event Action OnHover;
    public event Action OnExit;
    public event Action OnOpen;

    private void Awake()
    {
        // 포커스 주는 쪽이 없으면 꺼진 상태로
        SetSelected(false);
    }

    public void SetLabel(string text)
    {
        if (_label != null)
            _label.text = text;
    }

    public void SetSelected(bool isSelected)
    {
        _selection.SetActive(isSelected);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        OnHover?.Invoke();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        OnExit?.Invoke();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        OnOpen?.Invoke();
    }
}
