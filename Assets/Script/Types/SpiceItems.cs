using System.Collections.Generic;
using UnityEngine;

/// <summary>향신료 등급. 0 없음, 1 하급, 2 중급, 3 고급 (기획서 4.1).</summary>
public static class SpiceItems
{
    public const int GradeCount = 3;

    private static readonly string[] Suffixes = { "", " (하)", " (중)", " (상)" };

    public static bool IsSpice(ItemType item)
    {
        return GetGrade(item) > 0;
    }

    /// <summary>향신료의 등급(1~3). 향신료가 아니면 0.</summary>
    public static int GetGrade(ItemType item)
    {
        return item >= ItemType.Spice_1 && item <= ItemType.Spice_3 ? item - ItemType.Spice_1 + 1 : 0;
    }

    public static ItemType FromGrade(int grade)
    {
        return ItemType.Spice_1 + (Mathf.Clamp(grade, 1, GradeCount) - 1);
    }

    /// <summary>재료에 들어 있는 향신료의 등급. 넣지 않았으면 0.</summary>
    public static int FindGrade(IEnumerable<ItemType> items)
    {
        int grade = 0;

        foreach (ItemType item in items)
            grade = Mathf.Max(grade, GetGrade(item));

        return grade;
    }

    /// <summary>요리 이름 뒤에 붙는 등급 표시. 향신료를 넣지 않았으면 빈 글자.</summary>
    public static string GetDishSuffix(IEnumerable<ItemType> ingredients)
    {
        return Suffixes[FindGrade(ingredients)];
    }
}
