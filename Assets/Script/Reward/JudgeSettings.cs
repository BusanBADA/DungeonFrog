using System.Collections.Generic;
using UnityEngine;

/// <summary>심사 결과. 점수는 항목별로 나뉘어 있다.</summary>
public struct JudgeResult
{
    public bool isMixed;
    public bool isTasteRight;  // 메인과 서브가 모두 현자의 요구와 같은가
    public bool isSpiceEnough;
    public int spiceGrade;     // 0 없음, 1 하급, 2 중급, 3 고급
    public ItemType main;      // 바친 요리의 재료
    public ItemType sub;
    public int mainDifference; // 넣은 수에서 주문한 수를 뺀 값
    public int subDifference;
    public int kindScore;
    public int countScore;
    public int conditionScore;
    public int total;
    public bool passed;

    // 주문한 재료와 수를 모두 정확히 맞췄는가. 통과했어도 아닐 수 있다.
    public bool IsPerfect => passed && isTasteRight && isSpiceEnough && mainDifference == 0 && subDifference == 0;
}

/// <summary>
/// 현자의 심사 기준 (기획서 4.2). 점수는 Assets/Resources/UI/JudgeSettings 에서 고친다.
/// 필요한 재료 수는 현자가 주문한 조합법(DishRecipes)을 따른다.
/// 구간 안의 점수는 무작위로 뽑지 않고 그 구간의 최대값을 준다.
/// </summary>
public class JudgeSettings : ScriptableObject
{
    private const string ResourcePath = "UI/JudgeSettings";

    [Header("점수")]
    [Tooltip("메인과 서브 중 맞은 것이 0개, 1개, 2개일 때")]
    [SerializeField] private int[] kindScores = { 20, 30, 40 };
    [Tooltip("맞춘 정도가 필요한 수의 1/3 이하, 2/3 이하, 그보다 많지만 어긋남, 정확히 맞음")]
    [SerializeField] private int[] countScores = { 5, 15, 35, 50 };
    [Tooltip("한 번도 맞지 않았을 때")]
    [SerializeField] private int noDamageScore = 10;

    [Header("통과")]
    [Tooltip("이 점수보다 낮으면 무조건 실패")]
    [SerializeField] private int passScore = 60;
    [Tooltip("스테이지 1, 2, 3에서 통과에 필요한 향신료 등급 (0은 없어도 됨). 향신료는 점수에 들어가지 않는다.")]
    [SerializeField] private int[] minSpiceGrades = { 0, 1, 2 };

    public int MaxKindScore => kindScores[kindScores.Length - 1];
    public int MaxCountScore => countScores[countScores.Length - 1];
    public int MaxConditionScore => noDamageScore;

    /// <summary>이 스테이지를 통과하는 데 필요한 향신료 등급. 0이면 없어도 된다.</summary>
    public int GetMinSpiceGrade(int stage)
    {
        return Pick(minSpiceGrades, stage);
    }

    public static JudgeSettings Load()
    {
        JudgeSettings settings = Resources.Load<JudgeSettings>(ResourcePath);

        if (settings == null)
            Debug.LogError($"[JudgeSettings] Resources/{ResourcePath} 가 없습니다.");

        return settings;
    }

    /// <summary>
    /// 요리를 채점한다. requestedDish, neededMain, neededSub는 현자가 주문한 요리와 재료 수,
    /// ingredients는 바친 요리에 넣은 재료이다.
    /// </summary>
    public JudgeResult Judge(ItemType requestedDish, int neededMain, int neededSub, ItemType servedDish,
        IEnumerable<ItemType> ingredients, int stage, int spiceGrade, bool wasHurt)
    {
        // 잡탕은 항목별로 채점하지 않고 0점으로 실패한다.
        if (servedDish == ItemType.Dish_Mixed)
            return new JudgeResult { isMixed = true };

        CookingRecipeDatabase.TryGetIngredients(requestedDish, out ItemType wantedMain, out ItemType wantedSub);
        CookingRecipeDatabase.TryGetIngredients(servedDish, out ItemType main, out ItemType sub);

        int mainCount = 0;
        int subCount = 0;

        foreach (ItemType item in ingredients)
        {
            if (CookingRecipeDatabase.IsMainIngredient(item))
                mainCount++;
            else if (CookingRecipeDatabase.IsSubIngredient(item))
                subCount++;
        }

        int matches = (main == wantedMain ? 1 : 0) + (sub == wantedSub ? 1 : 0);

        int mainDifference = mainCount - neededMain;
        int subDifference = subCount - neededSub;

        // 모자란 수와 넘친 수를 똑같이 깎는다.
        int needed = neededMain + neededSub;
        int matched = needed - Mathf.Abs(mainDifference) - Mathf.Abs(subDifference);

        JudgeResult result = new JudgeResult
        {
            isTasteRight = matches == 2,
            isSpiceEnough = spiceGrade >= GetMinSpiceGrade(stage),
            spiceGrade = spiceGrade,
            main = main,
            sub = sub,
            mainDifference = mainDifference,
            subDifference = subDifference,
            kindScore = kindScores[matches],
            countScore = GetCountScore(matched, needed),
            conditionScore = wasHurt ? 0 : noDamageScore,
        };

        result.total = result.kindScore + result.countScore + result.conditionScore;
        result.passed = result.isTasteRight && result.isSpiceEnough && result.total >= passScore;
        return result;
    }

    private int GetCountScore(int matched, int needed)
    {
        if (matched >= needed)
            return countScores[3];

        // 나눗셈 오차가 없게 곱해서 비교한다.
        if (matched * 3 <= needed)
            return countScores[0];

        return matched * 3 <= needed * 2 ? countScores[1] : countScores[2];
    }

    private static int Pick(int[] values, int stage)
    {
        return values[Mathf.Clamp(stage - 1, 0, values.Length - 1)];
    }
}
