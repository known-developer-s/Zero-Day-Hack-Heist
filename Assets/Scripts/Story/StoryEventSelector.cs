using System;
using System.Collections.Generic;

/// <summary>
/// 스토리 규칙 판정 결과
/// </summary>
public readonly struct StoryEventResult
{
    public static readonly StoryEventResult Empty = new(StoryEventMode.NONE, string.Empty, StoryViewType.DIALOGUE, 0);

    public readonly StoryEventMode Mode;
    public readonly string GroupId;
    public readonly StoryViewType View;

    /// <summary>
    /// 뽑힌 규칙 id (없으면 0)
    /// </summary>
    public readonly int RuleId;

    public bool IsAppear => Mode != StoryEventMode.NONE;

    public StoryEventResult(StoryEventMode mode, string groupId, StoryViewType view, int ruleId)
    {
        Mode = mode;
        GroupId = groupId;
        View = view;
        RuleId = ruleId;
    }
}

/// <summary>
/// 시점, 슬롯별 스토리 판정
/// priority 제일 높은 규칙들 중에서 weight로 하나 뽑음
/// </summary>
public class StoryEventSelector
{
    private static readonly int TRIGGER_COUNT = Enum.GetValues(typeof(StoryTrigger)).Length;
    private static readonly int SLOT_COUNT = Enum.GetValues(typeof(StoryEventSlot)).Length;

    // 시점, 슬롯별로 나눠둠
    private readonly StoryEventRule[][] _buckets;

    public int RuleCount => _ruleCount;
    private readonly int _ruleCount;

    public StoryEventSelector(StoryEventRule[] rules)
    {
        var lists = new List<StoryEventRule>[TRIGGER_COUNT * SLOT_COUNT];
        for (int i = 0, iMax = lists.Length; i < iMax; i++)
            lists[i] = new List<StoryEventRule>();

        for (int i = 0, iMax = rules.Length; i < iMax; i++)
            lists[GetBucketIndex(rules[i].Trigger, rules[i].Slot)].Add(rules[i]);

        _buckets = new StoryEventRule[lists.Length][];
        for (int i = 0, iMax = lists.Length; i < iMax; i++)
            _buckets[i] = lists[i].ToArray();

        _ruleCount = rules.Length;
    }

    public StoryEventResult Evaluate(StoryTrigger trigger, in StoryContext context, IRandom random)
    {
        return Evaluate(trigger, StoryEventSlot.MAIN, context, random);
    }

    public StoryEventResult Evaluate(StoryTrigger trigger, StoryEventSlot slot, in StoryContext context, IRandom random)
    {
        var rules = _buckets[GetBucketIndex(trigger, slot)];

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
            return StoryEventResult.Empty;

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

        return StoryEventResult.Empty;
    }

    /// <summary>
    /// 대사 데이터에 없는 groupId를 쓰는 규칙 찾기 (로드할 때 경고용)
    /// </summary>
    public void FindMissingGroups(DialogueManager dialogues, List<ParseError> errors)
    {
        for (int i = 0, iMax = _buckets.Length; i < iMax; i++)
        {
            var rules = _buckets[i];
            for (int j = 0, jMax = rules.Length; j < jMax; j++)
            {
                var rule = rules[j];
                if (string.IsNullOrEmpty(rule.GroupId) || dialogues.HasGroup(rule.GroupId))
                    continue;

                errors.Add(new ParseError(0, rule.Id, $"DialogueData에 없는 groupId: '{rule.GroupId}'", isWarning: true));
            }
        }
    }

    private static int GetBucketIndex(StoryTrigger trigger, StoryEventSlot slot)
    {
        return (int)trigger * SLOT_COUNT + (int)slot;
    }

    private static StoryEventResult ToResult(StoryEventRule rule)
    {
        return new StoryEventResult(rule.Mode, rule.GroupId, rule.View, rule.Id);
    }
}
