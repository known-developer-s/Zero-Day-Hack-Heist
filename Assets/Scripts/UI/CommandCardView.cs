using UnityEngine.UI;
using TMPro;
using UnityEngine;
using System.Collections.Generic;

public class CommandCardView : MonoBehaviour, IBindable<CommandData>
{

    [SerializeField] private RectTransform _rect;

    [Header("HeaderSection")]
    [SerializeField] private Image _icon;

    [Tooltip("비워두면 기본 네모에 색만 바뀜")]
    [SerializeField] private Sprite _attackIcon;
    [SerializeField] private Sprite _supportIcon;
    [SerializeField] private TextMeshProUGUI _name;

    [Header("StatsSection")]
    [SerializeField] private TextMeshProUGUI _clock;

    [Tooltip("카드 오른쪽 위 클럭 칸 (레이아웃 무시)")]
    [SerializeField] private TextMeshProUGUI _clockDots;
    [SerializeField] private TextMeshProUGUI _range;
    private bool _atkToggle = true;
    [SerializeField] private CanvasGroup _atkGroup;
    [SerializeField] private TextMeshProUGUI _penetrationBonus;
    [SerializeField] private TextMeshProUGUI _payload;
    [SerializeField] private TextMeshProUGUI _criticalMultiplier;

    [Header("EffectsSection")]
    private bool _effectToggle = true;
    [SerializeField] private CanvasGroup _effectGroup;
    [SerializeField] private LayoutElement _effectLayout;
    [SerializeField] private Transform _effectParent;

    [Header("Compact")]
    [SerializeField] private GameObject _statsSection;
    [SerializeField] private GameObject _effectSection;
    private List<EffectItemView> _effectList = new ();

    public void Bind(CommandData data)
    {
        if (data == null)
        {
            Debug.LogError("Tried to bind but data is null");
            return;
        }

        // 공격형, 서포트형 아이콘과 색
        var isAttack = data.type == CommandType.Attack;
        var icon = isAttack ? _attackIcon : _supportIcon;
        if (icon != null)
            _icon.sprite = icon;
        _icon.color = ColorPalette.GetModuleTypeColor(data.type);

        // 클럭은 카드 오른쪽 위에 칸으로
        _name.text = data.GetName();
        _clockDots.text = data.GetClockDots();
        _clock.text = data.GetClock();
        _range.text = data.GetRange();

        if (data.type == CommandType.Attack)
        {
            SetAttackStatsVisible(true);

            _penetrationBonus.text = data.GetPenetrationBonus();
            _payload.text = data.GetPayload();
            _criticalMultiplier.text = data.GetCriticalMultiplier();
        }
        else
        {
            SetAttackStatsVisible(false);
        }

        ClearEffectList();
        if (data.GetDesc() is { } effectArray  && effectArray.Length > 0)
        {
            SetEffectSectionVisible(true);
            for(int i = 0, iMax = effectArray.Length; i<iMax; i++)
            {
                AddEffectItem(effectArray[i]);
            }
        }
        else
        {
            SetEffectSectionVisible(false);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
    }

    /// <summary>
    /// 접힌 상태: 이름과 클럭 줄만 (런 씬 왼쪽 패널)
    /// </summary>
    public void SetCompact(bool isCompact)
    {
        _statsSection.SetActive(!isCompact);
        _effectSection.SetActive(!isCompact);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
    }

    public float GetPreferredHeight()
    {
        // 헤더 영역 (이름, 코스트 등) - 고정
        var headerHeight = 50f;

        // Effect 텍스트 높이 - TMP로 계산
        var effectHeight = 0f;
        if(_effectList.Count > 0)
        {
            for(int i = 0, iMax = _effectList.Count; i<iMax; i++)
            {
                effectHeight += _effectList[i].GetPreferredHeight();
                effectHeight += 10f;
            }
        }

        var padding = 20f;

        return headerHeight + effectHeight + padding;
    }

    private void SetAttackStatsVisible(bool visible)
    {
        if (_atkToggle == visible)
            return;

        _atkToggle = visible;
        _atkGroup.alpha = visible ? 1f : 0f;
    }

    private void SetEffectSectionVisible(bool visible)
    {
        if (_effectToggle == visible)
            return;

        _effectToggle = visible;
        _effectGroup.alpha = visible ? 1f : 0f;
        _effectLayout.ignoreLayout = !visible;
    }

    private void ClearEffectList()
    {
        for (int i = 0, iMax = _effectList.Count; i < iMax; i++)
        {
            PoolManager.Instance.ReleaseEffectItem(_effectList[i]);
        }
        _effectList.Clear();
    }

    private void AddEffectItem(string effect)
    {
        var effectItem = PoolManager.Instance.GetEffectItem();
        effectItem.transform.SetParent(_effectParent, false);
        effectItem.SetDesc(effect);
        _effectList.Add(effectItem);
    }

    public void SetState(bool isSelected, bool isFocused)
    {
        // 사용 안 함
        throw new System.NotImplementedException();
    }
}
