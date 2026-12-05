using System.Collections.Generic;

/// <summary>
/// SectorEventData.csv 파서
/// </summary>
public static class SectorEventCsvParser
{
    private static readonly string[] REQUIRED_COLUMNS =
    {
        "id", "slot", "priority", "cycleMin", "cycleMax", "sector", "failMin", "mode", "weight", "groupId",
    };

    public static SectorEventRule[] Parse(string csvText, List<ParseError> errors)
    {
        var rules = new List<SectorEventRule>();
        var rows = CsvReader.Parse(csvText);

        if (rows.Count == 0)
        {
            errors.Add(new ParseError(0, 0, "CSV가 비어 있음"));
            return rules.ToArray();
        }

        var header = rows[0];
        var columns = new int[REQUIRED_COLUMNS.Length];
        for (int i = 0, iMax = REQUIRED_COLUMNS.Length; i < iMax; i++)
        {
            columns[i] = CsvReader.FindColumn(header, REQUIRED_COLUMNS[i]);
            if (columns[i] >= 0)
                continue;

            errors.Add(new ParseError(1, 0, $"필수 컬럼 누락: {REQUIRED_COLUMNS[i]}"));
            return rules.ToArray();
        }

        var usedIds = new HashSet<int>();

        for (int i = 1, iMax = rows.Count; i < iMax; i++)
        {
            var row = rows[i];
            var excelRow = i + 1;

            if (CsvReader.IsEmptyRow(row))
                continue;

            if (!TryParseInt(row, columns[0], excelRow, 0, "id", errors, out var id))
                continue;

            if (!usedIds.Add(id))
            {
                errors.Add(new ParseError(excelRow, id, "id 중복"));
                continue;
            }

            var slotText = CsvReader.GetField(row, columns[1]);
            if (!CsvReader.TryParseEnum<SectorEventSlot>(slotText, out var slot))
            {
                errors.Add(new ParseError(excelRow, id, $"알 수 없는 slot: '{slotText}'"));
                continue;
            }

            var modeText = CsvReader.GetField(row, columns[7]);
            if (!CsvReader.TryParseEnum<SectorEventMode>(modeText, out var mode))
            {
                errors.Add(new ParseError(excelRow, id, $"알 수 없는 mode: '{modeText}'"));
                continue;
            }

            if (!TryParseInt(row, columns[2], excelRow, id, "priority", errors, out var priority)
                || !TryParseInt(row, columns[3], excelRow, id, "cycleMin", errors, out var cycleMin)
                || !TryParseInt(row, columns[4], excelRow, id, "cycleMax", errors, out var cycleMax)
                || !TryParseInt(row, columns[5], excelRow, id, "sector", errors, out var sector)
                || !TryParseInt(row, columns[6], excelRow, id, "failMin", errors, out var failMin)
                || !TryParseInt(row, columns[8], excelRow, id, "weight", errors, out var weight))
            {
                continue;
            }

            if (cycleMax > 0 && cycleMax < cycleMin)
            {
                errors.Add(new ParseError(excelRow, id, $"cycleMax({cycleMax})가 cycleMin({cycleMin})보다 작음"));
                continue;
            }

            if (weight < 0)
            {
                errors.Add(new ParseError(excelRow, id, "weight는 0 이상이어야 함"));
                continue;
            }

            var groupId = CsvReader.GetField(row, columns[9]);
            if (mode == SectorEventMode.FIXED && string.IsNullOrEmpty(groupId))
            {
                errors.Add(new ParseError(excelRow, id, "FIXED인데 groupId가 비어 있음", isWarning: true));
            }

            rules.Add(new SectorEventRule(id, slot, priority, cycleMin, cycleMax, sector, failMin, mode, weight, groupId));
        }

        return rules.ToArray();
    }

    // 빈 칸은 0
    private static bool TryParseInt(string[] row, int column, int excelRow, int id, string name, List<ParseError> errors, out int value)
    {
        var text = CsvReader.GetField(row, column);
        if (string.IsNullOrEmpty(text))
        {
            value = 0;
            return true;
        }

        if (int.TryParse(text, out value))
            return true;

        errors.Add(new ParseError(excelRow, id, $"{name}가 정수가 아님: '{text}'"));
        return false;
    }
}
