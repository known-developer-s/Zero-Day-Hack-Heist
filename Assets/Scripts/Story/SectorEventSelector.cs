using System.Collections.Generic;

/// <summary>
/// 섹터 진입 판정 결과
/// </summary>
public readonly struct SectorEventResult
{
    public static readonly SectorEventResult Empty = new(SectorEventMode.NONE, string.Empty, 0);

    public readonly SectorEventMode Mode;
    public readonly string GroupId;

    /// <summary>
    /// 뽑힌 규칙 id (없으면 0)
    /// </summary>
    public readonly int RuleId;

    public bool IsAppear => Mode != SectorEventMode.NONE;

    public SectorEventResult(SectorEventMode mode, string groupId, int ruleId)
    {
        Mode = mode;
        GroupId = groupId;
        RuleId = ruleId;
    }
}

/// <summary>
/// 섹터 진입 시 방해꾼/조력자 등장 판정
/// priority 제일 높은 규칙들 중에서 weight로 하나 뽑음
/// </summary>
public class SectorEventSelector
{
    // 슬롯별로 나눠둠
    private readonly SectorEventRule[] _hinderRules;
    private readonly SectorEventRule[] _helpRules;

    public SectorEventSelector(SectorEventRule[] rules)
    {
        var hinder = new List<SectorEventRule>();
        var help = new List<SectorEventRule>();

        for (int i = 0, iMax = rules.Length; i < iMax; i++)
        {
            if (rules[i].Slot == SectorEventSlot.HINDER)
                hinder.Add(rules[i]);
            else
                help.Add(rules[i]);
        }

        _hinderRules = hinder.ToArray();
        _helpRules = help.ToArray();
    }

    public SectorEventResult Evaluate(SectorEventSlot slot, in StoryContext context, IRandom random)
    {
        var rules = slot == SectorEventSlot.HINDER ? _hinderRules : _helpRules;

        // 1. 조건 맞는 규칙 중 최고 priority, weight 합
        var hasMatch = false;
        var topPriority = int.MinValue;
        var totalWeight = 0;

        for (int i = 0, iMax = rules.Length; i < iMax; i++)
        {
            var rule = rules[i];
            if (!rule.IsMatch(context))
                continue;

            if (!hasMatch || rule.Priority > topPriority)
            {
                hasMatch = true;
                topPriority = rule.Priority;
                totalWeight = 0;
            }

            if (rule.Priority == topPriority)
                totalWeight += rule.Weight;
        }

        if (!hasMatch)
            return SectorEventResult.Empty;

        // 2. 최고 priority 규칙 중에서 뽑기
        var roll = totalWeight > 0 ? random.Range(0, totalWeight) : 0;

        for (int i = 0, iMax = rules.Length; i < iMax; i++)
        {
            var rule = rules[i];
            if (rule.Priority != topPriority || !rule.IsMatch(context))
                continue;

            if (totalWeight == 0)
                return ToResult(rule);

            roll -= rule.Weight;
            if (roll < 0)
                return ToResult(rule);
        }

        return SectorEventResult.Empty;
    }

    private static SectorEventResult ToResult(SectorEventRule rule)
    {
        return new SectorEventResult(rule.Mode, rule.GroupId, rule.Id);
    }
}
