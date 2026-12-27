using System;
using UnityEngine;

/// <summary>
/// 스테이지별 몬스터 수, 재료를 떨어뜨릴 확률, 한 맵에 나오는 재료의 최소 수 (기획서 1.5, 1.7).
/// 값은 Assets/Resources/UI/MonsterSettings 에서 고친다.
/// </summary>
public class MonsterSettings : ScriptableObject
{
    private const string ResourcePath = "UI/MonsterSettings";

    [Serializable]
    public class Stage
    {
        [Tooltip("몬스터 한 종류가 나오는 방의 수. 스테이지 1은 고정 맵이라 항상 1이다.")]
        [Min(1)] public int roomsPerKind = 1;
        [Tooltip("방 하나에 나오는 몬스터 수. 방에 정해 둔 위치가 5곳이라 5 이하를 권장한다.")]
        [Min(1)] public int monstersPerRoom = 4;
        [Tooltip("몬스터가 재료를 떨어뜨릴 확률")]
        [Range(0f, 1f)] public float dropChance = 0.6f;
    }

    [Tooltip("위에서부터 스테이지 1, 2, 3")]
    [SerializeField] private Stage[] stages = { new Stage() };

    [Header("운이 나빠도 반드시 나오는 재료 수")]
    [SerializeField, Min(0)] private int minDropsPerRoom = 1;
    [Tooltip("한 맵에서 고기, 생선, 양배추가 각각 나오는 최소 수. 종류마다 몬스터가 이보다 많아야 한다.")]
    [SerializeField, Min(0)] private int minDropsPerMap = 3;

    [Tooltip("한 맵에 버섯, 조개, 고추가 각각 놓이는 최소 수")]
    [SerializeField, Min(0)] private int minGatherPerMap = 3;

    public int MinDropsPerRoom => minDropsPerRoom;
    public int MinDropsPerMap => minDropsPerMap;
    public int MinGatherPerMap => minGatherPerMap;

    public Stage GetStage(int stage)
    {
        return stages[Mathf.Clamp(stage - 1, 0, stages.Length - 1)];
    }

    public static MonsterSettings Load()
    {
        MonsterSettings settings = Resources.Load<MonsterSettings>(ResourcePath);

        if (settings != null)
            return settings;

        Debug.LogError($"[MonsterSettings] Resources/{ResourcePath} 가 없습니다.");
        return CreateInstance<MonsterSettings>();
    }
}
