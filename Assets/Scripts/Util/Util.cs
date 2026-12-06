using System.Collections.Generic;
using UnityEngine;

public static class Util
{
    /// <summary>
    /// 원본 리스트에서 중복 없이 랜덤 요소를 뽑아 리스트로 리턴
    /// </summary>
    /// <param name="source">리스트 혹은 배열 가능</param>
    /// <param name="count">몇 개를 뽑을 것인지</param>
    /// <returns>List로 리턴</returns>
    public static List<T> GetRandomElements<T>(this IReadOnlyList<T> source, int count)
    {
        var shuffled = new List<T>(source);

        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        return shuffled.GetRange(0, Mathf.Min(count, shuffled.Count));
    }

    /// <summary>
    /// 문자열로 만든 짧은 해시 (FNV-1a 64비트 앞 8자리)
    /// 같은 문자열이면 항상 같은 값 (프로그램 파일 SHA 표시용)
    /// </summary>
    public static string ToShortHash(this string text)
    {
        const ulong OFFSET = 14695981039346656037UL;
        const ulong PRIME = 1099511628211UL;

        var hash = OFFSET;
        for (int i = 0, iMax = text.Length; i < iMax; i++)
        {
            hash ^= text[i];
            hash *= PRIME;
        }

        return (hash >> 32).ToString("x8");
    }

    /// <summary>
    /// 리스트에서 랜덤으로 하나 고르기 (비어 있으면 default)
    /// </summary>
    public static T RandomSelect<T>(this IReadOnlyList<T> list, IRandom random)
    {
        var listCount = list.Count;
        if (listCount <= 0)
            return default;

        if (listCount == 1)
            return list[0];

        return list[random.Range(0, listCount)];
    }

    /// <summary>
    /// 읽기 전용 리스트에서 위치 찾기 (없으면 -1)
    /// </summary>
    public static int IndexOf<T>(this IReadOnlyList<T> list, T item)
    {
        var comparer = EqualityComparer<T>.Default;
        for (int i = 0, iMax = list.Count; i < iMax; i++)
        {
            if (comparer.Equals(list[i], item))
                return i;
        }

        return -1;
    }
}
