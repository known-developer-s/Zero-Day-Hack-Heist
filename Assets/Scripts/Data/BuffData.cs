using System;

[Serializable]
public class BuffData
{
    public BuffKeyword id;
    public string nameKo;
    public string descKo;
    public string nameEn;
    public string descEn;
    public BuffType type;
    public bool isVolatile;

    public string GetName()
    {
        return SettingManager.Instance.Language == LANGUAGE.Ko ? nameKo : nameEn;
    }

    public string GetDesc()
    {
        return SettingManager.Instance.Language == LANGUAGE.Ko ? descKo : descEn;
    }
}
