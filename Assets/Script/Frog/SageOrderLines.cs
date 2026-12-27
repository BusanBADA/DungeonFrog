using System;
using UnityEngine;

/// <summary>
/// 현자가 요리를 주문하는 대사. 문구는 Assets/Resources/UI/SageOrderLines 에서 고친다.
/// 메인은 재료 이름, 서브는 맛으로 말하고, 개수는 숫자 대신 개수별 수식어로 알려 준다.
/// </summary>
public class SageOrderLines : ScriptableObject
{
    private const string ResourcePath = "UI/SageOrderLines";

    [Serializable]
    public class Ingredient
    {
        public ItemType item;
        [Tooltip("메인은 재료 이름, 서브는 맛")]
        public string word;

        [Header("word 대신 쓰는 은어 (스테이지가 오를수록 어렵게)")]
        public string[] stage1Nicknames;
        public string[] stage2Nicknames;
        public string[] stage3Nicknames;

        [Header("개수를 나타내는 수식어")]
        public string[] one;
        public string[] two;
        public string[] three;

        public string[] GetNicknames(int stage)
        {
            return stage <= 1 ? stage1Nicknames : stage == 2 ? stage2Nicknames : stage3Nicknames;
        }

        public string[] GetModifiers(int count)
        {
            return count <= 1 ? one : count == 2 ? two : three;
        }
    }

    [Tooltip("{0} 메인과 조사(이/가), {1} 메인 수식어, {2} 서브 수식어, {3} 맛")]
    [SerializeField, TextArea] private string sentence;
    [Tooltip("서브 은어를 맛 자리에 넣을 때의 모양. {0} 은어")]
    [SerializeField] private string nicknameTaste;

    [Header("이름 대신 은어로 말할 확률 (0은 항상 이름, 1은 항상 은어)")]
    [SerializeField, Range(0f, 1f)] private float mainNicknameChance;
    [SerializeField, Range(0f, 1f)] private float subNicknameChance;

    [Header("재료별 문구")]
    [SerializeField] private Ingredient[] mains;
    [SerializeField] private Ingredient[] subs;

    /// <summary>주문한 재료와 개수에 맞는 대사를 무작위로 만든다. 은어의 난이도는 스테이지를 따른다.</summary>
    public string Compose(ItemType main, int mainCount, ItemType sub, int subCount, int stage)
    {
        Ingredient mainWords = Find(mains, main);
        Ingredient subWords = Find(subs, sub);

        if (mainWords == null || subWords == null)
        {
            Debug.LogError($"[SageOrderLines] {main} 또는 {sub}의 문구가 없습니다.");
            return "";
        }

        string subject = UnityEngine.Random.value < mainNicknameChance
            ? PickRandom(mainWords.GetNicknames(stage))
            : mainWords.word;

        string taste = UnityEngine.Random.value < subNicknameChance
            ? string.Format(nicknameTaste, PickRandom(subWords.GetNicknames(stage)))
            : subWords.word;

        return string.Format(sentence, AddSubjectParticle(subject),
            PickRandom(mainWords.GetModifiers(mainCount)),
            PickRandom(subWords.GetModifiers(subCount)), taste);
    }

    private static Ingredient Find(Ingredient[] list, ItemType item)
    {
        return Array.Find(list, entry => entry.item == item);
    }

    private static string PickRandom(string[] list)
    {
        return list[UnityEngine.Random.Range(0, list.Length)];
    }

    // 마지막 글자에 받침이 있으면 "이", 없으면 "가"를 붙인다.
    private static string AddSubjectParticle(string word)
    {
        char last = word[word.Length - 1];
        bool hasFinalConsonant = last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
        return word + (hasFinalConsonant ? "이" : "가");
    }

    public static SageOrderLines Load()
    {
        SageOrderLines lines = Resources.Load<SageOrderLines>(ResourcePath);

        if (lines == null)
            Debug.LogError($"[SageOrderLines] Resources/{ResourcePath} 가 없습니다.");

        return lines;
    }
}
