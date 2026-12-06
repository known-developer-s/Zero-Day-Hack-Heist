using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 화면 (레이어 판, 레이어 선택, 내 타이밍 모듈 선택, 주사위)
/// </summary>
public class BattleView : MonoBehaviour
{
    // 텍스트 키
    private const string _ROUND = "battle_round";
    private const string _STEP_LAYER = "battle_step_layer";
    private const string _STEP_REVEAL = "battle_step_reveal";
    private const string _CLOCK = "battle_clock";
    private const string _DODGE = "battle_dodge";
    private const string _LAYER_HINT = "battle_layer_hint";
    private const string _FUMBLE_VALUE = "battle_fumble_value";
    private const string _FUMBLE = "battle_fumble";
    private const string _ROLE_ATTACKER = "battle_role_attacker";
    private const string _ROLE_DEFENDER = "battle_role_defender";
    private const string HINT_COLOR = "#6E947D";
    private const string FOCUS_COLOR = "#FFCC4D";
    private const string _ROLL_HINT = "battle_roll_hint";
    private const string _DISTANCE = "battle_distance";
    private const string _ATTACK = "battle_attack";
    private const string _SUPPORT = "battle_support";
    private const string _COOLDOWN = "battle_cooldown";
    private const string _OVER_CLOCK = "battle_over_clock";
    private const string _PANEL_TITLE = "battle_panel_title";
    private const string _AVAILABLE_CLOCK = "battle_available_clock";
    private const string _CONFIRM_EMPTY = "battle_confirm_empty";
    private const string _AUTO = "battle_auto";
    private const string _RANDOM = "battle_random";
    private const string _EXECUTE = "battle_execute";
    private const string _TIMING = "battle_timing";
    private const string _PICK_TARGET = "battle_pick_target";
    private const string _ENEMY_TOTAL = "battle_enemy_total";
    private const string _ENEMY_USE = "battle_enemy_use";
    private const string _TARGET = "battle_target";
    private const string _NEXT_HINT = "battle_next_hint";
    private const string _INITIATIVE = "battle_initiative";
    private const string _INITIATIVE_REROLL = "battle_initiative_reroll";
    private const string _INITIATIVE_SUB = "battle_initiative_sub";
    private const string _ROLE_ATTACK = "battle_role_attack";
    private const string _ROLE_DODGE = "battle_role_dodge";
    private const string _ATTACK_TARGET = "battle_attack_target";
    private const string _DODGE_TARGET = "battle_dodge_target";
    private const string _DICE_DODGE = "dice_dodge";
    private const string _FX_MISS = "fx_miss";
    private const string _FX_DODGE = "fx_dodge";
    private const string _FX_FUMBLE = "fx_fumble";
    private const string _FX_CRIT = "fx_crit";
    private const string _DICE_HIT = "dice_hit";
    private const string _DICE_MISS = "dice_miss";
    private const string _DICE_CRIT = "dice_crit";
    private const string _DICE_CRASH = "dice_crash";
    private const string _LOG_ROUND = "log_round_start";
    private const string _LOG_FUMBLE = "log_fumble";
    private const string _ROLE_SUPPORT = "battle_role_support";
    private const string _ROLE_TARGET = "battle_role_target";
    private const string _DICE_SUPPORT_OK = "dice_support_ok";
    private const string _DICE_DODGE_FUMBLE = "dice_dodge_fumble";
    private const string _STUN = "battle_stun";
    private const string _SUPPORT_FAIL = "dice_support_fail";
    private const string _SUPPORT_ARROW = "dice_support_arrow";
    private const string _VS = "dice_vs";
    private const string _LOG_NO_TARGET = "log_no_target";
    private const string _LOG_SUPPORT_SELF = "log_support_self";
    private const string _LOG_SUPPORT_TARGET = "log_support_target";
    private const string _LOG_ATTACK_TRY = "log_attack_try";
    private const string _LOG_DAMAGE = "log_damage";
    private const string _LOG_DODGE = "log_dodge";
    private const string _LOG_DAMAGE_AMOUNT = "log_damage_amount";
    private const string _LOG_FUMBLE_TAIL = "log_fumble_tail";
    private const string _LOG_SPECIAL = "log_special";
    private const string _LOG_SUCCESS = "log_result_success";
    private const string _LOG_FAIL = "log_result_fail";
    private const string _REVEAL = "battle_reveal";
    private const string _ROUND_START = "battle_round_start";
    private const string _ROUND_END = "battle_round_end";
    private const float REVEAL_HOLD = 0.6f;
    private const float ROUND_HOLD = 0.45f;
    private const string STUN_COLOR = "#FF5A4A";

    private const string DOT = "  |  ";
    private const string ARROW_OPEN = "<";
    private const string ARROW_CLOSED = ">";
    private const float DISABLED_ALPHA = 0.35f;

    // 랜덤 레이어 연출
    private const int SPIN_STEPS = 12;
    private const float SPIN_START = 0.04f;
    private const float SPIN_GROW = 0.012f;
    private const float SPIN_HOLD = 0.35f;

    // 패널, 실행 거부 연출
    private const float PANEL_SPEED = 12f;
    private const float PANEL_MARGIN = 20f;

    // 레인 높이에서 뺀 노드 여백, 최대 크기
    private const float NODE_MARGIN = 24f;
    private const float NODE_MAX = 120f;
    private const float SHAKE_TIME = 0.3f;
    private const float SHAKE_POWER = 10f;
    private const float DENY_SHOW = 1.5f;

    [Header("Field")]
    [Tooltip("0번이 L1, 위로 갈수록 높은 레이어")]
    [SerializeField] private LaneView[] _lanes;
    [SerializeField] private RectTransform _field;
    [SerializeField] private NodeView _playerNode;
    [SerializeField] private NodeView _enemyNodeTemplate;
    [SerializeField] private float _enemyNodeGap = 190f;
    [SerializeField] private TMP_Text _stepText;

    [Header("Module Panel (왼쪽에서 나오는 장착 모듈)")]
    [SerializeField] private RectTransform _panel;
    [SerializeField] private Button _panelToggle;
    [SerializeField] private TMP_Text _panelArrow;
    [SerializeField] private TMP_Text _panelTitle;
    [SerializeField] private TMP_Text _slotInfo;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _cardRoot;
    [SerializeField] private float _panelOpenX = 0f;
    [SerializeField] private float _panelClosedX = -600f;

    [Tooltip("오른쪽 적 정보 패널 (레이어 고를 때만), 적 자세히 팝업")]
    [SerializeField] private EnemyInfoPanelView _enemyPanel;

    [Header("Bottom")]
    [SerializeField] private TMP_Text _clockTitle;
    [SerializeField] private ClockMeterView _clockMeter;
    [SerializeField] private TMP_Text _hint;

    [Header("Layer Step")]
    [SerializeField] private GameObject _layerStep;
    [SerializeField] private TMP_Text _clockLabel;
    [SerializeField] private TMP_Text _clockValue;
    [SerializeField] private TMP_Text _accLabel;
    [SerializeField] private TMP_Text _accValue;
    [SerializeField] private TMP_Text _dodgeLabel;
    [SerializeField] private TMP_Text _dodgeValue;
    [SerializeField] private Button _layerRandom;
    [SerializeField] private TMP_Text _layerRandomLabel;

    [Header("Module Step")]
    [SerializeField] private GameObject _moduleStep;
    [SerializeField] private TMP_Text _denyText;
    [SerializeField] private Button _execute;
    [SerializeField] private Image _executeBackground;
    [SerializeField] private Outline _executeFrame;
    [SerializeField] private TMP_Text _executeLabel;
    [SerializeField] private Button _moduleAuto;
    [SerializeField] private Image _autoBackground;
    [SerializeField] private Outline _autoFrame;
    [SerializeField] private TMP_Text _moduleAutoLabel;

    [Header("Button Color")]
    [SerializeField] private Color _buttonIdle = new(0.059f, 0.051f, 0.055f, 1f);
    [SerializeField] private Color _executeColor = new(0.91f, 1f, 0.227f, 1f);
    [SerializeField] private Color _executeFocusText = new(0.078f, 0.067f, 0.075f, 1f);
    [SerializeField] private Color _executeDenyColor = new(0.878f, 0.353f, 0.275f, 1f);
    [SerializeField] private Color _autoColor = new(0.427f, 0.392f, 0.412f, 1f);
    [SerializeField] private Color _autoFocusColor = new(0.91f, 1f, 0.227f, 1f);

    [Header("Target Box")]
    [SerializeField] private Color _targetAllyColor = new(0.478f, 0.655f, 0.851f, 1f);
    [SerializeField] private Color _targetEnemyColor = new(0.878f, 0.353f, 0.275f, 1f);

    [Header("Presentation")]
    [SerializeField] private DiceRollView _dice;
    [SerializeField] private InitiativeRollView _initiative;
    [SerializeField] private ActionPreviewView _preview;
    [SerializeField] private AttackFxView _attackFx;

    [Header("Layer Banner")]
    [SerializeField] private GameObject _layerBanner;
    [SerializeField] private CanvasGroup _layerBannerGroup;
    [SerializeField] private TMP_Text _layerBannerText;

    [Header("Status (콘솔 양옆)")]
    [SerializeField] private GameObject _statusRoot;
    [SerializeField] private RectTransform _logWindow;
    [SerializeField] private float _logNormalInset = 24f;
    [SerializeField] private float _logBattleInset = 500f;
    [SerializeField] private TMP_Text _playerName;
    [SerializeField] private TMP_Text _playerIntegrity;
    [SerializeField] private RectTransform _playerBar;
    [SerializeField] private TMP_Text _enemyTitle;
    [SerializeField] private TMP_Text _enemyIntegrity;
    [SerializeField] private RectTransform _enemyBar;

    [Header("Lane Color")]
    [SerializeField] private Color _laneNumber = new(0.29f, 0.247f, 0.271f, 1f);
    [SerializeField] private Color _laneLine = new(0.149f, 0.129f, 0.141f, 1f);
    [SerializeField] private Color _laneSelected = new(0.925f, 0.902f, 0.863f, 1f);
    [SerializeField] private Color _laneSelectedBg = new(0.102f, 0.086f, 0.098f, 1f);

    private BattleManager _manager;
    private RunHudView _hud;

    private int _selectedLayer = GameConstants.MinLayer;
    // 레이어 고를 때 L1 아래로 내리면 랜덤 버튼
    private bool _isRandomFocused;

    // 레이어 차례 배너 (자동으로 사라짐, Space로 넘김)
    private const float BANNER_FADE = 0.1f;
    private const float BANNER_HOLD = 0.45f;
    private bool _isBannerPlaying;
    private bool _isBannerSkipped;
    private System.Action _afterBanner;
    private readonly Queue<(string text, float hold)> _bannerQueue = new();
    private bool _isSpinning;
    private bool _isModuleStep;
    private bool _isPanelOpen;
    private RoundPhase _lastPhase;

    // 고른 모듈과 대상
    private readonly List<ModulePick> _picks = new();
    private ModulePick _targeting;
    private readonly List<ProgramModel> _candidates = new();
    private int _targetFocus;

    private readonly List<ModuleCardView> _cards = new();
    private readonly List<CommandModel> _cardCommands = new();
    private int _focus;

    private readonly List<NodeView> _enemyNodes = new();
    private readonly Dictionary<ProgramModel, NodeView> _nodes = new();

    private Coroutine _denyRoutine;

    // 라운드 시작 띠 끝나고 레이어 고르기 보여줌 (적 패널, 고른 레인 파랑)
    private bool _isLayerReady;

    // 대상 없는 모듈 카드 흔들기
    private Coroutine _cardShakeRoutine;
    private RectTransform _shakingCard;
    private Vector2 _shakeOrigin;
    private readonly StringBuilder _builder = new();

    private RoundController Round => _manager.RoundController;

    /// <summary>
    /// 레이어 선택, 내 타이밍, 적 모듈 확인 중에만 키 입력 받음
    /// </summary>
    public bool IsInputActive => _manager != null && _manager.IsBattleRunning && !_isSpinning
        && (IsRollWaiting || _preview.IsOpen || Round.Phase == RoundPhase.LAYER_SELECT || _isModuleStep);

    private bool IsRollWaiting => _dice.IsWaiting || _initiative.IsWaiting;

    #region Initialization

    public void Initialize(BattleManager manager, RunHudView hud)
    {
        _manager = manager;
        _hud = hud;

        Round.OnPhaseChanged += HandlePhaseChanged;
        Round.OnInitiativeRolled += HandleInitiative;
        Round.OnLayerStarted += HandleLayerStarted;
        Round.OnRoundEnded += HandleRoundEnded;
        _manager.OnAttackResolved += HandleAttack;
        _manager.OnSupportResolved += HandleSupport;
        _manager.OnFumbled += HandleFumbled;
        _manager.IsPresenting = () => _isBannerPlaying || _dice.IsPlaying || _initiative.IsPlaying || _preview.IsOpen || _attackFx.IsPlaying;

        for (int i = 0, iMax = _lanes.Length; i < iMax; i++)
        {
            var layer = i + 1;
            _lanes[i].OnClick += () => ClickLane(layer);
            _lanes[i].OnHover += () => HoverLane(layer);
        }

        _layerRandom.onClick.AddListener(RandomLayer);
        _moduleAuto.onClick.AddListener(AutoModules);
        _execute.onClick.AddListener(Execute);
        PointerInput.GetOrAdd(_execute.gameObject).OnEnter += () => FocusButton(isAuto: false);
        PointerInput.GetOrAdd(_moduleAuto.gameObject).OnEnter += () => FocusButton(isAuto: true);
        _panelToggle.onClick.AddListener(TogglePanel);
        _playerNode.OnClick += () => ClickNode(_playerNode);

        _enemyNodeTemplate.gameObject.SetActive(false);
        SetStaticTexts();
        ShowStep(layer: false, module: false);
    }

    private void SetStaticTexts()
    {
        _clockLabel.text = UIText.Get(_CLOCK);
        _accLabel.text = UIText.Get(_FUMBLE);
        _dodgeLabel.text = UIText.Get(_DODGE);
        _moduleAutoLabel.text = UIText.Get(_AUTO);
        _layerRandomLabel.text = UIText.Get(_RANDOM);
        _executeLabel.text = UIText.Get(_EXECUTE);
        _panelTitle.text = UIText.Get(_PANEL_TITLE);
        _clockTitle.text = UIText.Get(_AVAILABLE_CLOCK);
        _enemyTitle.text = UIText.Get(_ENEMY_TOTAL);
        _denyText.text = string.Empty;
        _hint.text = string.Empty;
        SetPanelOpen(false, instant: true);
    }

    private void OnEnable()
    {
        // 전투 중에는 콘솔을 줄이고 양옆에 상태 표시
        SetLogInset(_logBattleInset);
        _statusRoot.SetActive(true);
    }

    private void OnDisable()
    {
        SetLogInset(_logNormalInset);
        if (_statusRoot != null)
            _statusRoot.SetActive(false);

        // 띠 도는 중에 전투가 끝나면 코루틴이 끊겨서 다음 전투에 띠가 남음
        _bannerQueue.Clear();
        _afterBanner = null;
        _isBannerPlaying = false;
        if (_layerBanner != null)
            _layerBanner.SetActive(false);
    }

    private void SetLogInset(float inset)
    {
        if (_logWindow == null)
            return;

        _logWindow.offsetMin = new Vector2(inset, _logWindow.offsetMin.y);
        _logWindow.offsetMax = new Vector2(-inset, _logWindow.offsetMax.y);
    }

    private void OnDestroy()
    {
        if (_manager == null)
            return;

        Round.OnPhaseChanged -= HandlePhaseChanged;
        Round.OnInitiativeRolled -= HandleInitiative;
        Round.OnLayerStarted -= HandleLayerStarted;
        Round.OnRoundEnded -= HandleRoundEnded;
        _manager.OnAttackResolved -= HandleAttack;
        _manager.OnSupportResolved -= HandleSupport;
        _manager.OnFumbled -= HandleFumbled;
    }

    private void Update()
    {
        // 패널 슬라이드 (세로는 내 노드 옆에 붙음)
        var target = _isPanelOpen ? _panelOpenX : _panelClosedX;
        var pos = _panel.anchoredPosition;
        pos.y = GetPanelY();
        if (Mathf.Abs(pos.x - target) >= 0.5f)
            pos.x = Mathf.Lerp(pos.x, target, Time.deltaTime * PANEL_SPEED);
        _panel.anchoredPosition = pos;
    }

    #endregion

    #region Panel

    // 모듈 목록 위쪽을 내 노드 위쪽에 맞추고 화면 안으로
    private float GetPanelY()
    {
        var fieldTop = _field.anchoredPosition.y;
        var node = _playerNode.Rect;
        var nodeTop = fieldTop + node.anchoredPosition.y + node.rect.height * (1f - node.pivot.y);
        var parentHeight = ((RectTransform)_panel.parent).rect.height;
        var lowest = -(parentHeight - _panel.rect.height - PANEL_MARGIN);
        return Mathf.Clamp(nodeTop, lowest, fieldTop);
    }

    /// <summary>
    /// Tab, > 버튼
    /// </summary>
    public void TogglePanel()
    {
        if (_enemyPanel.IsDetailOpen)
            return;

        SetPanelOpen(!_isPanelOpen, instant: false);
    }

    // 적 팝업 떠 있으면 뒤는 안 먹고 Enter/Space로 닫기만
    private bool TryCloseDetail()
    {
        if (!_enemyPanel.IsDetailOpen)
            return false;

        _enemyPanel.CloseDetail();
        return true;
    }

    /// <summary>
    /// ESC: 대상 고르기 취소, 아니면 패널 넣기
    /// </summary>
    public bool TryCancel()
    {
        if (_enemyPanel.IsDetailOpen)
        {
            _enemyPanel.CloseDetail();
            return true;
        }

        // 주사위, 순서, 적 모듈 보여줄 때는 ESC 막음
        if (_dice.IsPlaying || _initiative.IsPlaying || _preview.IsOpen || _isBannerPlaying)
            return true;

        if (_targeting != null)
        {
            EndTargeting();
            RefreshModuleStep();
            return true;
        }

        if (!_isPanelOpen)
            return false;

        SetPanelOpen(false, instant: false);
        return true;
    }

    private void SetPanelOpen(bool isOpen, bool instant)
    {
        _isPanelOpen = isOpen;
        _panelArrow.text = isOpen ? ARROW_OPEN : ARROW_CLOSED;

        if (instant)
            _panel.anchoredPosition = new Vector2(isOpen ? _panelOpenX : _panelClosedX, _panel.anchoredPosition.y);
    }

    #endregion

    #region Phase

    private void HandlePhaseChanged(RoundPhase phase)
    {
        var lastPhase = _lastPhase;
        _lastPhase = phase;

        switch (phase)
        {
            case RoundPhase.LAYER_SELECT:
                EnterLayerStep();
                break;

            case RoundPhase.TURN_ACTION:
                SetTimingText(Round.CurrentLayer);
                StartCoroutine(EnterModuleStepAfterPresentation());
                break;

            case RoundPhase.ENEMY_TURN:
                ExitModuleStep();
                SetTimingText(Round.CurrentLayer);
                break;

            case RoundPhase.PROCESSING:
                // 레이어 고른 직후면 공개
                if (lastPhase == RoundPhase.LAYER_SELECT)
                    Reveal();
                break;

            case RoundPhase.IDLE:
                ExitModuleStep();
                ShowStep(layer: false, module: false);
                break;
        }

        RefreshStatus();
    }

    private void EnterLayerStep()
    {
        var player = _manager.GetPlayer();

        // 새 전투면 노드, 카드 새로
        if (Round.CurrentRound <= 1)
            BuildBattle(player);

        _selectedLayer = Mathf.Clamp(_selectedLayer, GameConstants.MinLayer, Round.MaxLayer);
        _isSpinning = false;
        _picks.Clear();
        EndTargeting();
        LayoutLanes();

        foreach (var node in _enemyNodes)
        {
            node.SetHidden(true);
            node.SetSub(string.Empty);
        }
        _playerNode.SetSub(string.Empty);

        SetStepText(_STEP_LAYER, UIText.Get(_LAYER_HINT));
        _isRandomFocused = false;
        _isLayerReady = false;
        ShowStep(layer: true, module: false);
        RefreshLayerStep();
        EnqueueBanner(UIText.Format(_ROUND_START, Round.CurrentRound), ROUND_HOLD);
        _hud.AddLog(UIText.Format(_LOG_ROUND, Round.CurrentRound));
        StartCoroutine(ShowLayerAfterBanner());
    }

    private IEnumerator ShowLayerAfterBanner()
    {
        yield return null;
        while (_isBannerPlaying)
            yield return null;

        if (Round.Phase != RoundPhase.LAYER_SELECT)
            yield break;

        _isLayerReady = true;
        _enemyPanel.SetOpen(true);
        RefreshLayerStep();
    }

    private void Reveal()
    {
        var player = _manager.GetPlayer();
        SetStepText(_STEP_REVEAL);
        ShowStep(layer: false, module: false);
        RefreshLanes(player.Combat.Layer, isSelecting: false);
        PlaceNodes(player.Combat.Layer, isRevealed: true);

        EnqueueBanner(UIText.Get(_REVEAL), REVEAL_HOLD);
    }

    // 같은 레이어 순서 주사위 끝나고 모듈 고르기
    private IEnumerator EnterModuleStepAfterPresentation()
    {
        yield return null;
        while (_isBannerPlaying || _initiative.IsPlaying || _dice.IsPlaying)
            yield return null;

        // 펌블이면 매니저가 턴 넘김
        if (Round.Phase != RoundPhase.TURN_ACTION || BattleManager.IsFumbled(Round.CurrentActor))
            yield break;

        _isModuleStep = true;
        _picks.Clear();
        EndTargeting();
        _focus = 0;
        _denyText.text = string.Empty;

        ShowStep(layer: false, module: true);
        SetPanelOpen(true, instant: false);
        RefreshModuleStep();
    }

    private void ExitModuleStep()
    {
        _isModuleStep = false;
        EndTargeting();
        ShowStep(layer: false, module: false);
    }

    private void ShowStep(bool layer, bool module)
    {
        _layerStep.SetActive(layer);
        _moduleStep.SetActive(module);

        // 적 정보 패널은 레이어 고를 때만 (라운드 시작 띠 끝난 뒤)
        _enemyPanel.SetOpen(layer && _isLayerReady);
    }

    private void SetStepText(string key, string hint = null)
    {
        _stepText.text = $"{UIText.Format(_ROUND, Round.CurrentRound)}{DOT}{UIText.Get(key)}";
        if (!string.IsNullOrEmpty(hint))
            _stepText.text += $"   <size=70%><color={HINT_COLOR}>{hint}</color></size>";
    }

    /// <summary>
    /// ROUND 2 | L4 테라헤르츠 타이밍
    /// </summary>
    private void SetTimingText(int layer)
    {
        _stepText.text = $"{UIText.Format(_ROUND, Round.CurrentRound)}{DOT}{GetTimingName(layer)}";
    }

    public static string GetTimingName(int layer)
    {
        return UIText.Format(_TIMING, layer);
    }

    #endregion

    #region Build

    private void BuildBattle(ProgramModel player)
    {
        // 노드
        _nodes.Clear();
        _playerNode.Bind(player, GetDisplayName(player));
        _nodes[player] = _playerNode;

        var enemies = _manager.GetEnemies();
        for (int i = 0, iMax = enemies.Count; i < iMax; i++)
        {
            var node = GetEnemyNode(i);
            node.gameObject.SetActive(true);
            node.Bind(enemies[i], GetDisplayName(enemies[i]));
            node.SetDead(false);
            _nodes[enemies[i]] = node;
        }
        for (int i = enemies.Count, iMax = _enemyNodes.Count; i < iMax; i++)
        {
            _enemyNodes[i].gameObject.SetActive(false);
        }
        _enemyPanel.Bind(enemies, GetDisplayName);

        // 장착 모듈 카드 (모듈 프리팹)
        ReleaseCards();
        var modules = player.Modules;
        for (int i = 0, iMax = modules.Count; i < iMax; i++)
        {
            var command = modules[i].Command;

            // TODO: 장비 타입 생기면 따로 표시 (고르지 않고 항상 적용)
            if (command.Data.type != CommandType.Attack && command.Data.type != CommandType.Support)
                continue;

            AddCard(modules[i]);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_cardRoot);
        _scroll.verticalNormalizedPosition = 1f;
    }

    private NodeView GetEnemyNode(int index)
    {
        while (_enemyNodes.Count <= index)
        {
            var node = Instantiate(_enemyNodeTemplate, _enemyNodeTemplate.transform.parent);
            var x = _enemyNodeTemplate.Rect.anchoredPosition.x + _enemyNodes.Count * _enemyNodeGap;
            node.Rect.anchoredPosition = new Vector2(x, node.Rect.anchoredPosition.y);
            node.OnClick += () => ClickNode(node);
            _enemyNodes.Add(node);
        }
        return _enemyNodes[index];
    }

    private void AddCard(ModuleModel module)
    {
        var card = PoolManager.Instance.GetModuleCard();
        card.transform.SetParent(_cardRoot, false);
        card.transform.SetAsLastSibling();
        card.Bind(module);

        // 순서가 바뀔 수 있어서 누를 때 위치를 찾음
        var input = PointerInput.GetOrAdd(card.gameObject);
        input.OnClick += () => ToggleCard(_cards.IndexOf(card));
        input.OnEnter += () => HoverCard(_cards.IndexOf(card));

        _cards.Add(card);
        _cardCommands.Add(module.Command);
    }

    private void ReleaseCards()
    {
        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            // 풀에서 재사용되니 붙인 입력 정리
            if (_cards[i].TryGetComponent<PointerInput>(out var input))
                Destroy(input);

            SetCardAlpha(_cards[i], 1f);
            PoolManager.Instance.ReleaseModuleCard(_cards[i]);
        }
        _cards.Clear();
        _cardCommands.Clear();
    }

    private static void SetCardAlpha(ModuleCardView card, float alpha)
    {
        if (!card.TryGetComponent<CanvasGroup>(out var group))
            group = card.gameObject.AddComponent<CanvasGroup>();
        group.alpha = alpha;
    }

    #endregion

    #region Layer Step

    private void RefreshLayerStep()
    {
        RefreshLanes(_isLayerReady ? _selectedLayer : -1, isSelecting: true);
        PlaceNodes(_selectedLayer, isRevealed: false);

        _clockValue.text = _selectedLayer.ToString();
        _accValue.text = DamageCalculator.GetFumbleMax(_selectedLayer).ToString();
        _dodgeValue.text = DamageCalculator.GetDodgeTarget(_selectedLayer).ToString();
        _clockMeter.Set(_selectedLayer, 0);
        _hint.text = string.Empty;
        RefreshRandomFocus();
        _slotInfo.text = string.Empty;

        // 고른 레이어 클럭으로 쓸 수 있는 모듈만 밝게
        var adder = _manager.GetPlayer().GetClockCostAdder();
        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            var isUsable = _cardCommands[i].GetClockCost(adder) <= _selectedLayer;
            _cards[i].SetState(isSelected: false, isFocused: false);
            _cards[i].SetTarget(null, Color.clear);
            SetCardAlpha(_cards[i], isUsable ? 1f : DISABLED_ALPHA);
        }
    }

    private void ClickLane(int layer)
    {
        if (Round.Phase != RoundPhase.LAYER_SELECT || _isSpinning || layer > Round.MaxLayer)
            return;

        _selectedLayer = layer;
        _isRandomFocused = false;
        RefreshLayerStep();
        ConfirmLayer();
    }

    // 마우스 올린 레인으로 미리 옮겨봄 (확정은 클릭)
    private void HoverLane(int layer)
    {
        if (Round.Phase != RoundPhase.LAYER_SELECT || _isSpinning || layer > Round.MaxLayer || (layer == _selectedLayer && !_isRandomFocused))
            return;

        _selectedLayer = layer;
        _isRandomFocused = false;
        RefreshLayerStep();
        SoundPlayer.Play(SoundPlayer.TYPE);
    }

    private void RandomLayer()
    {
        if (Round.Phase != RoundPhase.LAYER_SELECT || _isSpinning)
            return;

        StartCoroutine(SpinLayer());
    }

    // 레인을 빠르게 훑다가 느려지면서 멈춤
    private IEnumerator SpinLayer()
    {
        _isSpinning = true;
        _isRandomFocused = false;
        var wait = SPIN_START;

        for (int i = 0; i < SPIN_STEPS; i++)
        {
            _selectedLayer = Random.Range(GameConstants.MinLayer, Round.MaxLayer + 1);
            RefreshLayerStep();
            SoundPlayer.Play(SoundPlayer.TYPE);
            yield return new WaitForSeconds(wait);
            wait += SPIN_GROW;
        }

        SoundPlayer.Play(SoundPlayer.SELECT);
        yield return new WaitForSeconds(SPIN_HOLD);

        _isSpinning = false;
        if (Round.Phase == RoundPhase.LAYER_SELECT)
            _manager.SelectLayer(_selectedLayer, isRandom: true);
    }

    private void ConfirmLayerOrRandom()
    {
        if (_isRandomFocused)
            RandomLayer();
        else
            ConfirmLayer();
    }

    // 랜덤 버튼 포커스 표시 (포커스면 레인 선택 표시 끔)
    private void RefreshRandomFocus()
    {
        var label = UIText.Get(_RANDOM);
        _layerRandomLabel.text = _isRandomFocused ? $"<color={FOCUS_COLOR}>> {label} <</color>" : label;

        if (_isRandomFocused)
            RefreshLanes(0, isSelecting: true);
    }

    private void ConfirmLayer()
    {
        if (Round.Phase != RoundPhase.LAYER_SELECT || _isSpinning)
            return;

        SoundPlayer.Play(SoundPlayer.SELECT);
        _manager.SelectLayer(_selectedLayer);
    }

    #endregion

    #region Module Step

    private void HoverCard(int index)
    {
        if (!_isModuleStep || _targeting != null || index < 0)
            return;

        _focus = index;
        _lastCardFocus = index;
        RefreshModuleStep();
    }

    private void ToggleCard(int index)
    {
        if (!_isModuleStep || index < 0 || index >= _cards.Count)
            return;

        // 대상 고르는 중에 다른 카드 누르면 취소하고 그 카드로
        EndTargeting();
        _focus = index;

        var command = _cardCommands[index];
        var picked = FindPick(command);

        // 다시 누르면 해제
        if (picked != null)
        {
            _picks.Remove(picked);
            RefreshModuleStep();
            return;
        }

        var candidates = GetCandidates(command);
        if (!CanPick(command) || candidates.Count == 0)
        {
            if (candidates.Count == 0)
                DenyNoTarget(index);
            else
                SoundPlayer.Play(SoundPlayer.ERROR);
            RefreshModuleStep();
            return;
        }

        // 공격은 1개라 바꿔 끼움
        if (command.Data.type == CommandType.Attack)
            _picks.RemoveAll(p => p.command.Data.type == CommandType.Attack);

        // 대상은 항상 직접 고름 (노드 클릭, 좌우 + Space/Enter)
        SoundPlayer.Play(SoundPlayer.SELECT);
        BeginTargeting(new ModulePick(command), candidates);

        RefreshModuleStep();
    }

    private ModulePick FindPick(CommandModel command)
    {
        for (int i = 0, iMax = _picks.Count; i < iMax; i++)
        {
            if (_picks[i].command == command)
                return _picks[i];
        }
        return null;
    }

    /// <summary>
    /// 고를 수 있는지 (클럭은 실행할 때 따짐)
    /// </summary>
    private bool CanPick(CommandModel command)
    {
        if (command.Data.type == CommandType.Support && _manager.GetCooldownLeft(command) > 0)
            return false;

        return GetCandidates(command).Count > 0;
    }

    // 대상 타입에 맞고 공격이면 사거리 안
    private List<ProgramModel> GetCandidates(CommandModel command)
    {
        var actor = Round.CurrentActor ?? _manager.GetPlayer();
        var list = _manager.GetValidTargets(actor, command.Data.targetType);
        if (command.Data.type == CommandType.Attack)
            list.RemoveAll(t => !command.IsInRange(CombatStatus.GetDistance(actor, t)));
        return list;
    }

    private void BeginTargeting(ModulePick pick, List<ProgramModel> candidates)
    {
        _targeting = pick;
        _candidates.Clear();
        _candidates.AddRange(candidates);
        _targetFocus = 0;
        RefreshNodeMarks();
    }

    private void EndTargeting()
    {
        _targeting = null;
        _candidates.Clear();
        RefreshNodeMarks();
    }

    private void ClickNode(NodeView node)
    {
        // 레이어 고를 때는 노드가 레인을 가려서 노드 클릭도 확정으로
        if (Round.Phase == RoundPhase.LAYER_SELECT)
        {
            ConfirmLayer();
            return;
        }

        // 대상 고르는 중이 아니면 적 자세히
        if (_targeting == null)
        {
            if (node.Program != null && node.Program.Team == Team.ENEMY)
                _enemyPanel.OpenDetail(node.Program);
            return;
        }

        if (node.Program == null || !_candidates.Contains(node.Program))
            return;

        _targetFocus = _candidates.IndexOf(node.Program);
        ToggleTarget(node.Program);
    }

    private void ToggleTarget(ProgramModel target)
    {
        var targets = _targeting.targets;
        if (targets.Contains(target))
            targets.Remove(target);
        else
            targets.Add(target);

        SoundPlayer.Play(SoundPlayer.SELECT);

        // 정해진 수를 다 고르면 확정
        if (targets.Count >= _targeting.command.Data.GetTargetCount())
        {
            _picks.Add(_targeting);
            EndTargeting();
        }

        RefreshModuleStep();
    }

    private void RefreshNodeMarks()
    {
        foreach (var pair in _nodes)
        {
            var program = pair.Key;
            var mark = NodeView.MARK.NORMAL;
            if (_targeting != null && _candidates.Contains(program))
            {
                if (_targeting.targets.Contains(program))
                    mark = NodeView.MARK.TARGETED;
                else if (_candidates.IndexOf(program) == _targetFocus)
                    mark = NodeView.MARK.FOCUSED;
                else
                    mark = NodeView.MARK.TARGETABLE;
            }
            pair.Value.SetMark(mark);
        }
    }

    private void AutoModules()
    {
        if (!_isModuleStep)
            return;

        EndTargeting();
        var actor = Round.CurrentActor;
        BattleAuto.RecommendModules(actor, type => _manager.GetValidTargets(actor, type), command => _manager.GetCooldownLeft(command) == 0, _picks);
        SoundPlayer.Play(SoundPlayer.SELECT);

        // 고른 걸 보여주려고 패널 열고 맨 위로
        if (!_isPanelOpen)
            SetPanelOpen(true, instant: false);
        MovePickedToTop();
        RefreshModuleStep();
    }

    private void MovePickedToTop()
    {
        var order = new List<int>(_cards.Count);
        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            if (FindPick(_cardCommands[i]) != null)
                order.Add(i);
        }
        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            if (FindPick(_cardCommands[i]) == null)
                order.Add(i);
        }

        var cards = new List<ModuleCardView>(_cards);
        var commands = new List<CommandModel>(_cardCommands);
        for (int i = 0, iMax = order.Count; i < iMax; i++)
        {
            _cards[i] = cards[order[i]];
            _cardCommands[i] = commands[order[i]];
            _cards[i].transform.SetSiblingIndex(i);
        }
        _scroll.verticalNormalizedPosition = 1f;
    }

    private void Execute()
    {
        if (!_isModuleStep || _targeting != null)
            return;

        var actor = Round.CurrentActor;
        var used = BattleManager.GetPlanCost(actor, _picks);
        var capacity = actor.Combat.RemainingClock;
        if (used > capacity)
        {
            DenyExecute(UIText.Format(_OVER_CLOCK, used, capacity));
            return;
        }

        // 공격을 고를 수 있는데 안 골랐으면 한 번 물어봄
        if (!HasPickedAttack() && CanPickAnyAttack())
        {
            _hud.OpenConfirm(UIText.Get(_CONFIRM_EMPTY), ConfirmPlan);
            return;
        }

        ConfirmPlan();
    }

    private bool HasPickedAttack()
    {
        for (int i = 0, iMax = _picks.Count; i < iMax; i++)
        {
            if (_picks[i].command.Data.type == CommandType.Attack)
                return true;
        }
        return false;
    }

    private bool CanPickAnyAttack()
    {
        for (int i = 0, iMax = _cardCommands.Count; i < iMax; i++)
        {
            var command = _cardCommands[i];
            if (command.Data.type == CommandType.Attack && CanPick(command) && GetCandidates(command).Count > 0)
                return true;
        }
        return false;
    }

    private void ConfirmPlan()
    {
        if (!_isModuleStep)
            return;

        if (!_manager.ConfirmModules(_picks))
        {
            DenyExecute(string.Empty);
            return;
        }

        SoundPlayer.Play(SoundPlayer.SELECT);
        ExitModuleStep();
        SetPanelOpen(false, instant: false);
    }

    private void RefreshModuleStep()
    {
        if (!_isModuleStep)
            return;

        var actor = Round.CurrentActor;
        var attacks = 0;
        var supports = 0;

        for (int i = 0, iMax = _cards.Count; i < iMax; i++)
        {
            var command = _cardCommands[i];
            var pick = FindPick(command);
            var isSelected = pick != null || (_targeting != null && _targeting.command == command);
            _cards[i].SetState(isSelected, i == _focus);
            SetCardAlpha(_cards[i], isSelected || CanPick(command) ? 1f : DISABLED_ALPHA);
            SetCardTarget(_cards[i], pick);

            if (pick == null)
                continue;
            if (command.Data.type == CommandType.Attack)
                attacks++;
            else
                supports++;
        }

        var used = BattleManager.GetPlanCost(actor, _picks);
        var capacity = actor.Combat.RemainingClock;
        _clockMeter.Set(capacity, used);
        RefreshButtons(used > capacity);
        _slotInfo.text = $"{UIText.Get(_ATTACK)} {attacks}/{GameConstants.AttackPerRound}{DOT}{UIText.Get(_SUPPORT)} {supports}";

        _hint.text = _targeting != null
            ? UIText.Format(_PICK_TARGET, _targeting.targets.Count, _targeting.command.Data.GetTargetCount())
            : GetCooldownHint();

        RefreshNodeMarks();
    }

    // 대상 정한 모듈은 카드 오른쪽에 대상 이름
    private void SetCardTarget(ModuleCardView card, ModulePick pick)
    {
        if (pick == null || pick.targets.Count == 0)
        {
            card.SetTarget(null, Color.clear);
            return;
        }

        _builder.Clear();
        for (int i = 0, iMax = pick.targets.Count; i < iMax; i++)
        {
            if (i > 0)
                _builder.Append('\n');
            _builder.Append(GetDisplayName(pick.targets[i]));
        }

        var isAlly = pick.targets[0].Team == Team.PLAYER;
        card.SetTarget(_builder.ToString(), isAlly ? _targetAllyColor : _targetEnemyColor);
    }

    // 카드 아래로 내리면 실행, 그 아래 AUTO
    private bool IsExecuteFocused => _focus == _cards.Count;
    private int _lastCardFocus;

    // 카드로 포커스가 오면 닫힌 패널 열기
    private void OpenPanelIfCardFocused()
    {
        if (_focus < 0 || _focus >= _cards.Count)
            return;

        _lastCardFocus = _focus;
        if (!_isPanelOpen)
            SetPanelOpen(true, instant: false);
    }
    private bool IsAutoFocused => _focus == _cards.Count + 1;

    private void FocusButton(bool isAuto)
    {
        if (!_isModuleStep || _targeting != null)
            return;

        _focus = _cards.Count + (isAuto ? 1 : 0);
        RefreshModuleStep();
    }

    private void RefreshButtons(bool isOver)
    {
        var executeColor = isOver ? _executeDenyColor : _executeColor;
        var executeName = UIText.Get(_EXECUTE);
        _executeFrame.effectColor = executeColor;
        _executeBackground.color = IsExecuteFocused ? executeColor : _buttonIdle;
        _executeLabel.color = IsExecuteFocused ? _executeFocusText : executeColor;
        _executeLabel.text = IsExecuteFocused ? $"> {executeName} <" : executeName;

        var autoColor = IsAutoFocused ? _autoFocusColor : _autoColor;
        var autoName = UIText.Get(_AUTO);
        _autoFrame.effectColor = autoColor;
        _autoBackground.color = _buttonIdle;
        _moduleAutoLabel.color = autoColor;
        _moduleAutoLabel.text = IsAutoFocused ? $"> {autoName} <" : autoName;
    }

    // 포커스 카드가 쿨타임이면 알려줌
    private string GetCooldownHint()
    {
        if (_focus < 0 || _focus >= _cardCommands.Count)
            return string.Empty;

        var left = _manager.GetCooldownLeft(_cardCommands[_focus]);
        return left > 0 ? UIText.Format(_COOLDOWN, left) : string.Empty;
    }

    // 대상 없음: 콘솔에 찍고 그 모듈 카드 좌우로 흔들기
    private void DenyNoTarget(int index)
    {
        SoundPlayer.Play(SoundPlayer.ERROR);
        _hud.AddLog($"<color=#{ColorUtility.ToHtmlStringRGB(ColorPalette.StoryRed)}>{UIText.Get(_LOG_NO_TARGET)}</color>");

        if (_cardShakeRoutine != null)
        {
            StopCoroutine(_cardShakeRoutine);
            _shakingCard.anchoredPosition = _shakeOrigin;
        }
        _cardShakeRoutine = StartCoroutine(ShakeCard((RectTransform)_cards[index].transform));
    }

    private IEnumerator ShakeCard(RectTransform rect)
    {
        _shakingCard = rect;
        _shakeOrigin = rect.anchoredPosition;

        for (var time = 0f; time < SHAKE_TIME; time += Time.deltaTime)
        {
            var power = SHAKE_POWER * (1f - time / SHAKE_TIME);
            rect.anchoredPosition = _shakeOrigin + new Vector2(Mathf.Sin(time * 80f) * power, 0f);
            yield return null;
        }

        rect.anchoredPosition = _shakeOrigin;
        _cardShakeRoutine = null;
    }

    private void DenyExecute(string reason)
    {
        ShowDeny(reason, isShake: true);
    }

    private void ShowDeny(string reason, bool isShake)
    {
        SoundPlayer.Play(SoundPlayer.ERROR);
        if (_denyRoutine != null)
            StopCoroutine(_denyRoutine);
        _denyRoutine = StartCoroutine(PlayDeny(reason, isShake));
    }

    // 실행 버튼 좌우로 흔들고 이유 잠깐 표시
    private IEnumerator PlayDeny(string reason, bool isShake)
    {
        var rect = (RectTransform)_execute.transform;
        var origin = rect.anchoredPosition;
        _denyText.text = reason;

        var time = isShake ? 0f : SHAKE_TIME;
        while (time < SHAKE_TIME)
        {
            var power = SHAKE_POWER * (1f - time / SHAKE_TIME);
            rect.anchoredPosition = origin + new Vector2(Mathf.Sin(time * 80f) * power, 0f);
            time += Time.deltaTime;
            yield return null;
        }

        rect.anchoredPosition = origin;
        yield return new WaitForSeconds(DENY_SHOW);
        _denyText.text = string.Empty;
        _denyRoutine = null;
    }

    private void ScrollToFocused()
    {
        if (_focus < 0 || _focus >= _cards.Count)
            return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(_cardRoot);
        var viewHeight = _scroll.viewport.rect.height;
        var scrollRange = _cardRoot.rect.height - viewHeight;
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

    #endregion

    #region Field

    // 최대 레이어가 맨 위에 오게 판을 나눔 (그 위 레이어는 숨김)
    private void LayoutLanes()
    {
        var max = Round.MaxLayer;
        var height = _field.rect.height / max;

        for (int i = 0, iMax = _lanes.Length; i < iMax; i++)
        {
            var layer = i + 1;
            var isShown = layer <= max;
            _lanes[i].gameObject.SetActive(isShown);
            if (isShown)
                _lanes[i].SetLayout(-(max - layer) * height - height * 0.5f, height);
        }

        // 노드 크기도 레인에 맞춤
        var size = Mathf.Min(NODE_MAX, height - NODE_MARGIN);
        var nodeSize = new Vector2(size, size);
        _playerNode.Rect.sizeDelta = nodeSize;
        _enemyNodeTemplate.Rect.sizeDelta = nodeSize;
        for (int i = 0, iMax = _enemyNodes.Count; i < iMax; i++)
            _enemyNodes[i].Rect.sizeDelta = nodeSize;
    }

    private void RefreshLanes(int selected, bool isSelecting)
    {
        for (int i = 0, iMax = Mathf.Min(_lanes.Length, Round.MaxLayer); i < iMax; i++)
        {
            var layer = i + 1;
            var isSelected = layer == selected;

            var info = isSelecting
                ? UIText.Format(_FUMBLE_VALUE, DamageCalculator.GetFumbleMax(layer))
                : string.Empty;

            var color = isSelected ? _laneSelected : _laneLine;
            var number = isSelected ? _laneSelected : _laneNumber;
            var background = isSelected && isSelecting ? _laneSelectedBg : Color.clear;
            _lanes[i].Set($"L{layer}", info, number, color, background);
        }
    }

    private void PlaceNodes(int playerLayer, bool isRevealed)
    {
        var player = _manager.GetPlayer();
        SetNodeY(_playerNode.Rect, GetLaneY(playerLayer));

        var middle = (GetLaneY(GameConstants.MinLayer) + GetLaneY(Round.MaxLayer)) * 0.5f;
        foreach (var pair in _nodes)
        {
            var program = pair.Key;
            if (program.Team != Team.ENEMY)
                continue;

            // 레이어 고를 때는 적 노드 안 보임
            var node = pair.Value;
            node.gameObject.SetActive(isRevealed);
            node.SetDead(program.CurrentIntegrity <= 0);
            node.SetHidden(!isRevealed);

            if (!isRevealed)
            {
                SetNodeY(node.Rect, middle);
                continue;
            }

            SetNodeY(node.Rect, GetLaneY(program.Combat.Layer));
            // 거리는 안 띄움
            node.SetSub(string.Empty);
        }
    }

    private float GetLaneY(int layer)
    {
        var index = Mathf.Clamp(layer, 1, _lanes.Length) - 1;
        return _lanes[index].Rect.anchoredPosition.y;
    }

    private static void SetNodeY(RectTransform node, float y)
    {
        node.anchoredPosition = new Vector2(node.anchoredPosition.x, y);
    }

    // 콘솔 양옆 (내 프로그램, 적 합계)
    private void RefreshStatus()
    {
        if (_manager == null || !_manager.IsBattleRunning)
            return;

        var player = _manager.GetPlayer();
        if (player != null)
        {
            _playerName.text = GetDisplayName(player);
            _playerIntegrity.text = $"{player.CurrentIntegrity} / {player.MaxIntegrity}";
            SetBar(_playerBar, player.CurrentIntegrity, player.MaxIntegrity);
        }

        var current = 0;
        var max = 0;
        foreach (var enemy in _manager.GetEnemies())
        {
            current += Mathf.Max(0, enemy.CurrentIntegrity);
            max += enemy.MaxIntegrity;
        }
        _enemyIntegrity.text = $"{current} / {max}";
        SetBar(_enemyBar, current, max);

        foreach (var pair in _nodes)
        {
            pair.Value.SetDead(pair.Key.CurrentIntegrity <= 0);
            pair.Value.RefreshBuffs();
            pair.Value.RefreshHp();
        }

        _enemyPanel.Refresh();
    }

    private static void SetBar(RectTransform bar, int current, int max)
    {
        var ratio = max > 0 ? Mathf.Clamp01(current / (float)max) : 0f;
        bar.anchorMax = new Vector2(ratio, 1f);
    }

    #endregion

    #region Combat Events

    private void HandleInitiative(IReadOnlyList<ProgramModel> order, IReadOnlyList<int> dieA, IReadOnlyList<int> dieB, bool isReroll)
    {
        // 아군 먼저 보여줌 (번호는 합 기준)
        var names = new List<string>(order.Count);
        var colors = new List<Color>(order.Count);
        var faceA = new List<int>(order.Count);
        var faceB = new List<int>(order.Count);
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0, iMax = order.Count; i < iMax; i++)
            {
                var isAlly = order[i].Team == Team.PLAYER;
                if (isAlly != (pass == 0))
                    continue;

                names.Add(GetDisplayName(order[i]));
                colors.Add(isAlly ? ColorPalette.LogAlly : ColorPalette.LogEnemy);
                faceA.Add(dieA[i]);
                faceB.Add(dieB[i]);
            }
        }
        var title = UIText.Format(isReroll ? _INITIATIVE_REROLL : _INITIATIVE, GetTimingName(Round.CurrentLayer));
        var subtitle = UIText.Get(_INITIATIVE_SUB);

        // 배너 끝나고 순서 주사위
        void Play() => _initiative.Play(title, subtitle, UIText.Get(_ROLL_HINT), names, colors, faceA, faceB);
        if (_isBannerPlaying)
            _afterBanner += Play;
        else
            Play();
    }

    private void HandleRoundEnded(int round)
    {
        EnqueueBanner(UIText.Format(_ROUND_END, round), ROUND_HOLD);
    }

    private void HandleLayerStarted(int layer)
    {
        EnqueueBanner(GetTimingName(layer), BANNER_HOLD);
    }

    // 레이어 공개, 타이밍 배너를 차례로
    private void EnqueueBanner(string text, float hold)
    {
        _bannerQueue.Enqueue((text, hold));
        if (_isBannerPlaying)
            return;

        _isBannerPlaying = true;
        StartCoroutine(PlayBanners());
    }

    private IEnumerator PlayBanners()
    {
        _layerBanner.SetActive(true);

        while (_bannerQueue.Count > 0)
        {
            var (text, hold) = _bannerQueue.Dequeue();
            _isBannerSkipped = false;
            _layerBannerText.text = text;
            SoundPlayer.Play(SoundPlayer.TYPE);

            yield return FadeBanner(0f, 1f);

            var time = 0f;
            while (time < hold && !_isBannerSkipped)
            {
                time += Time.deltaTime;
                yield return null;
            }

            yield return FadeBanner(1f, 0f);
        }

        _layerBanner.SetActive(false);

        // 기다리던 연출 먼저 걸고 끝냄
        var after = _afterBanner;
        _afterBanner = null;
        after?.Invoke();
        _isBannerPlaying = false;
    }

    private IEnumerator FadeBanner(float from, float to)
    {
        var time = 0f;
        while (time < BANNER_FADE)
        {
            _layerBannerGroup.alpha = Mathf.Lerp(from, to, time / BANNER_FADE);
            time += Time.deltaTime;
            yield return null;
        }
        _layerBannerGroup.alpha = to;
    }

    private void HandleAttack(AttackReport report)
    {
        var hit = report.hit;
        var label = hit.isDodged ? UIText.Get(_DICE_DODGE) : hit.isDodgeFumble ? UIText.Get(_DICE_DODGE_FUMBLE) : hit.type switch
        {
            HitResultType.Critical => UIText.Get(_DICE_CRIT),
            HitResultType.Fumble => UIText.Get(_DICE_CRASH),
            HitResultType.Hit => UIText.Format(_DICE_HIT, hit.diceResult, hit.targetNumber),
            _ => UIText.Format(_DICE_MISS, hit.diceResult, hit.targetNumber)
        };

        var isAttackerAlly = report.actor.Team == Team.PLAYER;
        var isDefenderAlly = report.target.Team == Team.PLAYER;
        var dodgeTarget = DamageCalculator.GetDodgeTarget(report.target.Combat.Layer);

        // 내가 공격하든 맞든 내 주사위는 내가 굴림
        _dice.Play(new DiceRollView.Request
        {
            hit = hit,
            attacker = GetDisplayName(report.actor),
            defender = GetDisplayName(report.target),
            isAttackerAlly = isAttackerAlly,
            isDefenderAlly = isDefenderAlly,
            attackRole = UIText.Get(_ROLE_ATTACK),
            dodgeRole = UIText.Get(_ROLE_DODGE),
            attackTarget = UIText.Format(_ATTACK_TARGET, hit.targetNumber),
            dodgeTarget = UIText.Format(_DODGE_TARGET, dodgeTarget),
            middle = UIText.Get(_VS),
            command = report.command,
            attackerTag = UIText.Get(_ROLE_ATTACKER),
            defenderTag = UIText.Get(_ROLE_DEFENDER),
            isDefenderStunned = report.target.Combat.IsFumbled,
            stunText = GetStunText(),
            resultLabel = label,
            waitHint = UIText.Get(_ROLL_HINT),
            enemyWaitHint = UIText.Get(_NEXT_HINT),
        }, () =>
        {
            LogAttackResult(report);
            PlayAttackFx(report);
        });

        var actorName = GetDisplayName(report.actor);
        _hud.AddLog(UIText.Format(_LOG_ATTACK_TRY, LogName(report.actor), Josa(actorName), LogModule(report.command), LogName(report.target)));
    }

    // 주사위 끝나고 결과 로그 (데미지, 회피, 펌블)
    private void LogAttackResult(AttackReport report)
    {
        var hit = report.hit;
        var actorName = GetDisplayName(report.actor);
        var targetName = GetDisplayName(report.target);

        if (hit.IsFumble)
        {
            LogFumble(report.actor);
            return;
        }

        if (hit.isDodged)
        {
            _hud.AddLog(UIText.Format(_LOG_DODGE, LogName(report.target), Josa(targetName), LogName(report.actor)));
        }
        else if (hit.IsHit)
        {
            var amount = Colored(UIText.Format(_LOG_DAMAGE_AMOUNT, report.damage.damage), ColorPalette.LogDamage);
            _hud.AddLog(UIText.Format(_LOG_DAMAGE, LogName(report.actor), Josa(actorName), LogName(report.target), amount));
        }

        LogSpecial(report.actor, report.actorHeal, hit.type == HitResultType.Critical);
        LogSpecial(report.target, report.targetHeal, hit.hasDodgeRoll && hit.dodgeA + hit.dodgeB == GameConstants.CRITICAL);

        if (hit.isDodgeFumble)
            LogFumble(report.target);
    }

    // A 펌블! 행동 불가 (펌블! 행동 불가만 빨갛게)
    private void LogFumble(ProgramModel program)
    {
        var tail = Colored(UIText.Get(_LOG_FUMBLE_TAIL), ColorPalette.LogDamage);
        _hud.AddLog(UIText.Format(_LOG_FUMBLE, LogName(program), tail));
    }

    // A 스페셜! 체력 n회복
    private void LogSpecial(ProgramModel program, int heal, bool isSpecial)
    {
        if (!isSpecial)
            return;

        _hud.AddLog(UIText.Format(_LOG_SPECIAL, LogName(program), heal));
    }

    // 아군 파랑, 적군 빨강 이름
    private string LogName(ProgramModel program)
    {
        var color = program.Team == Team.PLAYER ? ColorPalette.LogAlly : ColorPalette.LogEnemy;
        return Colored(GetDisplayName(program), color);
    }

    private static string LogModule(CommandModel command)
    {
        return Colored(command.Data.GetName(), ColorPalette.LogModule);
    }

    private static string Colored(string text, Color color)
    {
        return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }

    // 받침 있으면 이, 없으면 가 (한글 아니면 가)
    private static string Josa(string word)
    {
        if (string.IsNullOrEmpty(word))
            return "가";

        var last = word[word.Length - 1];
        if (last < 0xAC00 || last > 0xD7A3)
            return "가";

        return (last - 0xAC00) % 28 > 0 ? "이" : "가";
    }

    // 주사위 끝나면 노드끼리 치는 연출, 끝나고 체력 갱신
    private void PlayAttackFx(AttackReport report)
    {
        _nodes.TryGetValue(report.actor, out var attacker);
        _nodes.TryGetValue(report.target, out var target);

        var hit = report.hit;

        // 펌블이면 공격 연출 없이 끝
        if (hit.IsFumble)
        {
            RefreshStatus();
            return;
        }

        var missKey = hit.isDodged ? _FX_DODGE : hit.type == HitResultType.Fumble ? _FX_FUMBLE : _FX_MISS;
        _attackFx.Play(new AttackFxView.Request
        {
            attacker = attacker,
            target = target,
            isAttackerAlly = report.actor.Team == Team.PLAYER,
            isHit = hit.IsHit,
            isCrit = hit.type == HitResultType.Critical,
            damage = report.damage.damage,
            missText = UIText.Get(missKey),
            critText = UIText.Get(_FX_CRIT),
        }, RefreshStatus);
    }

    // 서포트도 주사위 (상대 쪽은 안 굴림)
    private void HandleSupport(SupportReport report)
    {
        var check = report.check;
        var label = check.type switch
        {
            HitResultType.Critical => UIText.Get(_DICE_CRIT),
            HitResultType.Fumble => UIText.Get(_DICE_CRASH),
            HitResultType.Hit => UIText.Get(_DICE_SUPPORT_OK),
            _ => UIText.Get(_SUPPORT_FAIL)
        };

        _builder.Clear();
        for (int i = 0, iMax = report.targets.Count; i < iMax; i++)
        {
            if (i > 0)
                _builder.Append(", ");
            _builder.Append(GetDisplayName(report.targets[i]));
        }

        var isDefenderAlly = report.targets.Count == 0 || report.targets[0].Team == Team.PLAYER;
        _dice.Play(new DiceRollView.Request
        {
            hit = check,
            attacker = GetDisplayName(report.actor),
            defender = _builder.ToString(),
            isAttackerAlly = report.actor.Team == Team.PLAYER,
            isDefenderAlly = isDefenderAlly,
            attackRole = UIText.Get(_ROLE_SUPPORT),
            attackTarget = UIText.Format(_ATTACK_TARGET, check.targetNumber),
            isSupport = true,
            middle = UIText.Get(_SUPPORT_ARROW),
            command = report.command,
            attackerTag = UIText.Get(_ROLE_SUPPORT),
            defenderTag = UIText.Get(_ROLE_TARGET),
            resultLabel = label,
            waitHint = UIText.Get(_ROLL_HINT),
            enemyWaitHint = UIText.Get(_NEXT_HINT),
        }, () =>
        {
            LogSupportResult(report);
            RefreshStatus();
        });
    }

    // 대상이 자신이면 대상 이름 없이
    private void LogSupportResult(SupportReport report)
    {
        var actorName = GetDisplayName(report.actor);
        var result = UIText.Get(report.check.IsHit ? _LOG_SUCCESS : _LOG_FAIL);
        var isSelf = report.targets.Count == 1 && report.targets[0] == report.actor;

        if (isSelf)
        {
            _hud.AddLog(UIText.Format(_LOG_SUPPORT_SELF, LogName(report.actor), Josa(actorName), LogModule(report.command), result));
        }
        else
        {
            _builder.Clear();
            for (int i = 0, iMax = report.targets.Count; i < iMax; i++)
            {
                if (i > 0)
                    _builder.Append(", ");
                _builder.Append(LogName(report.targets[i]));
            }
            _hud.AddLog(UIText.Format(_LOG_SUPPORT_TARGET, LogName(report.actor), Josa(actorName), _builder.ToString(), LogModule(report.command), result));
        }

        LogSpecial(report.actor, report.specialHeal, report.check.type == HitResultType.Critical);

        if (report.check.IsFumble)
            LogFumble(report.actor);
    }

    private void HandleFumbled(ProgramModel program)
    {
        if (_nodes.TryGetValue(program, out var node))
            node.SetSub(GetStunText());
    }

    private static string GetStunText()
    {
        return $"<color={STUN_COLOR}>{UIText.Get(_STUN)}</color>";
    }

    #endregion

    #region Input

    public void OnVertical(int direction)
    {
        if (_enemyPanel.IsDetailOpen || _preview.IsOpen || IsRollWaiting)
            return;

        if (_isModuleStep)
        {
            if (_targeting != null || _cards.Count == 0)
                return;

            _focus = Mathf.Clamp(_focus + direction, 0, _cards.Count + 1);
            OpenPanelIfCardFocused();
            ScrollToFocused();
            RefreshModuleStep();
            return;
        }

        if (Round.Phase != RoundPhase.LAYER_SELECT)
            return;

        if (_isSpinning)
            return;

        // 랜덤에서 위로 올리면 L1
        if (_isRandomFocused)
        {
            if (direction < 0)
            {
                _isRandomFocused = false;
                RefreshLayerStep();
            }
            return;
        }

        // L1에서 아래로 내리면 랜덤
        if (direction > 0 && _selectedLayer == GameConstants.MinLayer)
        {
            _isRandomFocused = true;
            RefreshRandomFocus();
            SoundPlayer.Play(SoundPlayer.TYPE);
            return;
        }

        // 위(-1)가 높은 레이어
        var next = Mathf.Clamp(_selectedLayer - direction, GameConstants.MinLayer, Round.MaxLayer);
        if (next == _selectedLayer)
            return;

        _selectedLayer = next;
        RefreshLayerStep();
    }

    /// <summary>
    /// 대상 고르는 중에만 좌우로 대상 이동
    /// </summary>
    public void OnHorizontal(int direction)
    {
        if (_enemyPanel.IsDetailOpen)
            return;

        // 왼쪽: 버튼에서 모듈 패널로, 오른쪽: 모듈에서 실행 버튼으로
        if (_isModuleStep && _targeting == null && !_preview.IsOpen && !IsRollWaiting && _cards.Count > 0)
        {
            var isButton = IsExecuteFocused || IsAutoFocused;
            if (direction < 0 && isButton)
                _focus = Mathf.Clamp(_lastCardFocus, 0, _cards.Count - 1);
            else if (direction > 0 && !isButton)
                _focus = _cards.Count;
            else
                return;

            OpenPanelIfCardFocused();
            ScrollToFocused();
            RefreshModuleStep();
            SoundPlayer.Play(SoundPlayer.TYPE);
            return;
        }

        if (_targeting == null || _candidates.Count == 0)
            return;

        _targetFocus = (_targetFocus + direction + _candidates.Count) % _candidates.Count;
        RefreshNodeMarks();
    }

    private bool TrySkipBanner()
    {
        if (!_isBannerPlaying)
            return false;

        _isBannerSkipped = true;
        return true;
    }

    // 굴리기 기다리는 주사위가 있으면 굴림
    private bool TryRoll()
    {
        if (_initiative.IsWaiting)
        {
            _initiative.RequestRoll();
            return true;
        }

        if (_dice.IsWaiting)
        {
            _dice.RequestRoll();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Enter: 주사위 굴리기, 적 모듈 넘기기, 레이어 확정, 실행
    /// </summary>
    public void OnEnter()
    {
        if (TryCloseDetail() || TrySkipBanner() || TryRoll())
            return;

        if (_preview.IsOpen)
            _preview.Confirm();
        else if (Round.Phase == RoundPhase.LAYER_SELECT)
            ConfirmLayerOrRandom();
        else if (_targeting != null)
            ToggleTarget(_candidates[_targetFocus]);
        else if (_isModuleStep && IsAutoFocused)
            AutoModules();
        else if (_isModuleStep)
            Execute();
    }

    /// <summary>
    /// Space: 주사위 굴리기, 적 모듈 넘기기, 레이어 확정, 카드 고르기, 대상 고르기
    /// </summary>
    public void OnSpace()
    {
        if (TryCloseDetail() || TrySkipBanner() || TryRoll())
            return;

        if (_preview.IsOpen)
            _preview.Confirm();
        else if (Round.Phase == RoundPhase.LAYER_SELECT)
            ConfirmLayerOrRandom();
        else if (_targeting != null)
            ToggleTarget(_candidates[_targetFocus]);
        else if (_isModuleStep && IsExecuteFocused)
            Execute();
        else if (_isModuleStep && IsAutoFocused)
            AutoModules();
        else if (_isModuleStep)
            ToggleCard(_focus);
    }

    #endregion

    private string GetDisplayName(ProgramModel program)
    {
        if (program == null)
            return string.Empty;

        var data = program.Team == Team.PLAYER
            ? DataLoader.GetProgramData(program.GetID())
            : DataLoader.GetEnemyData(program.GetID());
        return data != null ? data.GetName() : program.GetID();
    }
}
