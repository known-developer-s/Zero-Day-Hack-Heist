using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 모듈, 프로그램 설명 창 ([i] 키)
/// 대상 카드 오른쪽에 띄우고 화면 밖으로 나가면 왼쪽으로 뒤집음
/// 창이 닫혀 있으면 포커스 카드 옆에 작은 [i] 배지로 볼 수 있다는 걸 알려줌
/// </summary>
public class ModuleInfoView : MonoBehaviour
{
    private const string _ATTACK = "payload";
    private const string _CLOCK = "clock";
    private const string _RANGE = "range";
    private const string _CANCEL = "cancel";
    private const string _CRIT = "crit";
    private const string _PEN = "penetration";
    private const string _INFO_ATTACK = "info_attack";
    private const string _INFO_CLOCK = "info_clock";
    private const string _INFO_RANGE = "info_range";
    private const string _INFO_CRIT = "info_crit";
    private const string _INFO_PEN = "info_pen";
    private const string _INFO_HINT = "info_hint";
    private const string _INTEGRITY = "integrity";

    private const string MODULE_FORMAT = "{0}.so";
    private const string PATCH_FORMAT = "{0}.patch";
    private const string PATCH_PREFIX = "patch_";
    // 같은 줄 오른쪽 정렬 (줄 높이 0으로 겹쳐 그림)
    private const string SAME_LINE_RIGHT = "<line-height=0>\n<align=right>";
    private const string SAME_LINE_END = "</align><line-height=1em>\n";
    private const string COL_VALUE = "<pos=28%>";
    private const string COL_DESC = "<pos=46%>";

    private const float GAP = 12f;
    private const float BADGE_GAP = 6f;
    private const float PADDING = 20f;

    [SerializeField] private RectTransform _panel;
    [SerializeField] private TMP_Text _text;

    [Tooltip("이 영역 밖으로 안 나가게 (보통 Canvas)")]
    [SerializeField] private RectTransform _bounds;

    [Header("Badge")]
    [SerializeField] private RectTransform _badge;
    [SerializeField] private Button _badgeButton;

    [Tooltip("배지 아래 작은 칸 (언인스톨 판매가), 없는 씬은 비워둠")]
    [SerializeField] private GameObject _badgeNoteBox;
    [SerializeField] private TMP_Text _badgeNote;
    [Tooltip("판매 칸 테두리 (포커스 표시)")]
    [SerializeField] private Outline _badgeNoteOutline;
    [Tooltip("판매가 아래 취소 (없어도 됨)")]
    [SerializeField] private Button _badgeCancel;
    [SerializeField] private TMP_Text _badgeCancelLabel;
    [SerializeField] private Image _badgeCancelBackground;

    /// <summary>
    /// [i] 배지 클릭 (키 누른 것과 같게 처리)
    /// </summary>
    public event Action OnBadgeClick;
    public event Action OnBadgeCancel;
    public event Action OnBadgeNoteClick;

    public bool IsOpen => _panel.gameObject.activeSelf;

    private RectTransform _target;
    private RectTransform _badgeTarget;
    private readonly Vector3[] _corners = new Vector3[4];
    private readonly Vector3[] _boundCorners = new Vector3[4];
    private readonly StringBuilder _builder = new();

    private void Awake()
    {
        _badgeButton.onClick.AddListener(() => OnBadgeClick?.Invoke());
        if (_badgeNoteBox != null)
            PointerInput.GetOrAdd(_badgeNoteBox).OnClick += () => OnBadgeNoteClick?.Invoke();

        if (_badgeCancel != null)
        {
            _badgeCancel.onClick.AddListener(() => OnBadgeCancel?.Invoke());
            _badgeCancelLabel.text = UIText.Get(_CANCEL);
        }
        Clear();
    }

    /// <param name="patches">장착된 패치 (없으면 null)</param>
    public void Show(CommandData data, IReadOnlyList<PatchModel> patches, RectTransform target)
    {
        Open(BuildModuleText(data, patches), target);
    }

    /// <summary>
    /// 프로그램 설명 (무결성, 공격력)
    /// </summary>
    public void ShowProgram(ProgramData data, RectTransform target)
    {
        Open(BuildProgramText(data), target);
    }

    /// <summary>
    /// 창은 닫힌 채로 포커스 카드 옆에 [i] 배지만
    /// </summary>
    public void ShowBadge(RectTransform target)
    {
        _badgeTarget = target;
        _badge.gameObject.SetActive(true);
        PlaceBadge();
    }

    /// <summary>
    /// 창만 닫음 (배지는 부르는 쪽에서 다시 띄움)
    /// </summary>
    public void Close()
    {
        _target = null;
        _panel.gameObject.SetActive(false);
    }

    /// <summary>
    /// 창, 배지 둘 다 숨김
    /// </summary>
    public void Clear()
    {
        Close();
        _badgeTarget = null;
        _badge.gameObject.SetActive(false);
        SetBadgeNote(null);
    }

    /// <summary>
    /// 배지 아래 글 (null이면 숨김)
    /// </summary>
    /// <param name="isCancelFocused">true면 취소, false면 판매 칸에 포커스</param>
    public void SetBadgeNote(string note, bool showCancel = false, bool isCancelFocused = false)
    {
        if (_badgeNoteBox == null)
            return;

        var hasNote = !string.IsNullOrEmpty(note);
        _badgeNote.text = note ?? string.Empty;
        _badgeNoteBox.SetActive(hasNote);

        if (_badgeNoteOutline != null)
            _badgeNoteOutline.effectColor = isCancelFocused ? ColorPalette.BorderDefault : ColorPalette.Highlightened;

        if (_badgeCancel != null)
            _badgeCancel.gameObject.SetActive(hasNote && showCancel);

        if (_badgeCancelBackground != null)
            _badgeCancelBackground.color = isCancelFocused ? ColorPalette.Highlightened : ColorPalette.DefaultText;
    }

    private void Open(string text, RectTransform target)
    {
        _badgeTarget = null;
        _badge.gameObject.SetActive(false);

        _target = target;
        _panel.gameObject.SetActive(true);

        _text.text = text;

        // 글 길이에 맞춰 높이
        _panel.sizeDelta = new Vector2(_panel.sizeDelta.x, _text.preferredHeight + PADDING * 2f);
        Place();
    }

    // 스크롤로 카드가 움직여도 따라감
    private void LateUpdate()
    {
        if (_target != null)
            Place();

        if (_badgeTarget != null)
            PlaceBadge();
    }

    // 대상 오른쪽 위 바깥, 넘치면 왼쪽 위 바깥
    private void PlaceBadge()
    {
        _badgeTarget.GetWorldCorners(_corners);
        var topLeft = _corners[1];
        var topRight = _corners[2];

        _badge.pivot = new Vector2(0f, 1f);
        _badge.position = topRight;
        _badge.anchoredPosition += new Vector2(BADGE_GAP, 0f);

        _bounds.GetWorldCorners(_boundCorners);
        _badge.GetWorldCorners(_corners);

        if (_corners[2].x > _boundCorners[2].x)
        {
            _badge.pivot = new Vector2(1f, 1f);
            _badge.position = topLeft;
            _badge.anchoredPosition -= new Vector2(BADGE_GAP, 0f);
        }
    }

    private void Place()
    {
        _target.GetWorldCorners(_corners);
        var leftMid = (_corners[0] + _corners[1]) * 0.5f;
        var rightMid = (_corners[2] + _corners[3]) * 0.5f;

        _panel.pivot = new Vector2(0f, 0.5f);
        _panel.position = rightMid;
        _panel.anchoredPosition += new Vector2(GAP, 0f);

        _bounds.GetWorldCorners(_boundCorners);
        _panel.GetWorldCorners(_corners);

        // 오른쪽이 넘치면 대상 왼쪽으로
        if (_corners[2].x > _boundCorners[2].x)
        {
            _panel.pivot = new Vector2(1f, 0.5f);
            _panel.position = leftMid;
            _panel.anchoredPosition -= new Vector2(GAP, 0f);
            _panel.GetWorldCorners(_corners);
        }

        // 위아래로 넘치면 안쪽으로 밀기
        var shift = 0f;
        if (_corners[1].y > _boundCorners[1].y)
            shift = _boundCorners[1].y - _corners[1].y;
        else if (_corners[0].y < _boundCorners[0].y)
            shift = _boundCorners[0].y - _corners[0].y;

        _panel.position += new Vector3(0f, shift, 0f);
    }

    private string BuildModuleText(CommandData data, IReadOnlyList<PatchModel> patches)
    {
        var dim = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        var hl = ColorUtility.ToHtmlStringRGB(ColorPalette.Highlightened);

        _builder.Clear();

        // 이름 줄 오른쪽 끝에 클럭 칸, 그 아래 오른쪽에 클럭 설명 (카드와 같은 자리)
        _builder.Append($"<size=120%><color=#{hl}>{string.Format(MODULE_FORMAT, data.GetName())}</color></size>");
        _builder.Append($"{SAME_LINE_RIGHT}<size=120%>{data.GetClockDots()}</size>{SAME_LINE_END}");
        _builder.Append($"<align=right><color=#{dim}><size=85%>{UIText.Get(_CLOCK)} {data.GetClock()}: {UIText.Get(_INFO_CLOCK)}</size></color></align>\n");

        var desc = data.GetDesc();
        if (desc != null)
        {
            for (int i = 0, iMax = desc.Length; i < iMax; i++)
                _builder.Append(desc[i]).Append('\n');
        }

        _builder.Append('\n');
        // 카드와 같은 순서, 서포트형은 있는 값만
        if (data.maxRange > 0)
            AppendStat(_RANGE, data.GetRange(), _INFO_RANGE, dim);

        if (data.type == CommandType.Attack)
        {
            AppendStat(_ATTACK, data.GetPayload(), _INFO_ATTACK, dim);
            AppendStat(_PEN, data.GetPenetrationBonus(), _INFO_PEN, dim);
            AppendStat(_CRIT, data.GetCriticalMultiplier(), _INFO_CRIT, dim);
        }

        if (patches != null && patches.Count > 0)
        {
            _builder.Append('\n');
            for (int i = 0, iMax = patches.Count; i < iMax; i++)
            {
                var patch = patches[i].Data;
                var name = string.Format(PATCH_FORMAT, patch.id.Replace(PATCH_PREFIX, string.Empty));
                _builder.Append($"+ {name}  <color=#{dim}>{patch.GetDesc()}</color>\n");
            }
        }

        _builder.Append($"\n<size=80%><color=#{dim}>{UIText.Get(_INFO_HINT)}</color></size>");
        return _builder.ToString();
    }

    private string BuildProgramText(ProgramData data)
    {
        var dim = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        var hl = ColorUtility.ToHtmlStringRGB(ColorPalette.Highlightened);

        // 무결성, 공격력 설명은 UIText desc 그대로
        _builder.Clear();
        _builder.Append($"<size=120%><color=#{hl}>./{data.GetName()}</color></size>\n\n");
        AppendStatText(UIText.Get(_INTEGRITY), data.GetInt(), UIText.GetDesc(_INTEGRITY), dim);
        AppendStatText(UIText.Get(_ATTACK), data.GetPayloadBonus(), UIText.GetDesc(_ATTACK), dim);
        _builder.Append($"\n<size=80%><color=#{dim}>{UIText.Get(_INFO_HINT)}</color></size>");
        return _builder.ToString();
    }

    private void AppendStat(string labelKey, string value, string descKey, string dim)
    {
        AppendStatText(UIText.Get(labelKey), value, UIText.Get(descKey), dim);
    }

    private void AppendStatText(string label, string value, string desc, string dim)
    {
        _builder.Append($"{label}{COL_VALUE}{value}{COL_DESC}<color=#{dim}><size=85%>{desc}</size></color>\n");
    }
}
