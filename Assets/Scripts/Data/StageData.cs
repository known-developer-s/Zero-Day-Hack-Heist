using System;

/// <summary>
/// 보안 등급(스테이지) 데이터
/// id = 등급 번호
/// </summary>
[Serializable]
public class StageData
{
    public string id;
    public string nameKo;
    public string nameEn;
    public string descKo;
    public string descEn;

    public string GetName()
    {
        return SettingManager.Instance.Language switch
        {
            LANGUAGE.Ko => nameKo,
            LANGUAGE.En => nameEn,
            _ => null
        };
    }

    public string GetDesc()
    {
        return SettingManager.Instance.Language switch
        {
            LANGUAGE.Ko => descKo,
            LANGUAGE.En => descEn,
            _ => null
        };
    }
}
