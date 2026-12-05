using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 노드 화면 왼쪽 패널 (지금 프로그램 상태와 장착 모듈)
/// Enter/Space로 들어가면 위아래 모듈 이동, Space 또는 좌우로 접기/펴기, Enter로 나옴
/// 모듈은 빌드 씬과 같은 모듈 카드 프리팹 (풀), 기본 펴짐, 클릭으로 접기/펴기
/// </summary>
public class ProgramPanelView : MonoBehaviour
{
    private const string _MODULES = "loaded_modules";
    private const string _INTEGRITY = "integrity";
    private const string _PAYLOAD = "payload";
    private const string COL_VALUE = "<pos=30%>";

    // 헤더 높이만큼 모듈 목록을 아래로 밀기
    private const float HEADER_TOP = 24f;
    private const float HEADER_GAP = 12f;

    [SerializeField] private TMP_Text _headerText;
    [SerializeField] private Outline _outline;

    [Header("Module List")]
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _content;

    public bool IsEntered => _isEntered;
    private bool _isEntered;

    /// <summary>
    /// 안에서 포커스 줄이 바뀔 때 (설명 창 갱신용)
    /// </summary>
    public event Action FocusChanged;

    private readonly List<ModuleCardView> _cards = new();

    // 풀로 돌려줄 때 클릭 이벤트를 떼기 위해 보관
    private readonly List<Action> _clickHandlers = new();
    private readonly HashSet<ModuleModel> _collapsed = new();
    private readonly StringBuilder _builder = new();

    private RunState _run;
    private int _focus = -1;
    private bool _isPanelFocused;

    private void OnDestroy()
    {
        // 씬이 바뀌어도 카드는 풀로 돌려줌
        if (!PoolManager.HasInstance)
            return;

        while (_cards.Count > 0)
            ReleaseLastCard();
    }

    public void Refresh(RunState run)
    {
        _run = run;
        _headerText.text = BuildHeader(run);
        FitHeader();

        var modules = run.Modules;

        // 모자란 카드는 풀에서, 남는 카드는 풀로
        while (_cards.Count < modules.Count)
            AddCard();

        while (_cards.Count > modules.Count)
            ReleaseLastCard();

        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            _cards[i].Bind(modules[i]);
            _cards[i].SetExpanded(!_collapsed.Contains(modules[i]));
        }

        _focus = Mathf.Min(_focus, modules.Count - 1);
        RefreshFocus();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
    }

    /// <summary>
    /// 노드 화면 포커스가 이 패널에 있는지 (테두리 강조)
    /// </summary>
    public void SetPanelFocus(bool isFocused)
    {
        _isPanelFocused = isFocused;
        if (!isFocused)
            Exit();

        RefreshFocus();
    }

    public void Enter()
    {
        if (_run == null || _run.Modules.Count == 0)
            return;

        _isEntered = true;
        _focus = Mathf.Max(_focus, 0);
        RefreshFocus();
        ScrollToFocused();
    }

    public void Exit()
    {
        _isEntered = false;
        _focus = -1;
        RefreshFocus();
    }

    public void MoveFocus(int direction)
    {
        if (!_isEntered)
            return;

        _focus = Mathf.Clamp(_focus + direction, 0, _run.Modules.Count - 1);
        RefreshFocus();
        ScrollToFocused();
    }

    /// <summary>
    /// 왼쪽 접기, 오른쪽 펴기
    /// </summary>
    public void SetFocusedExpanded(bool isExpanded)
    {
        if (!_isEntered || _focus < 0)
            return;

        var module = _run.Modules[_focus];
        var isCollapsed = _collapsed.Contains(module);
        if (isCollapsed != isExpanded)
            return;

        Toggle(_focus);
    }

    private void AddCard()
    {
        var card = PoolManager.Instance.GetModuleCard();
        card.transform.SetParent(_content, false);
        card.transform.SetAsLastSibling();

        var index = _cards.Count;
        Action onClick = () => Toggle(index);
        PointerInput.GetOrAdd(card.gameObject).OnClick += onClick;

        _cards.Add(card);
        _clickHandlers.Add(onClick);
    }

    private void ReleaseLastCard()
    {
        var last = _cards.Count - 1;
        PointerInput.GetOrAdd(_cards[last].gameObject).OnClick -= _clickHandlers[last];
        PoolManager.Instance.ReleaseModuleCard(_cards[last]);

        _cards.RemoveAt(last);
        _clickHandlers.RemoveAt(last);
    }

    public void ToggleFocused()
    {
        if (_isEntered && _focus >= 0)
            Toggle(_focus);
    }

    // 헤더 줄 수가 바뀌어도 목록이 겹치지 않게
    private void FitHeader()
    {
        var height = _headerText.preferredHeight;

        var header = _headerText.rectTransform;
        header.sizeDelta = new Vector2(header.sizeDelta.x, height);

        var list = (RectTransform)_scroll.transform;
        var offset = list.offsetMax;
        offset.y = -(HEADER_TOP + height + HEADER_GAP);
        list.offsetMax = offset;
    }

    private void Toggle(int index)
    {
        if (_run == null || index >= _run.Modules.Count)
            return;

        var module = _run.Modules[index];
        if (!_collapsed.Remove(module))
            _collapsed.Add(module);

        SoundPlayer.Play(SoundPlayer.SELECT);
        Refresh(_run);
        ScrollToFocused();
    }

    /// <summary>
    /// 패널 안 포커스 줄의 모듈 (설명 창용)
    /// </summary>
    public bool TryGetFocused(out ModuleModel module, out RectTransform row)
    {
        if (!_isEntered || _focus < 0 || _focus >= _run.Modules.Count)
        {
            module = null;
            row = null;
            return false;
        }

        module = _run.Modules[_focus];
        row = (RectTransform)_cards[_focus].transform;
        return true;
    }

    private void RefreshFocus()
    {
        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            _cards[i].SetState(isSelected: false, isFocused: _isEntered && i == _focus);
        }

        _outline.effectColor = _isPanelFocused ? ColorPalette.Highlightened : ColorPalette.Selected;
        FocusChanged?.Invoke();
    }

    // 포커스 줄이 안 보이면 스크롤 (ModuleSelectPanel과 같은 방식)
    private void ScrollToFocused()
    {
        if (_focus < 0 || _focus >= _cards.Count)
            return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);

        var viewHeight = _scroll.viewport.rect.height;
        var scrollRange = _content.rect.height - viewHeight;
        if (scrollRange <= 0f)
            return;

        var row = (RectTransform)_cards[_focus].transform;
        var rowTop = -row.anchoredPosition.y - row.rect.height * (1f - row.pivot.y);
        var rowBottom = rowTop + row.rect.height;

        var viewTop = (1f - _scroll.verticalNormalizedPosition) * scrollRange;
        var viewBottom = viewTop + viewHeight;

        if (rowTop < viewTop)
            viewTop = rowTop;
        else if (rowBottom > viewBottom)
            viewTop = rowBottom - viewHeight;
        else
            return;

        _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(viewTop / scrollRange);
    }

    // 이름, PID, 무결성, 페이로드
    private string BuildHeader(RunState run)
    {
        var dim = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        var hl = ColorUtility.ToHtmlStringRGB(ColorPalette.Highlightened);
        var player = run.Player;
        var data = DataLoader.GetProgramData(player.GetID());
        var name = data != null ? data.GetName() : player.GetID();
        var payload = (data != null ? data.payloadBonus : 0) + player.GetPayloadAdder();

        _builder.Clear();
        _builder.Append($"<size=130%><color=#{hl}>./{name}</color></size>\n");
        _builder.Append($"<color=#{dim}>PID {run.Pid}</color>\n\n");
        _builder.Append($"{UIText.Get(_INTEGRITY)}{COL_VALUE}{player.CurrentIntegrity} / {player.MaxIntegrity}\n");
        _builder.Append($"{UIText.Get(_PAYLOAD)}{COL_VALUE}{(payload >= 0 ? "+" : string.Empty)}{payload}\n\n");
        _builder.Append($"<color=#{dim}>{UIText.Get(_MODULES)} ({run.Modules.Count})</color>");

        return _builder.ToString();
    }
}
