using System;

[Serializable]
public class PatchData
{
    public string id;
    public string descKo;
    public string descEn;
    public string[] effects;

    public string GetDesc()
    {
        return SettingManager.Instance.Language switch
        {
            LANGUAGE.Ko => descKo,
            LANGUAGE.En => descEn,
            _ => descEn,
        };
    }
}
