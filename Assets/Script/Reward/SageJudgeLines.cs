using System;
using UnityEngine;

/// <summary>
/// 요리를 먹은 현자의 침묵과, 그 뒤에 하는 한마디. 무엇이 틀렸는지 짐작할 수 있게 하되 정답은 말하지 않는다.
/// 문구는 Assets/Resources/UI/SageJudgeLines 에서 고친다.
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

    [Header("한마디 앞의 침묵")]
    [Tooltip("침묵하는 대사창을 넘겨야 하는 횟수")]
    [SerializeField, Min(0)] private int silenceCount = 6;
    [SerializeField] private string silence = "......";
    [Tooltip("침묵이 끝나고 현자가 말하기 전에 나오는 해설")]
    [SerializeField] private string silenceEnd = "오랜 침묵 끝에 현자가 말했다.";

    [Header("한마디")]
    [Tooltip("재료와 수를 모두 완벽하게 맞췄을 때")]
    [SerializeField] private string[] perfect;
    [SerializeField] private Ingredient[] ingredients;
    [Tooltip("주문과 다른 재료를 넣었을 때. 무엇이 정답인지 드러나지 않게 쓴다.")]
    [SerializeField] private string[] wrongDish;
    [Tooltip("잡탕을 바쳤을 때")]
    [SerializeField] private string[] mixed;
    [Tooltip("향신료를 넣지 않아 떨어졌을 때 (스테이지 2, 3)")]
    [SerializeField] private string[] noSpice;
    [Tooltip("하급 향신료 때문에 떨어졌을 때 (스테이지 3)")]
    [SerializeField] private string[] lowSpice;

    public int SilenceCount => silenceCount;
    public string Silence => silence;
    public string SilenceEnd => silenceEnd;

    /// <summary>
    /// 심사 결과에 맞는 한마디. 메인과 서브의 수가 모두 어긋났으면 더 많이 어긋난 쪽을 탓한다.
    /// </summary>
    public string PickVerdict(JudgeResult result)
    {
        if (result.IsPerfect)
            return PickRandom(perfect);

        if (result.isMixed)
            return PickRandom(mixed);

        if (!result.isTasteRight)
            return PickRandom(wrongDish);

        if (!result.isSpiceEnough)
            return result.spiceGrade == 1 ? PickRandom(lowSpice) : PickRandom(noSpice);

        int main = Mathf.Abs(result.mainDifference);
        int sub = Mathf.Abs(result.subDifference);
        bool blameMain = main != sub ? main > sub : UnityEngine.Random.value < 0.5f;

        return (blameMain
            ? PickCountLine(result.main, result.mainDifference)
            : PickCountLine(result.sub, result.subDifference)) ?? PickRandom(wrongDish);
    }

    // difference는 넣은 수에서 주문한 수를 뺀 값이고, 0이면 null을 돌려준다.
    private string PickCountLine(ItemType item, int difference)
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
