using System;
using System.Collections.Generic;

/// <summary>
/// groupId별 대사 묶음
/// </summary>
public sealed class DialogueTable
{
    // 키는 Ordinal 비교
    private readonly Dictionary<string, DialogueEntry[]> _groups;

    public int GroupCount => _groups.Count;

    public DialogueTable(Dictionary<string, DialogueEntry[]> groups)
    {
        _groups = groups ?? new Dictionary<string, DialogueEntry[]>(StringComparer.Ordinal);
    }

    public bool TryGetGroup(string groupId, out DialogueEntry[] entries)
    {
        if (string.IsNullOrEmpty(groupId))
        {
            entries = null;
            return false;
        }

        return _groups.TryGetValue(groupId, out entries);
    }

    public Dictionary<string, DialogueEntry[]>.Enumerator GetEnumerator()
    {
        return _groups.GetEnumerator();
    }
}
