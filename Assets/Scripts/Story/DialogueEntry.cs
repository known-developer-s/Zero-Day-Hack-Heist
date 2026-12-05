using System.Collections.Generic;

/// <summary>
/// 대사 묶음 하나 (id + 대사 줄들)
/// </summary>
public sealed class DialogueEntry
{
    public int Id => _id;
    private readonly int _id;

    public DialogueType Type => _type;
    private readonly DialogueType _type;

    public string GroupId => _groupId;
    private readonly string _groupId;

    public SpeakerColor Color => _color;
    private readonly SpeakerColor _color;

    /// <summary>
    /// 화자 닉네임 (SYSTEM이면 빈 문자열)
    /// </summary>
    public string Nickname => _nickname;
    private readonly string _nickname;

    public int LineCount => _linesKo.Length;

    // 외부에서 수정 못 하게 읽기 전용으로 노출
    public IReadOnlyList<string> LinesKo => _linesKo;
    private readonly string[] _linesKo;

    public IReadOnlyList<string> LinesEn => _linesEn;
    private readonly string[] _linesEn;

    public DialogueEntry(int id, DialogueType type, string groupId, SpeakerColor color, string nickname, string[] linesKo, string[] linesEn)
    {
        _id = id;
        _type = type;
        _groupId = groupId;
        _color = color;
        _nickname = nickname ?? string.Empty;
        _linesKo = linesKo;
        _linesEn = linesEn;
    }

    /// <summary>
    /// 언어별 대사 한 줄 (영어 없으면 한국어)
    /// </summary>
    public string GetLine(int index, LANGUAGE language)
    {
        if (language == LANGUAGE.En && !string.IsNullOrEmpty(_linesEn[index]))
            return _linesEn[index];

        return _linesKo[index];
    }
}
