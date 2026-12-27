using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>얻은 보상 하나. 같은 보상을 여러 번 고르면 amount에 더해진다.</summary>
[Serializable]
public class RewardRecord
{
    public string id;
    public float amount;
}

/// <summary>
/// 현자에게서 얻은 보상의 합계 (기획서 4.6). 지금 플레이 중인 세이브 내용에 들어 있어 죽거나 스테이지가 바뀌어도 남는다.
/// 능력치를 쓰는 곳에서는 기본값에 Get(...)을 더한다. 이름, 그림, 수치 범위는 RewardTable에 있다.
/// </summary>
public static class PlayerRewards
{
    public const string SwordPendant = "ITEM_SWORD_PENDANT";   // 공격력
    public const string ShieldPendant = "ITEM_SHIELD_PENDANT"; // 방어력
    public const string FlowerRing = "ITEM_FLOWER_RING";       // 최대 HP
    public const string LizardCharm = "ITEM_LIZARD_CHARM";     // 최대 스태미나
    public const string FeatherCharm = "ITEM_FEATHER_CHARM";   // 이동 속도(m/s)
    public const string BoneStaff = "ITEM_BONE_STAFF";         // 남은 마법 횟수

    /// <summary>얻은 보상이 바뀌었을 때</summary>
    public static event Action Changed;

    /// <summary>얻은 순서대로 놓인 보상</summary>
    public static IReadOnlyList<RewardRecord> All => SaveSystem.Run.rewards;

    public static float Get(string id)
    {
        RewardRecord record = SaveSystem.Run.rewards.Find(entry => entry.id == id);
        return record != null ? record.amount : 0f;
    }

    /// <summary>합계에 더한다. 0 이하가 되면 목록에서 없앤다. 파일에 저장하지는 않는다.</summary>
    public static void Add(string id, float amount)
    {
        List<RewardRecord> rewards = SaveSystem.Run.rewards;
        RewardRecord record = rewards.Find(entry => entry.id == id);

        if (record == null)
        {
            record = new RewardRecord { id = id };
            rewards.Add(record);
        }

        record.amount += amount;

        if (record.amount <= 0f)
            rewards.Remove(record);

        Changed?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Clear()
    {
        Changed = null;
    }
}
