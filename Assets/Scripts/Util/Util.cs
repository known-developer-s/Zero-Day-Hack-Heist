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
}
