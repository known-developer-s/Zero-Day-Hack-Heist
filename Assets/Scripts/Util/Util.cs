using System.Collections.Generic;
using UnityEngine;

public static class Util
{
    /// <summary>
    /// 원본 리스트에서 중복 없이 랜덤 요소를 뽑아 리스트로 리턴
    /// </summary>
    public static List<T> GetRandomElements<T>(this List<T> source, int count)
    {
        var shuffled = new List<T>(source);

        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        return shuffled.GetRange(0, Mathf.Min(count, shuffled.Count));
    }
}
