using System.Collections.Generic;

/// <summary>
/// 시작/실패/클리어 대사 그룹 선택
/// </summary>
public class StorySelector
{
    public const string OPEN_FIRST = "OPEN_FIRST";
    public const string OPEN_PRE_CLEAR = "OPEN_PRE_CLEAR";
    public const string OPEN_POST_CLEAR = "OPEN_POST_CLEAR";
    public const string OPEN_POST_OBS = "OPEN_POST_OBS";
    public const string CLEAR = "CLEAR";

    private const string FAIL_PREFIX = "FAIL_";
    private const int MAX_FAIL_TIER = 99;

    // FAIL_01, FAIL_02... 로드할 때 미리 만들어둠
    private readonly string[] _failGroupIds;

    public int FailTierCount => _failGroupIds.Length;

    public StorySelector(DialogueManager dialogues)
    {
        var failGroups = new List<string>();
        for (int tier = 1; tier <= MAX_FAIL_TIER; tier++)
        {
            var groupId = $"{FAIL_PREFIX}{tier:00}";
            if (!dialogues.HasGroup(groupId))
                break;

            failGroups.Add(groupId);
        }

        _failGroupIds = failGroups.ToArray();
    }

    /// <summary>
    /// 우선순위: 최초 시작 > 방해꾼을 만난 뒤 > 클리어 이후 > 클리어 이전
    /// </summary>
    public string GetOpeningGroupId(in StoryContext context)
    {
        if (context.IsFirstPlay)
            return OPEN_FIRST;

        if (context.HasMetHinderer)
            return OPEN_POST_OBS;

        if (context.Cycle >= 2)
            return OPEN_POST_CLEAR;

        return OPEN_PRE_CLEAR;
    }

    /// <summary>
    /// 회차별 실패 그룹 (1회차 FAIL_01, 데이터보다 회차가 높으면 마지막 단계)
    /// </summary>
    public string GetFailGroupId(in StoryContext context)
    {
        if (_failGroupIds.Length == 0)
            return null;

        var tier = context.Cycle;
        if (tier < 1)
            tier = 1;

        if (tier > _failGroupIds.Length)
            tier = _failGroupIds.Length;

        return _failGroupIds[tier - 1];
    }

    public string GetClearGroupId()
    {
        return CLEAR;
    }
}
