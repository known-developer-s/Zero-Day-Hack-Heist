using System;

[Serializable]
public class CommandData
{
    public string id;
    public string nameKo = string.Empty;
    public string nameEn = string.Empty;
    public string descKo = string.Empty;
    public string descEn = string.Empty;
    public CommandType type = CommandType.None;
    public int minRange;
    public int maxRange;
    public int clockCost;
    public int penModifier;
    public int payload;
    public float criticalMultiplier;

    // 서포트 쿨타임 (라운드, 비우면 1)
    public int cooldown;

    // 효과 대상과 수 (비우면 1명)
    public TargetType targetType;
    public int targetCount;
    public string[] effects;

    public string GetName()
    {
        return SettingManager.Instance.Language switch
        {
            LANGUAGE.Ko => nameKo,
            LANGUAGE.En => nameEn,
            _ => nameEn,
        };
    }

    public string[] GetDesc()
    {
        return SettingManager.Instance.Language switch
        {
            LANGUAGE.Ko => string.IsNullOrEmpty(descKo) ? null : descKo.Split('\n'),
            LANGUAGE.En => string.IsNullOrEmpty(descEn) ? null : descEn.Split('\n'),
            _ => string.IsNullOrEmpty(descEn) ? null : descEn.Split('\n'),
        };
    }

    public string GetClock()
    {
        return clockCost.ToString();
    }

    // 클럭은 최대 6이라 칸으로 표시
    private const int MAX_CLOCK_DOTS = 6;
    private const char CLOCK_DOT = '■';

    /// <summary>
    /// ■■■ 형태 (카드 오른쪽 위)
    /// </summary>
    public string GetClockDots()
    {
        return new string(CLOCK_DOT, Math.Clamp(clockCost, 0, MAX_CLOCK_DOTS));
    }

    public int GetTargetCount()
    {
        return targetCount > 0 ? targetCount : 1;
    }

    public int GetCooldown()
    {
        return cooldown > 0 ? cooldown : 1;
    }

    public string GetRange()
    {
        return $"{minRange}-{maxRange}";
    }

    public string GetPenetrationBonus()
    {
        return penModifier.ToString();
    }

    public string GetPayload()
    {
        return payload.ToString();
    }

    public string GetCriticalMultiplier()
    {
        return $"x{criticalMultiplier}";
    }
}
