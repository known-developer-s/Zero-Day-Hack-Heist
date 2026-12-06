using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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

    // 무결성 수리 연출 (1씩 빠르게 오르고 옆에 초록 화살표)
    private const float RISE_STEP = 0.04f;
    private const float RISE_HOLD = 0.4f;
    private const string RISE_ARROW = "▲";
    private static readonly Color RISE_COLOR = new(0.91f, 1f, 0.227f, 1f);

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

    /// <summary>
    /// 카드 클릭 (노드 화면 포커스를 패널로)
    /// </summary>
    public event Action Clicked;

    /// <summary>
    /// 언인스톨 판매 대상이 바뀔 때
    /// </summary>
    public event Action SellTargetChanged;

    public bool HasSellTarget => _sellModule != null;

    private readonly List<ModuleCardView> _cards = new();

    // 풀로 돌려줄 때 클릭, 호버 이벤트를 떼기 위해 보관
    private readonly List<Action> _clickHandlers = new();
    private readonly List<Action> _hoverHandlers = new();
    private readonly HashSet<ModuleModel> _collapsed = new();
    private readonly StringBuilder _builder = new();

    private RunState _run;
    private int _focus = -1;

    // 언인스톨 중이면 클릭이 접기 대신 고르기
    private Action<ModuleModel> _onPick;
    private bool _isPanelFocused;

    // 패치 설치할 모듈 고를 때 포커스 모듈 아래 미리 보기 (고르면 그 모듈에 고정)
    private string _previewText;
    private ModuleModel _previewLocked;
    private Func<ModuleModel, bool> _canPreview;

    // 오르는 중이면 이 값으로 보여줌 (-1이면 실제 값)
    private int _shownIntegrity = -1;

    // 언인스톨: 모듈 고르면 판매 대상, 위아래로 모듈(0)/패치(1~) 고르고 Enter로 판매
    private bool _isUninstall;
    private Func<ModuleModel, int, int> _getPrice;
    private Action<ModuleModel, int> _onSell;
    private ModuleModel _sellModule;
    private int _sellCursor;
    // 판매 칸 아래 취소 버튼에 포커스
    private bool _isSellCancel;

    public bool IsSellCancelFocused => _sellModule != null && _isSellCancel;

    // 오르는 도중 꺼지면 실제 값으로
    private void OnDisable()
    {
        _shownIntegrity = -1;
    }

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

        // 팔린 모듈이면 대상 풀기
        var isSellLost = _sellModule != null && !Contains(modules, _sellModule);
        if (isSellLost)
            _sellModule = null;
        else if (_sellModule != null)
            _sellCursor = Mathf.Min(_sellCursor, _sellModule.InstalledPatches.Count);

        // 모자란 카드는 풀에서, 남는 카드는 풀로
        while (_cards.Count < modules.Count)
            AddCard();

        while (_cards.Count > modules.Count)
            ReleaseLastCard();

        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            _cards[i].Bind(modules[i]);
            _cards[i].SetExpanded(!_collapsed.Contains(modules[i]) || modules[i] == _sellModule);
        }

        _focus = Mathf.Min(_focus, modules.Count - 1);
        RefreshFocus();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);

        if (isSellLost)
            SellTargetChanged?.Invoke();
    }

    private static bool Contains(IReadOnlyList<ModuleModel> modules, ModuleModel module)
    {
        for (int i = 0, iMax = modules.Count; i < iMax; i++)
        {
            if (modules[i] == module)
                return true;
        }
        return false;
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
        _focus = _sellModule != null ? IndexOf(_sellModule) : Mathf.Max(_focus, 0);
        RefreshFocus();
        ScrollToFocused();
    }

    public void Exit()
    {
        _isEntered = false;
        _focus = -1;
        RefreshFocus();
    }

    /// <summary>
    /// 마우스 올린 모듈로 포커스 (판매 대상 고른 중에는 그대로)
    /// </summary>
    public void FocusCard(int index)
    {
        if (_run == null || index >= _run.Modules.Count || _sellModule != null)
            return;

        _isEntered = true;
        _focus = index;
        RefreshFocus();
    }

    /// <summary>
    /// 이 방향으로 더 갈 모듈이 있는지 (끝이면 밖으로 나감)
    /// </summary>
    public bool CanMoveFocus(int direction)
    {
        if (!_isEntered || _sellModule != null)
            return _isEntered;

        var count = _run != null ? Mathf.Min(_cards.Count, _run.Modules.Count) : 0;
        var next = _focus + direction;
        return next >= 0 && next < count;
    }

    public void MoveFocus(int direction)
    {
        if (!_isEntered)
            return;

        // 판매 대상 안에서는 모듈, 패치 줄 이동 (맨 아래 다음은 취소)
        if (_sellModule != null)
        {
            var last = _sellModule.InstalledPatches.Count;
            if (_isSellCancel)
                _isSellCancel = direction > 0;
            else if (direction > 0 && _sellCursor >= last)
                _isSellCancel = true;
            else
                _sellCursor = Mathf.Clamp(_sellCursor + direction, 0, last);

            RefreshFocus();
            return;
        }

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
        Action onClick = () => ClickCard(index);
        Action onHover = () => HoverCard(index);
        var input = PointerInput.GetOrAdd(card.gameObject);
        input.OnClick += onClick;
        input.OnEnter += onHover;

        _cards.Add(card);
        _clickHandlers.Add(onClick);
        _hoverHandlers.Add(onHover);
    }

    private void ReleaseLastCard()
    {
        var last = _cards.Count - 1;
        var input = PointerInput.GetOrAdd(_cards[last].gameObject);
        input.OnClick -= _clickHandlers[last];
        input.OnEnter -= _hoverHandlers[last];
        PoolManager.Instance.ReleaseModuleCard(_cards[last]);

        _cards.RemoveAt(last);
        _clickHandlers.RemoveAt(last);
        _hoverHandlers.RemoveAt(last);
    }

    /// <summary>
    /// 언인스톨: 고르면 onPick (null이면 원래대로 접기/펴기)
    /// </summary>
    public void SetPickMode(Action<ModuleModel> onPick)
    {
        _onPick = onPick;
    }

    /// <summary>
    /// 언인스톨 시작 (getPrice: 모듈, 커서 번호로 판매가)
    /// </summary>
    public void BeginUninstall(Func<ModuleModel, int, int> getPrice, Action<ModuleModel, int> onSell)
    {
        _isUninstall = true;
        _getPrice = getPrice;
        _onSell = onSell;
        SetSellTarget(null);
    }

    public void EndUninstall()
    {
        if (!_isUninstall)
            return;

        _isUninstall = false;
        _getPrice = null;
        _onSell = null;
        SetSellTarget(null);
    }

    /// <summary>
    /// 포커스 모듈이 판매 대상이면 커서(0 모듈, 1부터 패치)와 판매가
    /// </summary>
    public bool TryGetSellInfo(out int cursor, out int price)
    {
        cursor = _sellCursor;
        price = 0;
        if (_sellModule == null || _getPrice == null || !_isEntered || _focus < 0 || _focus >= _run.Modules.Count || _run.Modules[_focus] != _sellModule)
            return false;

        price = _getPrice(_sellModule, _sellCursor);
        return true;
    }

    /// <summary>
    /// 새로 설치한 모듈로 스크롤하고 포커스 (보상 설치 완료)
    /// </summary>
    public void ShowFocus(ModuleModel module)
    {
        if (_run == null || !Contains(_run.Modules, module))
            return;

        _isEntered = true;
        _focus = IndexOf(module);
        RefreshFocus();
        ScrollToFocused();
    }

    /// <summary>
    /// 판매 대상 풀기 (없었으면 false)
    /// </summary>
    public bool ClearSellTarget()
    {
        if (_sellModule == null)
            return false;

        // 풀어도 같은 모듈에 포커스
        _focus = IndexOf(_sellModule);
        SetSellTarget(null);
        return true;
    }

    private void SetSellTarget(ModuleModel module)
    {
        _sellModule = module;
        _sellCursor = 0;
        _isSellCancel = false;

        // 대상은 접혀 있어도 펴서 패치까지 보여줌
        if (_run != null)
        {
            Refresh(_run);
            ScrollToFocused();
        }
        SellTargetChanged?.Invoke();
    }

    private int IndexOf(ModuleModel module)
    {
        for (int i = 0, iMax = _run.Modules.Count; i < iMax; i++)
        {
            if (_run.Modules[i] == module)
                return i;
        }
        return 0;
    }

    /// <summary>
    /// 판매 대상이 있으면 바로 판매 (판매가 눌렀을 때)
    /// </summary>
    public bool ConfirmSell()
    {
        if (!_isUninstall || _sellModule == null)
            return false;

        _onSell?.Invoke(_sellModule, _sellCursor);
        return true;
    }

    /// <summary>
    /// 포커스 모듈 고르기 (보상 고르기, 언인스톨 중일 때만)
    /// </summary>
    public bool PickFocused()
    {
        if (_isUninstall)
        {
            if (!_isEntered || _focus < 0 || _focus >= _run.Modules.Count)
                return false;

            if (_sellModule == null)
            {
                SetSellTarget(_run.Modules[_focus]);
                SoundPlayer.Play(SoundPlayer.SELECT);
            }
            else if (_isSellCancel)
            {
                SoundPlayer.Play(SoundPlayer.SELECT);
                ClearSellTarget();
            }
            else
            {
                _onSell?.Invoke(_sellModule, _sellCursor);
            }
            return true;
        }

        if (_onPick == null || !_isEntered || _focus < 0 || _focus >= _run.Modules.Count)
            return false;

        _onPick(_run.Modules[_focus]);
        return true;
    }

    /// <summary>
    /// 모듈 고르는 중이 아닐 때 호버 (게이트웨이에서 패널로 포커스 옮김)
    /// </summary>
    public event Action<int> CardHovered;

    // 고르는 중이면 바로 포커스, 아니면 바깥에 알림
    private void HoverCard(int index)
    {
        if (_onPick == null)
        {
            CardHovered?.Invoke(index);
            return;
        }

        if (_previewLocked != null || _run == null || index >= _run.Modules.Count || index == _focus)
            return;

        _isEntered = true;
        _focus = index;
        RefreshFocus();
    }

    private void ClickCard(int index)
    {
        Clicked?.Invoke();

        if (_isUninstall)
        {
            ClickUninstall(index);
            return;
        }

        if (_onPick == null)
        {
            Toggle(index);
            return;
        }

        if (_run == null || index >= _run.Modules.Count)
            return;

        _focus = index;
        RefreshFocus();
        _onPick(_run.Modules[index]);
    }

    // 다른 모듈 클릭: 대상 바꿈, 같은 모듈: 줄 고르고 한 번 더 누르면 판매
    private void ClickUninstall(int index)
    {
        if (_run == null || index >= _run.Modules.Count)
            return;

        var module = _run.Modules[index];
        _isEntered = true;
        _focus = index;

        if (module != _sellModule)
        {
            SetSellTarget(module);
            SoundPlayer.Play(SoundPlayer.SELECT);
            return;
        }

        var cursor = _cards[index].GetPatchIndexAt(GetMousePosition(), GetCanvasCamera()) + 1;
        if (cursor != _sellCursor || _isSellCancel)
        {
            _sellCursor = cursor;
            _isSellCancel = false;
            RefreshFocus();
            SoundPlayer.Play(SoundPlayer.SELECT);
            return;
        }

        _onSell?.Invoke(module, cursor);
    }

    private static Vector2 GetMousePosition()
    {
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
    }

    private Camera GetCanvasCamera()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return canvas.worldCamera;
    }

    public void ToggleFocused()
    {
        if (_isEntered && _focus >= 0)
            Toggle(_focus);
    }

    /// <summary>
    /// 패치 미리 보기 줄 (null이면 끄기), 못 넣는 모듈이면 빨갛게
    /// </summary>
    public void SetPatchPreview(string text, Func<ModuleModel, bool> canInstall = null)
    {
        _previewText = text;
        _canPreview = canInstall;
        _previewLocked = null;
        RefreshFocus();
    }

    /// <summary>
    /// 못 넣는 모듈에 패치 넣으려 할 때 미리 보기 줄 흔들기
    /// </summary>
    public void ShakePatchPreview(ModuleModel module)
    {
        var index = _run.Modules.IndexOf(module);
        if (index >= 0 && index < _cards.Count)
            _cards[index].ShakePreviewPatch();
    }

    /// <summary>
    /// 고른 모듈에 미리 보기 고정 (포커스가 빠져도 남음)
    /// </summary>
    public void LockPatchPreview(ModuleModel module)
    {
        _previewLocked = module;
        RefreshFocus();
    }

    private ModuleModel GetPreviewTarget()
    {
        if (_previewText == null)
            return null;

        if (_previewLocked != null)
            return _previewLocked;

        return _isEntered && _focus >= 0 && _focus < _run.Modules.Count ? _run.Modules[_focus] : null;
    }

    /// <summary>
    /// 무결성 수리: from부터 지금 값까지 1씩 올림
    /// </summary>
    public void PlayIntegrityUp(int from, Action onDone)
    {
        StartCoroutine(RiseIntegrity(from, onDone));
    }

    private IEnumerator RiseIntegrity(int from, Action onDone)
    {
        var to = _run.Player.CurrentIntegrity;
        SoundPlayer.Play(SoundPlayer.HEAL);

        for (var value = from; value <= to; value++)
        {
            _shownIntegrity = value;
            RefreshHeader();
            yield return new WaitForSecondsRealtime(RISE_STEP);
        }

        yield return new WaitForSecondsRealtime(RISE_HOLD);
        _shownIntegrity = -1;
        RefreshHeader();
        onDone?.Invoke();
    }

    private void RefreshHeader()
    {
        _headerText.text = BuildHeader(_run);
        FitHeader();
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
        var count = _run != null ? Mathf.Min(_cards.Count, _run.Modules.Count) : 0;
        var previewTarget = count > 0 ? GetPreviewTarget() : null;
        for (int i = 0; i < count; i++)
        {
            var module = _run.Modules[i];
            var isSell = module == _sellModule;
            _cards[i].SetState(isSelected: isSell, isFocused: _isEntered && i == _focus);
            _cards[i].SetSellCursor(isSell ? _sellCursor : -1);

            // 미리 보기 줄은 접혀 있어도 펴서 보여줌
            var hasPreview = module == previewTarget;
            if (_previewText != null)
                _cards[i].SetExpanded(!_collapsed.Contains(module) || isSell || hasPreview);
            _cards[i].SetPreviewPatch(hasPreview ? _previewText : null, _canPreview == null || _canPreview(module));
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
        var intColor = ColorUtility.ToHtmlStringRGB(ColorPalette.TextInt);
        var pwrColor = ColorUtility.ToHtmlStringRGB(ColorPalette.TextPwr);
        var player = run.Player;
        var data = DataLoader.GetProgramData(player.GetID());
        var name = data != null ? data.GetName() : player.GetID();
        var payload = (data != null ? data.payloadBonus : 0) + player.GetPayloadAdder();

        _builder.Clear();
        _builder.Append($"<size=130%><color=#{hl}>./{name}</color></size>\n");
        _builder.Append($"<color=#{dim}>PID {run.Pid}</color>\n\n");
        var integrity = _shownIntegrity >= 0 ? _shownIntegrity : player.CurrentIntegrity;
        _builder.Append($"<color=#{intColor}>{UIText.Get(_INTEGRITY)}{COL_VALUE}{integrity} / {player.MaxIntegrity}</color>");
        if (_shownIntegrity >= 0)
            _builder.Append($"  <color=#{ColorUtility.ToHtmlStringRGB(RISE_COLOR)}>{RISE_ARROW}</color>");
        _builder.Append('\n');
        _builder.Append($"<color=#{pwrColor}>{UIText.Get(_PAYLOAD)}{COL_VALUE}{(payload >= 0 ? "+" : string.Empty)}{payload}</color>\n\n");
        _builder.Append($"<color=#{dim}>{UIText.Get(_MODULES)} ({run.Modules.Count}/{GameConstants.MaxModuleCount})</color>");

        return _builder.ToString();
    }
}
