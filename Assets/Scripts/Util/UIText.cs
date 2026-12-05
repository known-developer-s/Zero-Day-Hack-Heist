/// <summary>
/// UI 텍스트 조회
/// 데이터 없으면 id 그대로 표시
/// </summary>
public static class UIText
{
    public static string Get(string id)
    {
        var text = DataLoader.GetUIText(id);
        if (text == null)
            return id;

        return text.GetName();
    }

    public static string GetDesc(string id)
    {
        var text = DataLoader.GetUIText(id);
        if (text == null)
            return id;

        return text.GetDesc();
    }
}
