/// <summary>
/// 파싱 에러/경고 하나
/// </summary>
public readonly struct ParseError
{
    /// <summary>
    /// 엑셀 기준 행 번호 (헤더가 1행)
    /// </summary>
    public readonly int Row;

    /// <summary>
    /// 문제가 난 데이터 id (모르면 0)
    /// </summary>
    public readonly int Id;

    public readonly string Message;

    /// <summary>
    /// true면 경고, false면 에러 (데이터 스킵)
    /// </summary>
    public readonly bool IsWarning;

    public ParseError(int row, int id, string message, bool isWarning = false)
    {
        Row = row;
        Id = id;
        Message = message;
        IsWarning = isWarning;
    }

    public override string ToString()
    {
        return $"[{Row}행 / id {Id}] {Message}";
    }
}
