using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 노드 화면 (전투 사이마다)
/// 왼쪽 지금 프로그램 상태와 모듈, 오른쪽 위 traceroute와 다음 타겟, 오른쪽 아래 상점
/// 방향키로 칸 이동, Enter/Space로 실행 (해킹 시작은 확인 창)
/// </summary>
public class SectorEntryView : MonoBehaviour
{
    private enum FOCUS
    {
        PROGRAM,
        SHOP_0,
        SHOP_1,
        SHOP_2,
        UNINSTALL,
        REROLL,
        START,
    }

    private const string _NODE_BATTLE = "node_battle";
    private const string _NODE_BOSS = "node_boss";
    private const string _NEXT_TARGET = "next_target";
    private const string _INTEGRITY = "integrity_short";
    private const string _REWARD = "reward";
    private const string _GIMMICK = "gimmick";
    private const string _BOSS = "boss";
    private const string _SHOP = "shop";
    private const string _UNINSTALL = "uninstall";
    private const string _UNINSTALL_DESC = "uninstall_desc";
    private const string _REROLL = "reroll";
    private const string _REROLL_DESC = "reroll_desc";
    private const string PRICE_FORMAT = "{0} CR";
    private const string _OWNED_CR = "owned_cr";
    private const string _START_BATTLE = "start_battle";
    private const string _START_BOSS = "start_boss";

    private const string TRACE_HEADER = "$ traceroute aegis.core";
    private const string HIDDEN_HOP = "* * *";
    private const string GIMMICK_HIDDEN = "???";
    private const string TRACE_SKIP = "  ...";

    // traceroute는 현재 섹터 앞뒤만 (아래가 잘리지 않게)
    private const int TRACE_BEFORE = 1;
    private const int TRACE_AFTER = 1;

    // traceroute 열 위치 (폰트가 고정폭이 아니라 pos 태그로 맞춤)
    private const string COL_NAME = "<pos=12%>";
    private const string COL_STATE = "<pos=64%>";

    // 해킹 시작 라벨 깜빡임
    private const float BLINK_SPEED = 3f;
    private const float BLINK_MIN_ALPHA = 0.4f;

    [SerializeField] private GameObject _root;
    [SerializeField] private ProgramPanelView _programPanel;
    [SerializeField] private ModuleInfoView _moduleInfo;

    [Header("Text")]
    [SerializeField] private TMP_Text _traceText;
    [SerializeField] private TMP_Text _targetText;
    [SerializeField] private TMP_Text _shopTitle;
    [SerializeField] private TMP_Text _creditText;

    [Header("Shop")]
    [SerializeField] private ShopItemView[] _shopItems;   // 모듈, 패치, 수리
    [SerializeField] private ShopItemView _uninstallItem;
    [SerializeField] private ShopItemView _rerollItem;

    [Header("Button")]
    [SerializeField] private Button _enterButton;
    [SerializeField] private TMP_Text _enterLabel;
    [SerializeField] private Outline _enterOutline;

    /// <summary>
    /// 상점 칸 번호
    /// </summary>
    public event Action<int> OnBuy;
    public event Action OnUninstall;
    public event Action OnReroll;

    /// <summary>
    /// 해킹 시작 버튼 (확인 창 띄울 곳에서 받음)
    /// </summary>
    public event Action OnStartRequested;

    public bool IsOpen => _root.activeSelf;

    private Action _onEnter;
    private FOCUS _focus = FOCUS.START;

    private readonly StringBuilder _builder = new();

    private void Awake()
    {
        _enterButton.onClick.AddListener(() => OnStartRequested?.Invoke());
        PointerInput.GetOrAdd(_enterButton.gameObject).OnEnter += () => SetFocus(FOCUS.START);

        for (int i = 0, iMax = _shopItems.Length; i < iMax; i++)
        {
            var index = i;
            _shopItems[i].OnHover += () => SetFocus(FOCUS.SHOP_0 + index);
            _shopItems[i].OnClick += () => OnBuy?.Invoke(index);
        }

        _uninstallItem.OnHover += () => SetFocus(FOCUS.UNINSTALL);
        _programPanel.FocusChanged += RefreshModuleInfo;
        _uninstallItem.OnClick += () => OnUninstall?.Invoke();
        _rerollItem.OnHover += () => SetFocus(FOCUS.REROLL);
        _rerollItem.OnClick += () => OnReroll?.Invoke();
        _moduleInfo.OnBadgeClick += ToggleInfo;

        _root.SetActive(false);
    }

    /// <param name="enemies">다음 전투 적 (비어 있으면 ???)</param>
    /// <param name="hasGimmick">방해가 걸린 섹터면 ??? 표시</param>
    public void Show(int sector, int nodeIndex, IReadOnlyList<EnemyData> enemies, int rewardChips, bool hasGimmick, Action onEnter)
    {
        _onEnter = onEnter;

        var isBoss = nodeIndex == RunFlow.BOSS_NODE_INDEX;
        _traceText.text = BuildTrace(sector, nodeIndex);
        _targetText.text = BuildTarget(enemies, rewardChips, isBoss, hasGimmick);
        _enterLabel.text = UIText.Get(isBoss ? _START_BOSS : _START_BATTLE);
        _shopTitle.text = UIText.Get(_SHOP);

        _root.SetActive(true);
        SetFocus(FOCUS.START);
    }

    /// <summary>
    /// 구매, 새로고침 후 다시 그림 (왼쪽 프로그램 상태도 같이)
    /// </summary>
    /// <param name="canApply">돈 말고 다른 이유로 못 사는지 (무결성 가득 찬 수리 등)</param>
    /// <param name="canReroll">산 칸이 있고 돈이 되는지</param>
    public void RefreshShop(IReadOnlyList<RunOffer> offers, RunState run, Func<RunOffer, bool> canApply, bool canReroll)
    {
        _programPanel.Refresh(run);
        _creditText.text = string.Format(UIText.Get(_OWNED_CR), run.Chips);

        for (int i = 0, iMax = _shopItems.Length; i < iMax; i++)
        {
            var offer = i < offers.Count ? offers[i] : null;
            _shopItems[i].SetOffer(offer, offer != null && run.Chips >= offer.Price && canApply(offer));
        }

        // 언인스톨은 고정 기능 (모듈, 패치 판매)
        _uninstallItem.SetText($"{UIText.Get(_UNINSTALL)}\n<size=75%>{UIText.Get(_UNINSTALL_DESC)}</size>", run.Modules.Count > 0);
        var rerollPrice = string.Format(PRICE_FORMAT, GameConstants.ShopRerollPrice);
        _rerollItem.SetText($"{UIText.Get(_REROLL)}  <b>{rerollPrice}</b>\n<size=75%>{UIText.Get(_REROLL_DESC)}</size>", canReroll);

        RefreshModuleInfo();
    }

    public void Hide()
    {
        _moduleInfo.Clear();
        _root.SetActive(false);
        _onEnter = null;
    }

    /// <summary>
    /// 못 사는 칸 눌렀을 때
    /// </summary>
    public void DenyItem(int index)
    {
        if (index >= 0 && index < _shopItems.Length)
            _shopItems[index].Deny();
    }

    public void DenyUninstall()
    {
        _uninstallItem.Deny();
    }

    public void DenyReroll()
    {
        _rerollItem.Deny();
    }

    /// <summary>
    /// 확인 창에서 예 누르면
    /// </summary>
    public void StartBattle()
    {
        var onEnter = _onEnter;
        Hide();
        onEnter?.Invoke();
    }

    #region Input

    public void OnVertical(int direction)
    {
        if (!_root.activeSelf)
            return;

        if (_focus == FOCUS.PROGRAM)
        {
            _programPanel.MoveFocus(direction);
            return;
        }

        // 아래(1): 상점 → 언인스톨/새로고침 → 해킹 시작, 위(-1): 반대
        if (direction > 0)
        {
            if (_focus == FOCUS.SHOP_2)
                SetFocus(FOCUS.REROLL);
            else if (_focus <= FOCUS.SHOP_1)
                SetFocus(FOCUS.UNINSTALL);
            else if (_focus == FOCUS.UNINSTALL || _focus == FOCUS.REROLL)
                SetFocus(FOCUS.START);
        }
        else
        {
            if (_focus == FOCUS.START)
                SetFocus(FOCUS.UNINSTALL);
            else if (_focus == FOCUS.UNINSTALL)
                SetFocus(FOCUS.SHOP_0);
            else if (_focus == FOCUS.REROLL)
                SetFocus(FOCUS.SHOP_2);
        }
    }

    public void OnHorizontal(int direction)
    {
        if (!_root.activeSelf)
            return;

        // 패널 안에서는 좌우로 접기/펴기
        if (_focus == FOCUS.PROGRAM)
        {
            if (_programPanel.IsEntered)
                _programPanel.SetFocusedExpanded(direction > 0);
            else if (direction > 0)
                SetFocus(FOCUS.SHOP_0);
            return;
        }

        if (direction < 0)
        {
            if (_focus == FOCUS.SHOP_0 || _focus == FOCUS.UNINSTALL || _focus == FOCUS.START)
                SetFocus(FOCUS.PROGRAM);
            else if (_focus <= FOCUS.SHOP_2 || _focus == FOCUS.REROLL)
                SetFocus(_focus - 1);
        }
        else if (_focus < FOCUS.SHOP_2 || _focus == FOCUS.UNINSTALL)
        {
            SetFocus(_focus + 1);
        }
    }

    /// <summary>
    /// Enter, Space
    /// </summary>
    public void Activate(bool isEnter)
    {
        if (!_root.activeSelf)
            return;

        switch (_focus)
        {
            case FOCUS.PROGRAM:
                // 밖: Enter/Space로 들어감, 안: Space 접기/펴기, Enter 나옴
                if (!_programPanel.IsEntered)
                {
                    _programPanel.Enter();
                    SoundPlayer.Play(SoundPlayer.SELECT);
                }
                else if (isEnter)
                {
                    _programPanel.Exit();
                    SoundPlayer.Play(SoundPlayer.SELECT);
                }
                else
                {
                    _programPanel.ToggleFocused();
                }
                break;

            case FOCUS.UNINSTALL:
                OnUninstall?.Invoke();
                break;

            case FOCUS.REROLL:
                OnReroll?.Invoke();
                break;

            case FOCUS.START:
                OnStartRequested?.Invoke();
                break;

            default:
                OnBuy?.Invoke(_focus - FOCUS.SHOP_0);
                break;
        }
    }

    /// <summary>
    /// [i] 포커스된 모듈 설명 열기/닫기 (상점 모듈 카드, 왼쪽 패널 모듈)
    /// </summary>
    public void ToggleInfo()
    {
        if (!_root.activeSelf)
            return;

        if (_moduleInfo.IsOpen)
        {
            _moduleInfo.Close();
            RefreshModuleInfo();
            return;
        }

        if (!TryUpdateInfo(open: true))
            SoundPlayer.Play(SoundPlayer.ERROR);
    }

    /// <summary>
    /// ESC, 패널 안에 들어가 있으면 나오기만
    /// </summary>
    public bool Cancel()
    {
        if (!_root.activeSelf || !_programPanel.IsEntered)
            return false;

        _programPanel.Exit();
        return true;
    }

    #endregion

    private void Update()
    {
        if (!_root.activeSelf)
            return;

        var t = (Mathf.Sin(Time.unscaledTime * BLINK_SPEED) + 1f) * 0.5f;
        var color = _enterLabel.color;
        color.a = Mathf.Lerp(BLINK_MIN_ALPHA, 1f, t);
        _enterLabel.color = color;
    }

    private void SetFocus(FOCUS focus)
    {
        _focus = focus;

        _programPanel.SetPanelFocus(focus == FOCUS.PROGRAM);

        for (int i = 0, iMax = _shopItems.Length; i < iMax; i++)
        {
            _shopItems[i].SetFocus(focus == FOCUS.SHOP_0 + i);
        }

        _uninstallItem.SetFocus(focus == FOCUS.UNINSTALL);
        _rerollItem.SetFocus(focus == FOCUS.REROLL);
        _enterOutline.effectColor = focus == FOCUS.START ? ColorPalette.Highlightened : ColorPalette.Selected;

        RefreshModuleInfo();
    }

    // 포커스가 바뀌면 창이 열려 있으면 내용을, 닫혀 있으면 [i] 배지 위치를 바꿈
    private void RefreshModuleInfo()
    {
        if (!_root.activeSelf || !TryUpdateInfo(_moduleInfo.IsOpen))
            _moduleInfo.Clear();
    }

    /// <summary>
    /// 왼쪽 패널 안 포커스 모듈만 (상점은 팩이라 미리 볼 모듈이 없음)
    /// </summary>
    /// <param name="open">창을 열지, false면 배지만</param>
    private bool TryUpdateInfo(bool open)
    {
        if (_focus != FOCUS.PROGRAM || !_programPanel.TryGetFocused(out var module, out var card))
            return false;

        if (open)
            _moduleInfo.Show(module.Command.Data, module.InstalledPatches, card);
        else
            _moduleInfo.ShowBadge(card);
        return true;
    }

    #region Text

    // 지난 홉은 흐리게, 현재 홉은 칸 트리까지, 남은 홉은 가림 (마지막 목적지만 보임)
    private string BuildTrace(int sector, int nodeIndex)
    {
        var dim = Hex(ColorPalette.TextLabel);
        var hl = Hex(ColorPalette.Highlightened);
        var ok = Hex(ColorPalette.Selected);

        _builder.Clear();
        _builder.Append($"<color=#{dim}>{TRACE_HEADER}</color>\n\n");

        // 현재 섹터 앞뒤만 보여주고 나머지는 ... (마지막 목적지는 항상)
        var first = Mathf.Max(1, sector - TRACE_BEFORE);
        var last = Mathf.Min(GameConstants.TotalSectors - 1, sector + TRACE_AFTER);

        if (first > 1)
            _builder.Append($"<color=#{dim}>{TRACE_SKIP}</color>\n");

        for (int i = first; i <= GameConstants.TotalSectors; i++)
        {
            if (i > last && i < GameConstants.TotalSectors)
            {
                if (i == last + 1)
                    _builder.Append($"<color=#{dim}>{TRACE_SKIP}</color>\n");
                continue;
            }

            var data = DataLoader.GetSectorData(i);
            var name = data != null ? data.GetName() : string.Empty;
            var isLast = i == GameConstants.TotalSectors;

            if (i < sector)
            {
                _builder.Append($"<color=#{dim}> {i:00}{COL_NAME}{name}</color>{COL_STATE}<color=#{ok}>[HACKED]</color>\n");
            }
            else if (i == sector)
            {
                _builder.Append($"<color=#{hl}>>{i:00}{COL_NAME}{name}</color>\n");
                AppendNodes(nodeIndex, dim, hl, ok);
            }
            else if (isLast)
            {
                _builder.Append($" {i:00}{COL_NAME}{name}{COL_STATE}<color=#{hl}>[KEY]</color>\n");
            }
            else
            {
                _builder.Append($"<color=#{dim}> {i:00}{COL_NAME}{HIDDEN_HOP}</color>\n");
            }
        }

        return _builder.ToString();
    }

    private void AppendNodes(int nodeIndex, string dim, string hl, string ok)
    {
        for (int i = 0; i < RunFlow.NODES_PER_SECTOR; i++)
        {
            var branch = i == RunFlow.NODES_PER_SECTOR - 1 ? "└─" : "├─";
            var isBoss = i == RunFlow.BOSS_NODE_INDEX;
            var label = isBoss ? UIText.Get(_NODE_BOSS) : $"{UIText.Get(_NODE_BATTLE)} {i + 1}";

            if (i < nodeIndex)
                _builder.Append($"<color=#{dim}>{COL_NAME}{branch} {label}</color>{COL_STATE}<color=#{ok}>[HACKED]</color>\n");
            else if (i == nodeIndex)
                _builder.Append($"<color=#{hl}>{COL_NAME}{branch} {label}{COL_STATE}[NEXT]</color>\n");
            else
                _builder.Append($"<color=#{dim}>{COL_NAME}{branch} {label}{COL_STATE}[LOCKED]</color>\n");
        }
    }

    private string BuildTarget(IReadOnlyList<EnemyData> enemies, int rewardChips, bool isBoss, bool hasGimmick)
    {
        var dim = Hex(ColorPalette.TextLabel);
        var hl = Hex(ColorPalette.Highlightened);

        _builder.Clear();
        _builder.Append($"<color=#{dim}>{UIText.Get(_NEXT_TARGET)}</color>");
        if (isBoss)
            _builder.Append($"   <color=#FF6B6B>[{UIText.Get(_BOSS)}]</color>");
        _builder.Append("\n\n");

        if (enemies == null || enemies.Count == 0)
        {
            _builder.Append($"<size=130%>{GIMMICK_HIDDEN}</size>\n");
        }
        else
        {
            for (int i = 0, iMax = enemies.Count; i < iMax; i++)
            {
                var enemy = enemies[i];
                _builder.Append($"<size=130%><color=#{hl}>{enemy.GetName()}</color></size>   ");
                _builder.Append($"{UIText.Get(_INTEGRITY)} {enemy.defaultMaxIntegrity}\n");
            }
        }

        _builder.Append($"\n{UIText.Get(_REWARD)}  <color=#{hl}>+{rewardChips} CR</color>");

        if (hasGimmick)
            _builder.Append($"\n{UIText.Get(_GIMMICK)}  <color=#FF6B6B>{GIMMICK_HIDDEN}</color>");

        return _builder.ToString();
    }

    private static string Hex(Color color)
    {
        return ColorUtility.ToHtmlStringRGB(color);
    }

    #endregion
}
