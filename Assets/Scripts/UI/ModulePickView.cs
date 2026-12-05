using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 모듈 고르기 (모듈 카드 목록)
/// 언인스톨, 꽉 찼을 때 교체, 패치 설치할 모듈 고르기에 공용
/// 위아래 이동, Enter/Space 선택, ESC 또는 뒤로 버튼으로 취소
/// </summary>
public class ModulePickView : MonoBehaviour
{
    private const string _BACK = "back";

    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _title;

    [Header("List")]
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _content;

    [Header("Button")]
    [SerializeField] private ShopItemView _backButton;

    public bool IsOpen => _root.activeSelf;

    private readonly List<ModuleCardView> _cards = new();
    private readonly List<Action> _enterHandlers = new();
    private readonly List<Action> _clickHandlers = new();

    private IReadOnlyList<ModuleModel> _modules;
    private Func<ModuleModel, bool> _canPick;
    private Action<ModuleModel> _onPick;
    private Action _onBack;
    private int _focus;

    private void Awake()
    {
        _backButton.OnClick += Back;
        _root.SetActive(false);
    }

    /// <param name="canPick">고를 수 없는 모듈은 눌러도 흔들림 없이 에러음</param>
    public void Open(string title, IReadOnlyList<ModuleModel> modules, Func<ModuleModel, bool> canPick, Action<ModuleModel> onPick, Action onBack)
    {
        _modules = modules;
        _canPick = canPick;
        _onPick = onPick;
        _onBack = onBack;

        _title.text = title;
        _backButton.SetText(UIText.Get(_BACK), true);

        ReleaseCards();
        for (int i = 0, iMax = modules.Count; i < iMax; i++)
        {
            AddCard(modules[i], i);
        }

        _focus = 0;
        _root.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
        _scroll.verticalNormalizedPosition = 1f;
        RefreshFocus();
    }

    public void MoveFocus(int direction)
    {
        if (_cards.Count == 0)
            return;

        _focus = Mathf.Clamp(_focus + direction, 0, _cards.Count - 1);
        RefreshFocus();
        ScrollToFocused();
    }

    /// <summary>
    /// Enter, Space
    /// </summary>
    public void Activate()
    {
        Pick(_focus);
    }

    public void Back()
    {
        var onBack = _onBack;
        Close();
        onBack?.Invoke();
    }

    private void Pick(int index)
    {
        if (index < 0 || index >= _modules.Count)
            return;

        var module = _modules[index];
        if (!_canPick(module))
        {
            SoundPlayer.Play(SoundPlayer.ERROR);
            return;
        }

        SoundPlayer.Play(SoundPlayer.SELECT);
        var onPick = _onPick;
        Close();
        onPick?.Invoke(module);
    }

    private void Close()
    {
        _root.SetActive(false);
        _onPick = null;
        _onBack = null;
        ReleaseCards();
    }

    private void AddCard(ModuleModel module, int index)
    {
        var card = PoolManager.Instance.GetModuleCard();
        card.transform.SetParent(_content, false);
        card.transform.SetAsLastSibling();
        card.Bind(module);

        Action onEnter = () => { _focus = index; RefreshFocus(); };
        Action onClick = () => Pick(index);
        var input = PointerInput.GetOrAdd(card.gameObject);
        input.OnEnter += onEnter;
        input.OnClick += onClick;

        _cards.Add(card);
        _enterHandlers.Add(onEnter);
        _clickHandlers.Add(onClick);
    }

    private void ReleaseCards()
    {
        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            var input = PointerInput.GetOrAdd(_cards[i].gameObject);
            input.OnEnter -= _enterHandlers[i];
            input.OnClick -= _clickHandlers[i];
            PoolManager.Instance.ReleaseModuleCard(_cards[i]);
        }

        _cards.Clear();
        _enterHandlers.Clear();
        _clickHandlers.Clear();
    }

    private void RefreshFocus()
    {
        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            _cards[i].SetState(isSelected: false, isFocused: i == _focus);
        }
    }

    private void ScrollToFocused()
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);

        var viewHeight = _scroll.viewport.rect.height;
        var scrollRange = _content.rect.height - viewHeight;
        if (scrollRange <= 0f)
            return;

        var card = (RectTransform)_cards[_focus].transform;
        var top = -card.anchoredPosition.y - card.rect.height * (1f - card.pivot.y);
        var bottom = top + card.rect.height;
        var viewTop = (1f - _scroll.verticalNormalizedPosition) * scrollRange;

        if (top < viewTop)
            viewTop = top;
        else if (bottom > viewTop + viewHeight)
            viewTop = bottom - viewHeight;
        else
            return;

        _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(viewTop / scrollRange);
    }
}
