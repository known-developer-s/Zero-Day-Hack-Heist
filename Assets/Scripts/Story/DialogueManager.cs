using System;
using System.Collections.Generic;

/// <summary>
/// 대사 조회
/// groupId로 찾고 POOL은 셔플 백으로 랜덤 출력
/// </summary>
public class DialogueManager
{
    /// <summary>
    /// 그룹 하나의 대사 + 출력 상태
    /// </summary>
    private sealed class DialogueGroup
    {
        public readonly DialogueEntry[] Entries;
        public readonly bool IsSequence;

        // 셔플 백 (한 바퀴 돌기 전엔 중복 없음)
        private readonly int[] _order;
        private int _cursor;
        private int _lastIndex = -1;

        // SEQ 다음 위치
        private int _sequenceIndex;

        public DialogueGroup(DialogueEntry[] entries)
        {
            Entries = entries;
            IsSequence = entries[0].Type.IsSequence();

            _order = new int[entries.Length];
            for (int i = 0, iMax = _order.Length; i < iMax; i++)
            {
                _order[i] = i;
            }

            // 처음 뽑을 때 섞이게 끝에서 시작
            _cursor = _order.Length;
        }

        public DialogueEntry NextRandom(IRandom random)
        {
            if (Entries.Length == 1)
                return Entries[0];

            if (_cursor >= _order.Length)
                Reshuffle(random);

            _lastIndex = _order[_cursor];
            _cursor++;

            return Entries[_lastIndex];
        }

        public DialogueEntry NextSequence()
        {
            var entry = Entries[_sequenceIndex];

            if (_sequenceIndex < Entries.Length - 1)
                _sequenceIndex++;

            return entry;
        }

        public void Reset()
        {
            _cursor = _order.Length;
            _lastIndex = -1;
            _sequenceIndex = 0;
        }

        // Fisher-Yates 셔플
        private void Reshuffle(IRandom random)
        {
            for (int i = _order.Length - 1; i > 0; i--)
            {
                var j = random.Range(0, i + 1);
                (_order[i], _order[j]) = (_order[j], _order[i]);
            }

            // 직전 대사가 바로 또 나오지 않게
            if (_order[0] == _lastIndex)
            {
                var swap = random.Range(1, _order.Length);
                (_order[0], _order[swap]) = (_order[swap], _order[0]);
            }

            _cursor = 0;
        }
    }

    private readonly Dictionary<string, DialogueGroup> _groups;
    private readonly IRandom _random;

    public DialogueManager(DialogueTable table, IRandom random)
    {
        _random = random;
        _groups = new Dictionary<string, DialogueGroup>(table.GroupCount, StringComparer.Ordinal);

        foreach (var pair in table)
        {
            _groups.Add(pair.Key, new DialogueGroup(pair.Value));
        }
    }

    public bool HasGroup(string groupId)
    {
        return !string.IsNullOrEmpty(groupId) && _groups.ContainsKey(groupId);
    }

    /// <summary>
    /// type에 맞게 대사 하나 꺼냄
    /// </summary>
    public bool TryGetEntry(string groupId, out DialogueEntry entry)
    {
        if (!TryGetGroup(groupId, out var group))
        {
            entry = null;
            return false;
        }

        entry = group.IsSequence
            ? group.NextSequence()
            : group.NextRandom(_random);

        return true;
    }

    /// <summary>
    /// 랜덤으로 하나 (type 무시)
    /// </summary>
    public bool TryGetRandomEntry(string groupId, out DialogueEntry entry)
    {
        if (!TryGetGroup(groupId, out var group))
        {
            entry = null;
            return false;
        }

        entry = group.NextRandom(_random);
        return true;
    }

    /// <summary>
    /// 순서대로 하나 (type 무시, 끝나면 마지막 대사 반복)
    /// </summary>
    public bool TryGetSequenceEntry(string groupId, out DialogueEntry entry)
    {
        if (!TryGetGroup(groupId, out var group))
        {
            entry = null;
            return false;
        }

        entry = group.NextSequence();
        return true;
    }

    public void ResetGroup(string groupId)
    {
        if (TryGetGroup(groupId, out var group))
            group.Reset();
    }

    private bool TryGetGroup(string groupId, out DialogueGroup group)
    {
        if (string.IsNullOrEmpty(groupId))
        {
            group = null;
            return false;
        }

        return _groups.TryGetValue(groupId, out group);
    }
}
