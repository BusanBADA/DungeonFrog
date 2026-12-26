
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventoryItem
{
    public ItemType itemType;
    public int amount;

    public InventoryItem(ItemType type, int count)
    {
        itemType = type;
        amount = count;
    }
}

public class PlayerInventory : MonoBehaviour
{
    public const int MaxSlots = 5;

    private readonly List<InventoryItem> items =
        new List<InventoryItem>();

    public event Action OnInventoryChanged;

    public IReadOnlyList<InventoryItem> Items => items;

    public int SlotCount => items.Count;

    // 아이템 추가
    public bool AddItem(ItemType itemType, int amount = 1)
    {
        if (itemType == ItemType.None || amount <= 0)
            return false;

        InventoryItem existingItem = items.Find(
            item => item.itemType == itemType
        );

        // 이미 보유한 종류라면 수량만 증가
        if (existingItem != null)
        {
            existingItem.amount += amount;
        }
        else
        {
            // 새로운 종류라면 빈 슬롯 확인
            if (items.Count >= MaxSlots)
            {
                Debug.Log("[Inventory] 인벤토리가 가득 찼습니다.");
                return false;
            }

            items.Add(new InventoryItem(itemType, amount));
        }

        Debug.Log(
            $"[Inventory] {itemType} 획득 | " +
            $"현재 수량: {GetItemCount(itemType)}"
        );

        OnInventoryChanged?.Invoke();
        return true;
    }

    // 아이템 제거
    public bool RemoveItem(ItemType itemType, int amount = 1)
    {
        if (itemType == ItemType.None || amount <= 0)
            return false;

        InventoryItem item = items.Find(
            value => value.itemType == itemType
        );

        if (item == null || item.amount < amount)
            return false;

        item.amount -= amount;

        // 수량이 0이면 슬롯 자체를 제거
        if (item.amount <= 0)
            items.Remove(item);

        OnInventoryChanged?.Invoke();

        return true;
    }

    // 아이템 수량 확인
    public int GetItemCount(ItemType itemType)
    {
        InventoryItem item = items.Find(
            value => value.itemType == itemType
        );

        return item != null ? item.amount : 0;
    }

    // 아이템 보유 여부
    public bool HasItem(ItemType itemType, int amount = 1)
    {
        return GetItemCount(itemType) >= amount;
    }

    // 슬롯의 아이템 가져오기
    public InventoryItem GetItemAt(int index)
    {
        if (index < 0 || index >= items.Count)
            return null;

        return items[index];
    }

    public void ClearInventory()
    {
        items.Clear();
        OnInventoryChanged?.Invoke();
    }

    public void PrintInventory()
    {
        Debug.Log("[Inventory] 현재 인벤토리");

        foreach (InventoryItem item in items)
        {
            Debug.Log(
                $"{item.itemType} : {item.amount}개"
            );
        }
    }
}
