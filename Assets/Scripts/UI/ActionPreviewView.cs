using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 적이 쓰는 모듈을 오른쪽 패널로 보여줌
/// Space, Enter, 클릭으로 넘기면 판정 시작
/// </summary>
public class ActionPreviewView : MonoBehaviour
{
    private const float SLIDE_SPEED = 12f;

    [SerializeField] private RectTransform _panel;
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _target;
    [SerializeField] private TMP_Text _hint;
    [SerializeField] private RectTransform _holder;
    [SerializeField] private float _openX = 0f;
    [SerializeField] private float _closedX = 640f;

    public bool IsOpen => _isOpen;
    private bool _isOpen;

    private ModuleCardView _card;
    private Action _onConfirm;

    private void Awake()
    {
        _button.onClick.AddListener(Confirm);
        _panel.anchoredPosition = new Vector2(_closedX, _panel.anchoredPosition.y);
    }

    private void Update()
    {
        var target = _isOpen ? _openX : _closedX;
        var pos = _panel.anchoredPosition;
        if (Mathf.Abs(pos.x - target) < 0.5f)
            return;

        pos.x = Mathf.Lerp(pos.x, target, Time.deltaTime * SLIDE_SPEED);
        _panel.anchoredPosition = pos;
    }

    public void Open(string title, string target, string hint, CommandModel command, Action onConfirm = null)
    {
        _title.text = title;
        _target.text = target;
        _hint.text = hint;
        _onConfirm = onConfirm;

        ReleaseCard();
        _card = PoolManager.Instance.GetModuleCard();
        _card.transform.SetParent(_holder, false);
        _card.Bind(command.Data);
        _card.SetState(isSelected: false, isFocused: false);

        _isOpen = true;
    }

    public void Confirm()
    {
        if (!_isOpen)
            return;

        _isOpen = false;
        ReleaseCard();
        SoundPlayer.Play(SoundPlayer.SELECT);

        var onConfirm = _onConfirm;
        _onConfirm = null;
        onConfirm?.Invoke();
    }

    private void ReleaseCard()
    {
        if (_card == null)
            return;

        PoolManager.Instance.ReleaseModuleCard(_card);
        _card = null;
    }
}
