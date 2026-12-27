using System;
using UnityEngine;

/// <summary>재료 5칸. 한 칸에 1개만 담으며 같은 재료도 겹치지 않는다.</summary>
public class PlayerInventory : MonoBehaviour
{
    public const int MaxSlots = 5;

    private readonly ItemType[] slots = new ItemType[MaxSlots];

    public event Action OnInventoryChanged;

    public bool IsFull => Array.IndexOf(slots, ItemType.None) < 0;

    /// <summary>빈 칸 중 가장 왼쪽에 1개를 담는다. 빈 칸이 없으면 false.</summary>
    public bool AddItem(ItemType itemType)
    {
        if (itemType == ItemType.None)
            return false;

        int index = Array.IndexOf(slots, ItemType.None);

        if (index < 0)
            return false;

        slots[index] = itemType;
        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary>칸에 있는 재료. 비어 있으면 None.</summary>
    public ItemType GetItemAt(int index)
    {
        return index >= 0 && index < MaxSlots ? slots[index] : ItemType.None;
    }

    /// <summary>칸을 비우고 있던 재료를 돌려준다. 비어 있었으면 None.</summary>
    public ItemType RemoveAt(int index)
    {
        ItemType item = GetItemAt(index);

        if (item == ItemType.None)
            return ItemType.None;

        slots[index] = ItemType.None;
        OnInventoryChanged?.Invoke();
        return item;
    }

    public void ClearInventory()
    {
        Array.Clear(slots, 0, slots.Length);
        OnInventoryChanged?.Invoke();
    }
}
