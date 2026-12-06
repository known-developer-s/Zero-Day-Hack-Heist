using System;

/// <summary>
/// 패치를 끼울 수 있는 모듈 타입
/// </summary>
public enum PatchTarget
{
    ALL,
    ATTACK,
    SUPPORT,
}

[Serializable]
public class PatchData
{
    public string id;
    public string descKo;
    public string descEn;
    public string[] effects;
    public PatchTarget moduleType;

    public string GetDesc()
    {
        return SettingManager.Instance.Language switch
        {
            LANGUAGE.Ko => descKo,
            LANGUAGE.En => descEn,
            _ => descEn,
        };
    }

    /// <summary>
    /// 설명 뒤에 전용 타입 붙임 (모두면 그대로)
    /// </summary>
    public string GetDescWithTarget()
    {
        if (moduleType == PatchTarget.ALL)
            return GetDesc();

        var key = moduleType == PatchTarget.ATTACK ? "patch_only_attack" : "patch_only_support";
        return $"[{UIText.Get(key)}] {GetDesc()}";
    }

    /// <summary>
    /// 이 모듈 타입에 끼울 수 있는지
    /// </summary>
    public bool CanInstallOn(CommandType type)
    {
        return moduleType switch
        {
            PatchTarget.ATTACK => type == CommandType.Attack,
            PatchTarget.SUPPORT => type == CommandType.Support,
            _ => true,
        };
    }
}
