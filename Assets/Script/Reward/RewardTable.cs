using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 현자가 주는 보상 목록 (기획서 4.6). 이름, 설명, 그림, 수치 범위는 Assets/Resources/UI/RewardTable 에서 고친다.
/// </summary>
public class RewardTable : ScriptableObject
{
    private const string ResourcePath = "UI/RewardTable";

    [Serializable]
    public class Reward
    {
        [Tooltip("PlayerRewards에 있는 아이템 ID. 저장에 쓰므로 바꾸지 않는다.")]
        public string id;
        public string displayName;
        [Tooltip("{0} 자리에 이번에 뽑힌 수치가 들어간다.")]
        [TextArea] public string description;
        public Sprite icon;

        [Header("한 번에 얻는 수치의 범위")]
        public float min;
        public float max;
        [Tooltip("켜면 정수만, 끄면 소수점 첫째 자리까지 나온다.")]
        public bool wholeNumber;

        public float Roll()
        {
            float value = UnityEngine.Random.Range(min, max);
            return wholeNumber ? Mathf.Round(value) : Mathf.Round(value * 10f) / 10f;
        }

        /// <summary>"+1.2"처럼 적는다.</summary>
        public string Format(float value)
        {
            return "+" + value.ToString(wholeNumber ? "0" : "0.0");
        }
    }

    [SerializeField] private Reward[] rewards;

    public Reward[] Rewards => rewards;

    public Reward Find(string id)
    {
        return Array.Find(rewards, reward => reward.id == id);
    }

    /// <summary>서로 다른 보상을 count개 무작위로 뽑는다.</summary>
    public Reward[] PickRandom(int count)
    {
        List<Reward> left = new List<Reward>(rewards);
        Reward[] picked = new Reward[Mathf.Min(count, left.Count)];

        for (int i = 0; i < picked.Length; i++)
        {
            int index = UnityEngine.Random.Range(0, left.Count);
            picked[i] = left[index];
            left.RemoveAt(index);
        }

        return picked;
    }

    public static RewardTable Load()
    {
        RewardTable table = Resources.Load<RewardTable>(ResourcePath);

        if (table == null)
            Debug.LogError($"[RewardTable] Resources/{ResourcePath} 가 없습니다.");

        return table;
    }
}
