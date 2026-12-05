using System.Collections.Generic;

/// <summary>
/// StoryEventData.csv 파서
/// </summary>
public static class StoryEventCsvParser
{
    private const int COL_ID = 0;
    private const int COL_TRIGGER = 1;
    private const int COL_SLOT = 2;
    private const int COL_PRIORITY = 3;
    private const int COL_CYCLE_MIN = 4;
    private const int COL_CYCLE_MAX = 5;
    private const int COL_SECTOR = 6;
    private const int COL_FAIL_MIN = 7;
    private const int COL_FIRST_PLAY = 8;
    private const int COL_MET_HINDERER = 9;
    private const int COL_MODE = 10;
    private const int COL_WEIGHT = 11;
    private const int COL_GROUP_ID = 12;

    private static readonly string[] REQUIRED_COLUMNS =
    {
        "id", "trigger", "slot", "priority", "cycleMin", "cycleMax", "sector", "failMin",
        "firstPlay", "metHinderer", "mode", "weight", "groupId",
    };

    public static StoryEventRule[] Parse(string csvText, List<ParseError> errors)
    {
        var rules = new List<StoryEventRule>();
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

        // 없어도 됨 (없으면 전부 DIALOGUE)
        var colView = CsvReader.FindColumn(header, "view");

        var usedIds = new HashSet<int>();

        for (int i = 1, iMax = rows.Count; i < iMax; i++)
        {
            var row = rows[i];
            var excelRow = i + 1;

            if (CsvReader.IsEmptyRow(row))
                continue;

            if (!TryParseInt(row, columns[COL_ID], excelRow, 0, "id", errors, out var id))
                continue;

            if (!usedIds.Add(id))
            {
                errors.Add(new ParseError(excelRow, id, "id 중복"));
                continue;
            }

            if (!TryParseEnum<StoryTrigger>(row, columns[COL_TRIGGER], excelRow, id, "trigger", false, errors, out var trigger)
                || !TryParseEnum<StoryEventSlot>(row, columns[COL_SLOT], excelRow, id, "slot", true, errors, out var slot)
                || !TryParseEnum<StoryFlag>(row, columns[COL_FIRST_PLAY], excelRow, id, "firstPlay", true, errors, out var firstPlay)
                || !TryParseEnum<StoryFlag>(row, columns[COL_MET_HINDERER], excelRow, id, "metHinderer", true, errors, out var metHinderer)
                || !TryParseEnum<StoryEventMode>(row, columns[COL_MODE], excelRow, id, "mode", false, errors, out var mode)
                || !TryParseEnum<StoryViewType>(row, colView, excelRow, id, "view", true, errors, out var view))
            {
                continue;
            }

            if (!TryParseInt(row, columns[COL_PRIORITY], excelRow, id, "priority", errors, out var priority)
                || !TryParseInt(row, columns[COL_CYCLE_MIN], excelRow, id, "cycleMin", errors, out var cycleMin)
                || !TryParseInt(row, columns[COL_CYCLE_MAX], excelRow, id, "cycleMax", errors, out var cycleMax)
                || !TryParseInt(row, columns[COL_SECTOR], excelRow, id, "sector", errors, out var sector)
                || !TryParseInt(row, columns[COL_FAIL_MIN], excelRow, id, "failMin", errors, out var failMin)
                || !TryParseInt(row, columns[COL_WEIGHT], excelRow, id, "weight", errors, out var weight))
            {
                continue;
            }

            // 섹터 진입만 방해꾼/조력자 슬롯을 씀
            var isSectorEnter = trigger == StoryTrigger.SECTOR_ENTER;
            if (isSectorEnter == (slot == StoryEventSlot.MAIN))
            {
                var need = isSectorEnter ? "HINDER 또는 HELP" : "빈 칸(MAIN)";
                errors.Add(new ParseError(excelRow, id, $"{trigger}의 slot은 {need}이어야 함"));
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

            var groupId = CsvReader.GetField(row, columns[COL_GROUP_ID]);
            if (mode == StoryEventMode.FIXED && string.IsNullOrEmpty(groupId))
                errors.Add(new ParseError(excelRow, id, "FIXED인데 groupId가 비어 있음", isWarning: true));

            rules.Add(new StoryEventRule(id, trigger, slot, priority, cycleMin, cycleMax, sector, failMin,
                firstPlay, metHinderer, mode, weight, groupId, view));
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

    // allowEmpty면 빈 칸은 enum 첫 번째 값 (MAIN, ANY, DIALOGUE)
    private static bool TryParseEnum<T>(string[] row, int column, int excelRow, int id, string name, bool allowEmpty, List<ParseError> errors, out T value)
        where T : struct, System.Enum
    {
        var text = CsvReader.GetField(row, column);
        if (string.IsNullOrEmpty(text) && allowEmpty)
        {
            value = default;
            return true;
        }

        if (CsvReader.TryParseEnum(text, out value))
            return true;

        errors.Add(new ParseError(excelRow, id, $"알 수 없는 {name}: '{text}'"));
        return false;
    }
}
