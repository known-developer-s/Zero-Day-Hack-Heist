using UnityEngine.UI;
using TMPro;
using UnityEngine;
using System.Collections.Generic;

public class CommandCardView : MonoBehaviour, IBindable<CommandData>
{
    [SerializeField] private RectTransform _rect;

    [Header("HeaderSection")]
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _name;

    [Header("StatsSection")]
    [SerializeField] private TextMeshProUGUI _clock;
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
    private List<EffectItemView> _effectList = new ();

    public void Bind(CommandData data)
    {
        if (data == null)
        {
            Debug.LogError("Tried to bind but data is null");
            return;
        }

        // TODO: 아이콘 
        _name.text = data.GetName();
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
