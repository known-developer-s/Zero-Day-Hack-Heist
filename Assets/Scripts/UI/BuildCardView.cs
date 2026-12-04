using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로비 빌드 패널 카드
/// 선택한 프로그램 정보와 설치한 모듈 목록을 보여주고, 다 고르면 배포 버튼을 활성화
/// </summary>
public class BuildCardView : MonoBehaviour
{
    private const string _INT = "integrity";
    private const string _PWR = "payload";
    private const string _LOADED_MODULES = "loaded_modules";
    private const string _DEPLOY = "deploy";
    private const string _DEPLOY_NEED_PROGRAM = "deploy_need_program";
    private const string _DEPLOY_NEED_MODULE = "deploy_need_module";

    [Header("Program")]
    [SerializeField] private TMP_Text _name;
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
    [SerializeField] private TMP_Text _deployLabel;

    [Header("Layout")]
    [SerializeField] private Image _border;
    [SerializeField] private RectTransform _rect;

    public bool IsDeployable => _isDeployable;
    private bool _isDeployable;

    public bool IsDeployFocused => _isDeployFocused;
    private bool _isDeployFocused;

    private bool _isPanelFocused;

    private Action _onDeploy;

    public void Initialize(Action onDeploy, Action onHover)
    {
        _onDeploy = onDeploy;

        _deployButton.onClick.RemoveListener(OnClickDeploy);
        _deployButton.onClick.AddListener(OnClickDeploy);

        var input = PointerInput.GetOrAdd(gameObject);
        input.OnEnter -= onHover;
        input.OnEnter += onHover;
    }

    public void Bind(ProgramData program, IReadOnlyList<CommandData> modules, int maxModuleCount)
    {
        BindProgram(program);
        BindModules(modules, maxModuleCount);

        // 프로그램을 고르고 모듈 슬롯을 다 채워야 배포 가능
        _isDeployable = program != null && modules.Count >= maxModuleCount;
        _deployButton.interactable = _isDeployable;
        BindDeployLabel(program, modules.Count, maxModuleCount);
        RefreshFocus();

        // 안쪽부터 레이아웃을 다시 계산한 다음 스크롤을 맨 위로 (위쪽 카드가 잘려 보이는 문제 방지)
        LayoutRebuilder.ForceRebuildLayoutImmediate(_moduleParent);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
        _moduleScroll.verticalNormalizedPosition = 1f;
    }

    public void SetState(bool isFocused)
    {
        _isPanelFocused = isFocused;

        if (!isFocused)
            _isDeployFocused = false;

        RefreshFocus();
    }

    /// <summary>
    /// 키보드로 배포 버튼에 포커스 (빌드 패널 안에서 아래 = 버튼, 위 = 카드)
    /// EventSystem 선택은 쓰지 않음 (스페이스가 버튼 Submit과 로비 확인 키에 두 번 들어가는 것 방지)
    /// </summary>
    public void SetDeployFocus(bool isFocused)
    {
        if (!_isPanelFocused)
            return;

        _isDeployFocused = isFocused;
        RefreshFocus();
    }

    // 카드 테두리와 배포 버튼 테두리 중 포커스된 한쪽만 하이라이트
    // 버튼 자체 색(Selected)은 비활성 상태일 때 Disabled 색에 덮여서 안 보이므로 테두리로 따로 표시
    private void RefreshFocus()
    {
        _border.color = _isPanelFocused && !_isDeployFocused
            ? ColorPalette.Highlightened
            : ColorPalette.BorderDefault;

        // 포커스 > 배포 가능(밝은 선택 색) > 불가(기본 색)
        if (_isDeployFocused)
        {
            _deployBorder.color = ColorPalette.Highlightened;
        }
        else
        {
            _deployBorder.color = _isDeployable
                ? ColorPalette.Selected
                : ColorPalette.BorderDefault;
        }
    }

    // 배포 불가일 때는 버튼 글자에 무엇이 부족한지 표시 (회색 버튼만으로는 이유를 알 수 없어서)
    private void BindDeployLabel(ProgramData program, int moduleCount, int maxModuleCount)
    {
        if (program == null)
        {
            _deployLabel.text = GetLabel(_DEPLOY_NEED_PROGRAM);
            _deployLabel.color = ColorPalette.TextLabel;
            return;
        }

        if (moduleCount < maxModuleCount)
        {
            _deployLabel.text = GetLabel(_DEPLOY_NEED_MODULE);
            _deployLabel.color = ColorPalette.TextLabel;
            return;
        }

        _deployLabel.text = GetLabel(_DEPLOY);
        _deployLabel.color = ColorPalette.DefaultText;
    }

    private void OnClickDeploy()
    {
        if (!_isDeployable)
            return;

        _onDeploy?.Invoke();
    }

    private void BindProgram(ProgramData program)
    {
        // 프로그램을 아직 안 골랐으면 수치 대신 - 표시
        if (program == null)
        {
            _name.text = "NULL.exe";
            _int.text = $"├─ {GetLabel(_INT)}: -";
            _pwr.text = $"└─ {GetLabel(_PWR)}: -";
            return;
        }

        _name.text = $"{program.GetName()}.exe";
        _int.text = $"├─ {GetLabel(_INT)}: {program.GetInt()}";
        _pwr.text = $"└─ {GetLabel(_PWR)}: {program.GetPayloadBonus()}";
    }

    private void BindModules(IReadOnlyList<CommandData> modules, int maxModuleCount)
    {
        _loadedModules.text = $"[{GetLabel(_LOADED_MODULES)} {modules.Count}/{maxModuleCount}]";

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

    // UI 텍스트 데이터가 없으면 id를 그대로 보여줌 (데이터 누락을 화면에서 바로 알 수 있게)
    private static string GetLabel(string id)
    {
        var text = DataLoader.GetUIText(id);
        if (text == null)
            return id;

        return text.GetName();
    }
}
