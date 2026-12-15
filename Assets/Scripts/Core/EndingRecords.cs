using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 한 번이라도 본 엔딩 기록 (갤러리용). 회차를 새로 시작해도 지워지지 않는다.
/// </summary>
public static class EndingRecords
{
    private const string Key = "SeenEndings";

    public static HashSet<EndingType> Seen
    {
        get
        {
            var set = new HashSet<EndingType>();
            foreach (var s in PlayerPrefs.GetString(Key, "").Split(','))
            {
                if (System.Enum.TryParse(s, out EndingType e) && e != EndingType.None) set.Add(e);
            }
            return set;
        }
    }

    public static bool IsSeen(EndingType ending) => Seen.Contains(ending);

    public static void MarkSeen(EndingType ending)
    {
        if (ending == EndingType.None) return;
        var set = Seen;
        if (!set.Add(ending)) return;
        PlayerPrefs.SetString(Key, string.Join(",", set));
        PlayerPrefs.Save();
    }

    /// <summary>테스트/디버그용: 기록 전체 삭제</summary>
    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
