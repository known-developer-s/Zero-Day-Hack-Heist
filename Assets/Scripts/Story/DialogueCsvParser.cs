using System;
using System.Collections.Generic;

/// <summary>
/// DialogueData.csv 파서
/// id가 빈 행은 위 묶음의 다음 대사 줄
/// 다음 줄에 color를 적으면 그 줄부터 화자가 바뀜 (비우면 위 줄 화자 그대로)
/// </summary>
public static class DialogueCsvParser
{
    private const string COL_ID = "id";
    private const string COL_TYPE = "type";
    private const string COL_GROUP = "groupId";
    private const string COL_COLOR = "color";
    private const string COL_NICKNAME = "nickname";
    private const string COL_DESC_KO = "descKo";
    private const string COL_DESC_EN = "descEn";

    // 파싱 중 임시 데이터
    private class EntryBuilder
    {
        public int Id;
        public DialogueType Type;
        public string GroupId;
        public readonly List<SpeakerColor> Colors = new();
        public readonly List<string> Nicknames = new();
        public readonly List<string> LinesKo = new();
        public readonly List<string> LinesEn = new();

        public void AddLine(SpeakerColor color, string nickname, string ko, string en)
        {
            Colors.Add(color);
            Nicknames.Add(nickname);
            LinesKo.Add(ko);
            LinesEn.Add(en);
        }

        public DialogueEntry Build()
        {
            return new DialogueEntry(Id, Type, GroupId, Colors.ToArray(), Nicknames.ToArray(), LinesKo.ToArray(), LinesEn.ToArray());
        }
    }

    public static DialogueTable Parse(string csvText, List<ParseError> errors)
    {
        var groups = new Dictionary<string, List<DialogueEntry>>(StringComparer.Ordinal);
        var rows = CsvReader.Parse(csvText);

        if (rows.Count == 0)
        {
            errors.Add(new ParseError(0, 0, "CSV가 비어 있음"));
            return new DialogueTable(null);
        }

        #region Header

        var header = rows[0];
        var colId = CsvReader.FindColumn(header, COL_ID);
        var colType = CsvReader.FindColumn(header, COL_TYPE);
        var colGroup = CsvReader.FindColumn(header, COL_GROUP);
        var colColor = CsvReader.FindColumn(header, COL_COLOR);
        var colNickname = CsvReader.FindColumn(header, COL_NICKNAME);
        var colDescKo = CsvReader.FindColumn(header, COL_DESC_KO);
        var colDescEn = CsvReader.FindColumn(header, COL_DESC_EN);   // 없어도 됨

        if (colId < 0 || colType < 0 || colGroup < 0 || colColor < 0 || colNickname < 0 || colDescKo < 0)
        {
            errors.Add(new ParseError(1, 0, $"필수 컬럼 누락 ({COL_ID}, {COL_TYPE}, {COL_GROUP}, {COL_COLOR}, {COL_NICKNAME}, {COL_DESC_KO})"));
            return new DialogueTable(null);
        }

        #endregion

        var usedIds = new HashSet<int>();
        EntryBuilder current = null;

        // 스킵한 묶음의 다음 줄도 같이 버림
        var isSkipping = false;

        for (int i = 1, iMax = rows.Count; i < iMax; i++)
        {
            var row = rows[i];
            var excelRow = i + 1;

            if (CsvReader.IsEmptyRow(row))
                continue;

            var idText = CsvReader.GetField(row, colId);
            var descKo = CsvReader.GetField(row, colDescKo);
            var descEn = CsvReader.GetField(row, colDescEn);

            #region Continuation Line

            if (string.IsNullOrEmpty(idText))
            {
                if (isSkipping)
                    continue;

                if (current == null)
                {
                    errors.Add(new ParseError(excelRow, 0, "첫 대사 행에 id가 없음"));
                    isSkipping = true;
                    continue;
                }

                // 다음 줄에 type/groupId는 안 씀
                if (!string.IsNullOrEmpty(CsvReader.GetField(row, colType))
                    || !string.IsNullOrEmpty(CsvReader.GetField(row, colGroup)))
                {
                    errors.Add(new ParseError(excelRow, current.Id, "id가 빈 이어지는 줄에 type/groupId 값이 있음 (무시됨)", isWarning: true));
                }

                // color가 비어 있으면 위 줄 화자 그대로
                var lastIndex = current.Colors.Count - 1;
                var lineColor = current.Colors[lastIndex];
                var lineNickname = current.Nicknames[lastIndex];

                var lineColorText = CsvReader.GetField(row, colColor);
                if (!string.IsNullOrEmpty(lineColorText))
                {
                    if (CsvReader.TryParseEnum<SpeakerColor>(lineColorText, out var parsedColor))
                    {
                        lineColor = parsedColor;
                        lineNickname = CsvReader.GetField(row, colNickname);
                    }
                    else
                    {
                        errors.Add(new ParseError(excelRow, current.Id, $"알 수 없는 color: '{lineColorText}' (위 줄 화자로 처리)", isWarning: true));
                    }
                }

                current.AddLine(lineColor, lineNickname, descKo, descEn);
                continue;
            }

            #endregion

            // 새 묶음이면 이전 묶음 확정
            AddEntry(groups, current);
            current = null;
            isSkipping = true;

            #region New Entry Validation

            if (!int.TryParse(idText, out var id))
            {
                errors.Add(new ParseError(excelRow, 0, $"id가 정수가 아님: '{idText}'"));
                continue;
            }

            if (!usedIds.Add(id))
            {
                errors.Add(new ParseError(excelRow, id, "id 중복"));
                continue;
            }

            var typeText = CsvReader.GetField(row, colType);
            if (!CsvReader.TryParseEnum<DialogueType>(typeText, out var type))
            {
                errors.Add(new ParseError(excelRow, id, $"알 수 없는 type: '{typeText}'"));
                continue;
            }

            var colorText = CsvReader.GetField(row, colColor);
            if (!CsvReader.TryParseEnum<SpeakerColor>(colorText, out var color))
            {
                errors.Add(new ParseError(excelRow, id, $"알 수 없는 color: '{colorText}'"));
                continue;
            }

            var groupId = CsvReader.GetField(row, colGroup);
            if (string.IsNullOrEmpty(groupId))
            {
                errors.Add(new ParseError(excelRow, id, "groupId 누락"));
                continue;
            }

            var nickname = CsvReader.GetField(row, colNickname);
            if (color == SpeakerColor.SYSTEM && !string.IsNullOrEmpty(nickname))
            {
                errors.Add(new ParseError(excelRow, id, "SYSTEM 화자인데 nickname이 있음", isWarning: true));
            }

            #endregion

            current = new EntryBuilder
            {
                Id = id,
                Type = type,
                GroupId = groupId,
            };
            current.AddLine(color, nickname, descKo, descEn);
            isSkipping = false;
        }

        AddEntry(groups, current);

        return new DialogueTable(BakeGroups(groups, errors));
    }

    private static void AddEntry(Dictionary<string, List<DialogueEntry>> groups, EntryBuilder builder)
    {
        if (builder == null)
            return;

        if (!groups.TryGetValue(builder.GroupId, out var list))
        {
            list = new List<DialogueEntry>();
            groups.Add(builder.GroupId, list);
        }

        list.Add(builder.Build());
    }

    // List를 배열로 바꾸고 그룹 검증
    private static Dictionary<string, DialogueEntry[]> BakeGroups(Dictionary<string, List<DialogueEntry>> groups, List<ParseError> errors)
    {
        var result = new Dictionary<string, DialogueEntry[]>(groups.Count, StringComparer.Ordinal);

        foreach (var pair in groups)
        {
            var entries = pair.Value.ToArray();

            // 한 그룹에 SEQ, POOL 섞이면 안 됨
            var isSequence = entries[0].Type.IsSequence();
            for (int i = 1, iMax = entries.Length; i < iMax; i++)
            {
                if (entries[i].Type.IsSequence() == isSequence)
                    continue;

                errors.Add(new ParseError(0, entries[i].Id, $"그룹 '{pair.Key}' 안에 SEQ와 POOL type이 섞여 있음 (첫 묶음 기준 {entries[0].Type}으로 처리)", isWarning: true));
            }

            result.Add(pair.Key, entries);
        }

        return result;
    }
}
