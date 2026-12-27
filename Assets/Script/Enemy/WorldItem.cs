using UnityEngine;

/// <summary>바닥에 떨어진 재료. 조준하고 E를 눌러 줍는다.</summary>
public class WorldItem : MonoBehaviour, IInteractable
{
    [Header("Item Settings")]
    [SerializeField] private ItemType itemType = ItemType.None;
    [SerializeField, Min(1)] private int amount = 1;

    public ItemType ItemType => itemType;
    public int Amount => amount;

    public void Initialize(ItemType type, int itemAmount)
    {
        itemType = type;
        amount = Mathf.Max(1, itemAmount);
    }

    public string GetPrompt()
    {
        return itemType == ItemType.None ? null : $"E - {ItemNames.Get(itemType)} 줍기";
    }

    public void Interact(PlayerFrogInteractor player)
    {
        // 한 칸에 1개씩 담고, 빈 칸이 없으면 나머지는 바닥에 남긴다.
        int before = amount;

        while (amount > 0 && player.Inventory.AddItem(itemType))
            amount--;

        if (amount < before)
            GameSoundPlayer.Play(GameSound.Pickup);

        if (amount > 0)
        {
            GameHUD.ShowMessage("인벤토리가 가득 찼습니다.");
            UISoundPlayer.Play(UISoundType.Deny);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
