using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로비 빌드 패널 카드
/// 선택한 프로그램, 모듈 표시 및 배포 버튼 (버튼은 콘솔 창에 있음)
/// 배포 불가일 때 누르면 버튼이 좌우로 흔들림, 배포 가능하면 테두리 점멸
/// </summary>
public class BuildCardView : MonoBehaviour
{
    private const string _INT = "integrity";
    private const string _PWR = "payload";
    private const string _LOADED_MODULES = "loaded_modules";
    private const string _DEPLOY_HINT = "deploy_hint";

    private const float SHAKE_DURATION = 0.3f;
    private const float SHAKE_POWER = 12f;
    private const float SHAKE_SPEED = 60f;
    private const float BLINK_SPEED = 4f;
    private const float SCROLL_STEP = 160f;

    [Header("Program")]
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _hash;
    [SerializeField] private TMP_Text _int;
    [SerializeField] private TMP_Text _pwr;

    [Header("Modules")]
    [SerializeField] private TMP_Text _loadedModules;
    [SerializeField] private ScrollRect _moduleScroll;
    [SerializeField] private RectTransform _moduleParent;
    private List<ModuleCardView> _moduleCards = new();

    [Header("Deploy")]
    [SerializeField] private Button _deployButton;
    [SerializeField] private Image _deployBorder;
    [SerializeField] private Image _deployBackground;
    [SerializeField] private TMP_Text _deployLabel;

    [Header("Deploy Color")]
    [SerializeField] private Color _deployReady = new(0.91f, 1f, 0.23f, 1f);
    [SerializeField] private Color _deployReadyText = new(0.08f, 0.07f, 0.07f, 1f);
    [SerializeField] private Color _deployLocked = new(0.15f, 0.13f, 0.14f, 1f);
    [SerializeField] private Color _deployLockedText = new(0.43f, 0.39f, 0.41f, 1f);

    [Header("Layout")]
    [SerializeField] private Image _border;
    [SerializeField] private RectTransform _rect;

    public bool IsDeployable => _isDeployable;
    private bool _isDeployable;

    private bool _isPanelFocused;

    // 패드 대응하면 바꿔서 넣음
    private string _deployKeyName = "Enter";

    private Action _onDeployRequested;

    private RectTransform _deployRect;
    private Vector2 _deployBasePos;
    private float _shakeTimer;

    public void Initialize(Action onDeployRequested, Action onHover)
    {
        _onDeployRequested = onDeployRequested;
        _deployRect = (RectTransform)_deployButton.transform;

        _deployButton.onClick.RemoveListener(OnClickDeploy);
        _deployButton.onClick.AddListener(OnClickDeploy);

        var input = PointerInput.GetOrAdd(gameObject);
        input.OnEnter -= onHover;
        input.OnEnter += onHover;
    }

    public void SetDeployKeyName(string keyName)
    {
        _deployKeyName = keyName;
        RefreshDeploy();
    }

    public void Bind(ProgramData program, IReadOnlyList<CommandData> modules, int maxModuleCount, int equipedAtkModule)
    {
        BindProgram(program);
        BindModules(modules, maxModuleCount);

        // 프로그램을 고르고
        // 모듈 슬롯을 다 채우고
        // 최소 1개 이상의 공격형 모듈을 장착해야
        _isDeployable = program != null && modules.Count >= maxModuleCount && equipedAtkModule>0;
        // 배포 가능.
        RefreshDeploy();
        RefreshFocus();

        // 레이아웃 갱신 후 스크롤 맨 위로
        LayoutRebuilder.ForceRebuildLayoutImmediate(_moduleParent);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
        _moduleScroll.verticalNormalizedPosition = 1f;
    }

    public void SetState(bool isFocused)
    {
        _isPanelFocused = isFocused;
        RefreshFocus();
    }

    /// <summary>
    /// 키보드 위아래로 설치된 모듈 목록 스크롤
    /// </summary>
    public void Scroll(int direction)
    {
        // Viewport를 안 넣었으면 ScrollRect 자신이 보이는 영역
        var viewRect = _moduleScroll.viewport != null ? _moduleScroll.viewport : (RectTransform)_moduleScroll.transform;
        var content = _moduleScroll.content.rect.height;
        var viewport = viewRect.rect.height;
        var scrollable = content - viewport;
        if (scrollable <= 0f)
            return;

        var position = _moduleScroll.verticalNormalizedPosition - direction * SCROLL_STEP / scrollable;
        _moduleScroll.verticalNormalizedPosition = Mathf.Clamp01(position);
    }

    /// <summary>
    /// 배포 불가 표시 (버튼 흔들기 + 오류음)
    /// </summary>
    public void DenyDeploy()
    {
        // 흔들리는 중에 또 누르면 원래 위치 기준으로 다시 시작
        if (_shakeTimer <= 0f)
            _deployBasePos = _deployRect.anchoredPosition;

        _shakeTimer = SHAKE_DURATION;
        SoundPlayer.Play(SoundPlayer.ERROR);
    }

    private void OnDestroy()
    {
        // 씬이 바뀌어도 카드는 풀로 돌려줌
        if (PoolManager.HasInstance)
            ClearModuleCards();
    }

    private void Update()
    {
        UpdateShake();
        UpdateBlink();
    }

    private void UpdateShake()
    {
        if (_shakeTimer <= 0f)
            return;

        _shakeTimer -= Time.unscaledDeltaTime;
        if (_shakeTimer <= 0f)
        {
            _deployRect.anchoredPosition = _deployBasePos;
            return;
        }

        // 남은 시간만큼 점점 약해짐
        var power = SHAKE_POWER * (_shakeTimer / SHAKE_DURATION);
        var offset = Mathf.Sin(_shakeTimer * SHAKE_SPEED) * power;
        _deployRect.anchoredPosition = _deployBasePos + new Vector2(offset, 0f);
    }

    // 배포 가능하면 배경이 살짝 밝아졌다 어두워짐
    private void UpdateBlink()
    {
        if (!_isDeployable)
            return;

        var t = Mathf.Abs(Mathf.Sin(Time.unscaledTime * BLINK_SPEED));
        var color = Color.Lerp(_deployReady * 0.8f, _deployReady, t);
        color.a = 1f;
        _deployBackground.color = color;
    }

    private void RefreshFocus()
    {
        // 테두리 대신 제목 색으로 포커스 표시
        _border.color = Color.clear;
        _loadedModules.color = _isPanelFocused ? ColorPalette.Highlightened : ColorPalette.TextLabel;
    }

    private void RefreshDeploy()
    {
        _deployLabel.text = string.Format(UIText.Get(_DEPLOY_HINT), _deployKeyName);
        _deployLabel.color = _isDeployable ? _deployReadyText : _deployLockedText;
        _deployBorder.color = Color.clear;
        _deployBackground.color = _isDeployable ? _deployReady : _deployLocked;
    }

    private void OnClickDeploy()
    {
        _onDeployRequested?.Invoke();
    }

    private void BindProgram(ProgramData program)
    {
        // 프로그램을 아직 안 골랐으면 수치 대신 - 표시
        if (program == null)
        {
            _name.text = "./null";
            _hash.text = "SHA: --------";
            _int.text = $"├─ {UIText.Get(_INT)}: -";
            _pwr.text = $"└─ {UIText.Get(_PWR)}: -";
            return;
        }

        _name.text = $"./{program.GetName()}";
        _hash.text = $"SHA: {program.id.ToShortHash()}";
        _int.text = $"├─ {UIText.Get(_INT)}: {program.GetInt()}";
        _pwr.text = $"└─ {UIText.Get(_PWR)}: {program.GetPayloadBonus()}";
    }

    private void BindModules(IReadOnlyList<CommandData> modules, int maxModuleCount)
    {
        _loadedModules.text = $"[{UIText.Get(_LOADED_MODULES)} {modules.Count}/{maxModuleCount}]";

        ClearModuleCards();

        for (int i = 0, iMax = modules.Count; i < iMax; i++)
        {
            var card = PoolManager.Instance.GetModuleCard();
            card.transform.SetParent(_moduleParent, false);
            card.Bind(modules[i]);
            card.SetState(isSelected: false, isFocused: false);

            _moduleCards.Add(card);
        }
    }

    private void ClearModuleCards()
    {
        for (int i = 0, iMax = _moduleCards.Count; i < iMax; i++)
        {
            PoolManager.Instance.ReleaseModuleCard(_moduleCards[i]);
        }

        _moduleCards.Clear();
    }
}
