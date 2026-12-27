using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 맵 하나에서 나온 전리품을 세어, 확률로 모자라게 될 때는 남은 몬스터가 반드시 떨어뜨리게 한다.
/// 방마다, 그리고 맵 전체의 재료 종류마다 최소 수를 지킨다 (MonsterSettings).
/// </summary>
public class MonsterDropTracker
{
    private class Count
    {
        public int left;    // 아직 살아 있는 몬스터
        public int dropped; // 이미 나온 재료
    }

    private readonly Dictionary<Transform, Count> rooms = new Dictionary<Transform, Count>();
    private readonly Dictionary<ItemType, Count> items = new Dictionary<ItemType, Count>();
    private readonly MonsterSettings settings;
    private readonly float dropChance;

    private static MonsterDropTracker current;

    public static MonsterDropTracker Current => current ?? Begin(SaveSystem.CurrentStage);

    private MonsterDropTracker(int stage)
    {
        settings = MonsterSettings.Load();
        dropChance = settings.GetStage(stage).dropChance;
    }

    /// <summary>새 맵을 만들 때마다 처음부터 다시 센다.</summary>
    public static MonsterDropTracker Begin(int stage)
    {
        current = new MonsterDropTracker(stage);
        return current;
    }

    public void Register(Transform room, ItemType item)
    {
        Get(rooms, room).left++;
        Get(items, item).left++;
    }

    /// <summary>죽지 않고 사라진 몬스터를 뺀다.</summary>
    public void Remove(Transform room, ItemType item)
    {
        Get(rooms, room).left--;
        Get(items, item).left--;
    }

    /// <summary>방금 죽은 몬스터가 재료를 떨어뜨리는지 정한다.</summary>
    public bool RollDrop(Transform room, ItemType item)
    {
        Remove(room, item);

        Count inRoom = Get(rooms, room);
        Count inMap = Get(items, item);

        // 이번에 안 나오면 남은 몬스터가 모두 떨어뜨려도 최소 수를 못 채우는 경우
        bool isNeeded = inRoom.dropped + inRoom.left < settings.MinDropsPerRoom ||
                        inMap.dropped + inMap.left < settings.MinDropsPerMap;

        if (!isNeeded && Random.value >= dropChance)
            return false;

        inRoom.dropped++;
        inMap.dropped++;
        return true;
    }

    private static Count Get<T>(Dictionary<T, Count> counts, T key)
    {
        if (!counts.TryGetValue(key, out Count count))
            counts[key] = count = new Count();

        return count;
    }
}
