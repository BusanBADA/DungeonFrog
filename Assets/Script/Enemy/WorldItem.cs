
using UnityEngine;

public class WorldItem : MonoBehaviour
{
    [Header("Item Settings")]
    [SerializeField] private ItemType itemType = ItemType.None;
    [SerializeField, Min(1)] private int amount = 1;

    [Header("Pickup Settings")]
    [SerializeField] private float defaultPickupDelay = 0.5f;

    private float pickupAvailableTime;
    private bool isCollected;

    public ItemType ItemType => itemType;
    public int Amount => amount;

    public void Initialize(
        ItemType type,
        int itemAmount,
        float pickupDelay = -1f)
    {
        itemType = type;
        amount = Mathf.Max(1, itemAmount);

        float delay = pickupDelay >= 0f
            ? pickupDelay
            : defaultPickupDelay;

        pickupAvailableTime = Time.time + delay;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryPickup(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryPickup(other);
    }

    private void TryPickup(Collider other)
    {
        if (isCollected)
            return;

        if (Time.time < pickupAvailableTime)
            return;

        PlayerInventory inventory =
            other.GetComponentInParent<PlayerInventory>();

        if (inventory == null)
            return;

        // 인벤토리에 추가하지 못하면 월드 아이템 유지
        if (!inventory.AddItem(itemType, amount))
            return;

        isCollected = true;

        Debug.Log(
            $"[WorldItem] {itemType} x {amount} 획득"
        );

        Destroy(gameObject);
    }
}
