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

    /// <summary>
    /// {0} 같은 자리에 값 넣기 (콘솔 로그 등)
    /// </summary>
    public static string Format(string id, params object[] args)
    {
        return string.Format(Get(id), args);
    }

    public static string GetDesc(string id)
    {
        var text = DataLoader.GetUIText(id);
        if (text == null)
            return id;

        return text.GetDesc();
    }
}
