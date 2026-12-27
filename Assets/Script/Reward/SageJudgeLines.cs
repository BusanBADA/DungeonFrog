using System;
using UnityEngine;

/// <summary>
/// 요리를 먹은 현자가 재료 수나 향신료를 탓하는 대사. 문구는 Assets/Resources/UI/SageJudgeLines 에서 고친다.
/// </summary>
public class SageJudgeLines : ScriptableObject
{
    private const string ResourcePath = "UI/SageJudgeLines";

    [Serializable]
    private class Ingredient
    {
        public ItemType item;
        [Tooltip("주문보다 많이 넣었을 때")]
        public string[] tooMany;
        [Tooltip("주문보다 적게 넣었을 때")]
        public string[] tooFew;
    }

    [SerializeField] private Ingredient[] ingredients;
    [Tooltip("하급 향신료 때문에 떨어졌을 때. 향신료가 아직 게임에 없어 지금은 나오지 않는다.")]
    [SerializeField] private string[] lowSpice;

    /// <summary>
    /// 재료 수가 어긋났을 때의 대사. difference는 넣은 수에서 주문한 수를 뺀 값이고, 0이면 null을 돌려준다.
    /// </summary>
    public string PickCountLine(ItemType item, int difference)
    {
        if (difference == 0)
            return null;

        Ingredient lines = Array.Find(ingredients, entry => entry.item == item);

        if (lines == null)
        {
            Debug.LogError($"[SageJudgeLines] {item}의 문구가 없습니다.");
            return null;
        }

        return PickRandom(difference > 0 ? lines.tooMany : lines.tooFew);
    }

    public string PickLowSpiceLine()
    {
        return PickRandom(lowSpice);
    }

    private static string PickRandom(string[] list)
    {
        return list[UnityEngine.Random.Range(0, list.Length)];
    }

    public static SageJudgeLines Load()
    {
        SageJudgeLines lines = Resources.Load<SageJudgeLines>(ResourcePath);

        if (lines == null)
            Debug.LogError($"[SageJudgeLines] Resources/{ResourcePath} 가 없습니다.");

        return lines;
    }
}
