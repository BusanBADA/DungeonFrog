using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 실패한 뒤 "다시"를 누르면 씬을 새로 열어 HP, 몬스터, 인벤토리를 처음 상태로 돌린다.
/// 보관대와 가마솥에 넣은 재료는 남아야 하므로(기획서 2.3) 씬을 여는 동안 여기에 맡겨 둔다.
/// </summary>
public static class StageRetry
{
    private static ItemType[] storageItems;
    private static ItemType[] cauldronItems;

    public static void KeepCookingItems()
    {
        Storage storage = Object.FindFirstObjectByType<Storage>();
        Cauldron cauldron = Object.FindFirstObjectByType<Cauldron>();

        storageItems = storage != null ? System.Array.ConvertAll(storage.Slots, slot => slot.Item) : null;
        cauldronItems = cauldron != null ? new List<ItemType>(cauldron.Contents).ToArray() : null;
    }

    /// <summary>맡겨 둔 보관대 재료. 없으면 빈 배열이며, 한 번 꺼내면 비워진다.</summary>
    public static ItemType[] TakeStorageItems()
    {
        return Take(ref storageItems);
    }

    /// <summary>맡겨 둔 가마솥 재료. 없으면 빈 배열이며, 한 번 꺼내면 비워진다.</summary>
    public static ItemType[] TakeCauldronItems()
    {
        return Take(ref cauldronItems);
    }

    private static ItemType[] Take(ref ItemType[] items)
    {
        ItemType[] taken = items ?? System.Array.Empty<ItemType>();
        items = null;
        return taken;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Clear()
    {
        storageItems = null;
        cauldronItems = null;
    }
}
