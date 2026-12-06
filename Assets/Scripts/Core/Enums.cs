
public enum LANGUAGE
{
    Ko,
    En,
}

public enum CommandType
{
    None,
    Attack,
    Support,
}

/// <summary>
/// 모듈 효과 대상
/// </summary>
public enum TargetType
{
    ENEMY,          // 적군
    ALLIES,         // 아군 (자기 포함)
    ONLY_ALLIES,    // 아군 (자기 제외)
}

public enum CompareType
{
    Error,          // 파싱 실패
    Equal,          // ==
    NotEqual,       // !=
    Greater,        // >
    GreaterOrEqual, // >=
    Less,           // <
    LessOrEqual,    // <=
}

public enum BuffType
{
    Positive,
    Negative,
    Neutral,
}

public enum DurationTrigger
{
    OnRoundEnd,
    OnRoundStart,
    OnHit,
    OnAttack,
}

public enum BuffKeyword
{
    Error,
    Thorn,
}

public enum HitResultType
{
    Miss,
    Hit,
    Critical,
    Fumble
}

public enum Rarity
{
    Common,
    Uncommon,
    Rare
}