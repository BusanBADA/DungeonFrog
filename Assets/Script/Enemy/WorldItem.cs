using System;
using UnityEngine;

/// <summary>바닥에 떨어진 재료. 조준하고 E키를 누르고 있어야 줍는다.</summary>
public class WorldItem : MonoBehaviour, IHoldInteractable
{
    [Header("Item Settings")]
    [SerializeField] private ItemType itemType = ItemType.None;
    [SerializeField, Min(1)] private int amount = 1;

    [Tooltip("채집물에서 E를 꾹 누르고 있어야 하는 시간(초). 0이면 한 번만 눌러도 주워진다.")]
    [SerializeField, Min(0f)] private float gatherTime = 5f;

    [Serializable]
    private struct ItemVisual
    {
        public ItemType item;
        public GameObject prefab;
        [Tooltip("던전에 자라는 모습이 다른 재료(고추)만 넣는다. 비우면 prefab을 그대로 쓴다.")]
        public GameObject growingPrefab;
    }

    [Header("Visual")]
    [Tooltip("재료별로 보여 줄 3D 모델. 없는 재료는 2D 그림으로 보인다. 보관대도 이 목록을 쓴다.")]
    [SerializeField] private ItemVisual[] visuals;
    [Tooltip("2D 그림으로 보이는 재료의 높이(m)")]
    [SerializeField, Min(0.1f)] private float pictureSize = 0.6f;

    private GameObject visual;
    private bool alreadyGathered;

    public ItemType ItemType => itemType;
    public int Amount => amount;
    public float GatherDuration => gatherTime;

    public float HoldTime => IsGatherNode ? gatherTime : 0f;
    public string HoldingPrompt => $"{ItemNames.Get(itemType)} 채집 중...";

    private bool IsGatherNode => !alreadyGathered &&
        itemType >= ItemType.SubIngredient_A && itemType <= ItemType.SubIngredient_C;

    /// <summary>gathered는 이미 한 번 채집한 재료인지. 플레이어가 버린 재료에 쓴다.</summary>
    public void Initialize(ItemType type, int itemAmount, bool gathered = false)
    {
        alreadyGathered = gathered;
        itemType = type;
        amount = Mathf.Max(1, itemAmount);
        ShowVisual();
    }

    private void Start()
    {
        // 씬에 미리 놓아 둔 재료는 Initialize를 거치지 않는다.
        if (visual == null)
            ShowVisual();
    }

    /// <summary>재료에 맞는 모델을 보여 주고, 줍는 범위를 모델 크기에 맞춘다.</summary>
    private void ShowVisual()
    {
        if (visual != null)
            Destroy(visual);

        visual = CreateVisual(FindFloorPoint());

        // 모델도 그림도 없으면 기본 모양(공)으로 보인다.
        if (TryGetComponent(out MeshRenderer placeholder))
            placeholder.enabled = visual == null;

        if (visual != null)
            FitPickupRange();
    }

    private GameObject CreateVisual(Vector3 floor)
    {
        ItemVisual entry = FindVisual(itemType);
        GameObject model = IsGatherNode && entry.growingPrefab != null ? entry.growingPrefab : entry.prefab;

        if (model != null)
            return Instantiate(model, floor, transform.rotation, transform);

        float size = SpiceItems.IsSpice(itemType) ? ItemPicture.SpiceSize : pictureSize;
        ItemPicture picture = ItemPicture.Create(itemType, transform, floor + Vector3.up * (size * 0.5f), size);
        return picture != null ? picture.gameObject : null;
    }

    /// <summary>모델의 어느 부분을 조준해도 주울 수 있게 한다. 원래 범위보다 좁히지는 않는다.</summary>
    private void FitPickupRange()
    {
        Renderer model = visual.GetComponentInChildren<Renderer>();

        if (model == null || !TryGetComponent(out SphereCollider range))
            return;

        Bounds bounds = model.bounds;
        Vector3 extents = bounds.extents;

        range.center = transform.InverseTransformPoint(bounds.center);
        range.radius = Mathf.Max(range.radius, extents.x, extents.y, extents.z);
    }

    /// <summary>재료의 3D 모델 프리팹. 보관대와 손에서도 쓴다. 없으면 null.</summary>
    public GameObject FindModel(ItemType item)
    {
        return FindVisual(item).prefab;
    }

    private ItemVisual FindVisual(ItemType item)
    {
        if (visuals != null)
        {
            foreach (ItemVisual entry in visuals)
            {
                if (entry.item == item)
                    return entry;
            }
        }

        return default;
    }

    /// <summary>재료는 바닥보다 조금 위에 생기므로, 모델은 바로 아래 바닥에 세운다.</summary>
    private Vector3 FindFloorPoint()
    {
        // 방금 만들어 옮긴 방의 콜라이더 위치를 맞춘다.
        Physics.SyncTransforms();

        return Physics.Raycast(transform.position, Vector3.down, out RaycastHit floor, 3f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? floor.point
            : transform.position;
    }

    public string GetPrompt()
    {
        if (itemType == ItemType.None)
            return null;

        return HoldTime > 0f
            ? $"E 꾹 누르기 - {ItemNames.Get(itemType)} 채집"
            : $"E - {ItemNames.Get(itemType)} 줍기";
    }

    public bool CanStartHold(PlayerFrogInteractor player)
    {
        if (!player.Inventory.IsFull)
            return true;

        ShowInventoryFull();
        return false;
    }

    private static void ShowInventoryFull()
    {
        GameHUD.ShowMessage("인벤토리가 가득 찼습니다.");
        UISoundPlayer.Play(UISoundType.Deny);
    }

    public void Interact(PlayerFrogInteractor player)
    {
        if (player == null || player.Inventory == null)
            return;

        // 한 칸에 1개씩 담고, 빈 칸이 없으면 나머지는 바닥에 남긴다.
        int before = amount;

        while (amount > 0 && player.Inventory.AddItem(itemType))
            amount--;

        if (amount < before)
            GameSoundPlayer.Play(GameSound.Pickup);

        if (amount > 0)
            ShowInventoryFull();
        else
            Destroy(gameObject);
    }
}
