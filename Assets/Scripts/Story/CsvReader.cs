using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// CSV 파서 (RFC 4180)
/// 따옴표 안의 쉼표, 줄바꿈 처리
/// </summary>
public static class CsvReader
{
    private const char BOM = '﻿';

    /// <summary>
    /// CSV 텍스트를 행별 필드 배열로 변환
    /// 인덱스 + 1 = 엑셀 행 번호
    /// </summary>
    public static List<string[]> Parse(string text)
    {
        var rows = new List<string[]>();
        if (string.IsNullOrEmpty(text))
            return rows;

        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        // BOM 건너뜀
        var start = text[0] == BOM ? 1 : 0;

        for (int i = start, iMax = text.Length; i < iMax; i++)
        {
            var c = text[i];

            if (inQuotes)
            {
                if (c != '"')
                {
                    field.Append(c);
                    continue;
                }

                // "" 이면 따옴표 문자, 아니면 구간 끝
                if (i + 1 < iMax && text[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = false;
                }

                continue;
            }

            switch (c)
            {
                case '"':
                    inQuotes = true;
                    break;

                case ',':
                    fields.Add(field.ToString());
                    field.Clear();
                    break;

                case '\r':
                    break;

                case '\n':
                    EndRow(rows, fields, field);
                    break;

                default:
                    field.Append(c);
                    break;
            }
        }

        // 마지막 줄에 줄바꿈이 없는 경우
        if (field.Length > 0 || fields.Count > 0)
            EndRow(rows, fields, field);

        return rows;
    }

    private static void EndRow(List<string[]> rows, List<string> fields, StringBuilder field)
    {
        fields.Add(field.ToString());
        field.Clear();

        rows.Add(fields.ToArray());
        fields.Clear();
    }

    /// <summary>
    /// 헤더 행에서 컬럼 이름으로 인덱스 찾기 (없으면 -1)
    /// </summary>
    public static int FindColumn(string[] header, string name)
    {
        for (int i = 0, iMax = header.Length; i < iMax; i++)
        {
            if (header[i].Trim() == name)
                return i;
        }

        return -1;
    }

    /// <summary>
    /// 범위 밖이면 빈 문자열
    /// </summary>
    public static string GetField(string[] row, int column)
    {
        if (column < 0 || column >= row.Length)
            return string.Empty;

        return row[column].Trim();
    }

    public static bool IsEmptyRow(string[] row)
    {
        for (int i = 0, iMax = row.Length; i < iMax; i++)
        {
            if (!string.IsNullOrWhiteSpace(row[i]))
                return false;
        }

        return true;
    }

    /// <summary>
    /// 문자열을 enum으로 변환 (숫자 문자열은 실패 처리)
    /// </summary>
    public static bool TryParseEnum<T>(string text, out T value) where T : struct, Enum
    {
        value = default;

        if (string.IsNullOrEmpty(text) || char.IsDigit(text[0]) || text[0] == '-')
            return false;

        return Enum.TryParse(text, false, out value) && Enum.IsDefined(typeof(T), value);
    }
}
