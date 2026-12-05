using System;

/// <summary>
/// 섹터 데이터 (traceroute 홉 이름)
/// id = 섹터 번호
/// </summary>
[Serializable]
public class SectorData
{
    public string id;
    public string nameKo;
    public string nameEn;
    public string ip;

    public string GetName()
    {
        return SettingManager.Instance.Language switch
        {
            LANGUAGE.Ko => nameKo,
            LANGUAGE.En => nameEn,
            _ => nameEn,
        };
    }
}
