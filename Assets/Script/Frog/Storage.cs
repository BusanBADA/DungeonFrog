using UnityEngine;

/// <summary>
/// 안전 구역의 재료 보관대. 칸마다 재료 1개를 담는다.
/// E 모두 넣기, 좌클릭 꺼내기, 우클릭 가마솥에 넣을 재료 지정, F 지정한 재료를 가마솥에 넣기.
/// </summary>
public class Storage : MonoBehaviour
{
    [Tooltip("왼쪽부터 순서대로")]
    [SerializeField] private StorageSlot[] slots;
    [SerializeField] private Cauldron cauldron;
    [Tooltip("재료별 3D 모델 목록을 가진 프리팹")]
    [SerializeField] private WorldItem worldItemPrefab;

    private StorageSlot selected;

    public StorageSlot[] Slots => slots;
    public StorageSlot Selected => selected;

    /// <summary>재료의 3D 모델 프리팹. 없으면 null.</summary>
    public GameObject FindModel(ItemType item)
    {
        return worldItemPrefab != null ? worldItemPrefab.FindModel(item) : null;
    }

    private void Start()
    {
        ItemType[] kept = StageRetry.TakeStorageItems();

        for (int i = 0; i < kept.Length && i < slots.Length; i++)
            slots[i].SetItem(kept[i]);
    }

    /// <summary>인벤토리의 재료를 왼쪽 칸부터 모두 넣는다. 보관대가 차면 나머지는 인벤토리에 남는다.</summary>
    public void DepositAll(PlayerInventory inventory)
    {
        bool hadItem = false;
        bool isFull = false;
        bool stored = false;

        for (int i = 0; i < PlayerInventory.MaxSlots; i++)
        {
            ItemType item = inventory.GetItemAt(i);

            if (item == ItemType.None)
                continue;

            hadItem = true;
            StorageSlot empty = System.Array.Find(slots, slot => slot.Item == ItemType.None);

            if (empty == null)
            {
                isFull = true;
                break;
            }

            inventory.RemoveAt(i);
            empty.SetItem(item);
            stored = true;
        }

        if (stored)
            GameSoundPlayer.PlayAt(GameSound.StoragePut, transform.position);

        if (isFull)
            Deny("보관대가 가득 찼습니다.");
        else if (!hadItem)
            Deny("보관할 재료가 없습니다.");
    }

    public void Withdraw(StorageSlot slot, PlayerInventory inventory)
    {
        if (slot.Item == ItemType.None)
            return;

        if (!inventory.AddItem(slot.Item))
        {
            Deny("인벤토리가 가득 찼습니다.");
            return;
        }

        if (slot == selected)
            Select(null);

        slot.SetItem(ItemType.None);
        GameSoundPlayer.PlayAt(GameSound.StorageTake, slot.transform.position);
    }

    /// <summary>가마솥에 넣을 재료를 지정한다. 이미 지정한 칸이면 지정을 푼다.</summary>
    public void Select(StorageSlot slot)
    {
        if (slot != null && slot.Item == ItemType.None)
            return;

        // null은 재료를 옮긴 뒤 코드가 지정을 푸는 것이므로 소리를 내지 않는다.
        if (slot != null)
            UISoundPlayer.Play(UISoundType.Click);

        StorageSlot next = slot == selected ? null : slot;

        if (selected != null)
            selected.SetSelected(false);

        selected = next;

        if (selected != null)
            selected.SetSelected(true);
    }

    public void MoveSelectedToCauldron()
    {
        if (selected == null)
        {
            Deny("우클릭으로 가마솥에 넣을 재료를 먼저 지정하세요.");
            return;
        }

        if (cauldron == null || !cauldron.AddIngredient(selected.Item, selected.ItemVisual))
        {
            Deny(cauldron != null ? cauldron.GetRefusal(selected.Item) : "가마솥이 없습니다.");
            return;
        }

        StorageSlot moved = selected;
        GameHUD.ShowMessage($"{ItemNames.Get(moved.Item)}: 가마솥에 넣었습니다.");
        Select(null);
        moved.SetItem(ItemType.None);
    }

    private static void Deny(string message)
    {
        GameHUD.ShowMessage(message);
        UISoundPlayer.Play(UISoundType.Deny);
    }
}
