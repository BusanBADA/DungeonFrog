using TMPro;
using UnityEngine;

/// <summary>보관대의 한 칸.</summary>
public class StorageSlot : MonoBehaviour, IInteractable
{
    [SerializeField] private Storage storage;
    [Tooltip("모델도 그림도 없는 재료의 임시 모양. 재료가 놓이는 자리도 여기에 맞춘다.")]
    [SerializeField] private GameObject itemVisual;
    [SerializeField] private TMP_Text label;
    [Tooltip("가마솥에 넣을 재료로 지정했을 때 보이는 표시")]
    [SerializeField] private GameObject selectedMark;
    [Tooltip("놓인 재료의 가장 긴 쪽 길이(m)")]
    [SerializeField, Min(0.1f)] private float itemSize = 0.4f;

    public Storage Storage => storage;

    /// <summary>지금 보이는 재료의 모양. 가마솥에 던질 때 쓴다.</summary>
    public GameObject ItemVisual => shown != null ? shown : itemVisual;
    public ItemType Item { get; private set; } = ItemType.None;

    private GameObject shown;

    private void Awake()
    {
        SetItem(ItemType.None);
        SetSelected(false);
    }

    public void SetItem(ItemType item)
    {
        Item = item;

        if (shown != null)
            Destroy(shown);

        shown = item == ItemType.None ? null : CreateVisual(item);
        itemVisual.SetActive(item != ItemType.None && shown == null);
        label.text = item == ItemType.None ? "" : ItemNames.Get(item);
    }

    /// <summary>재료의 3D 모델을 칸에 맞는 크기로 놓는다. 모델이 없으면 2D 그림을 세운다. 둘 다 없으면 null.</summary>
    private GameObject CreateVisual(ItemType item)
    {
        Transform place = itemVisual.transform;
        Vector3 bottom = place.position + Vector3.down * (place.lossyScale.y * 0.5f);
        GameObject prefab = storage.FindModel(item);

        if (prefab == null)
        {
            float size = SpiceItems.IsSpice(item) ? ItemPicture.SpiceSize : itemSize;
            ItemPicture picture = ItemPicture.Create(item, transform, bottom + Vector3.up * (size * 0.5f), size);
            return picture != null ? picture.gameObject : null;
        }

        GameObject model = Instantiate(prefab, bottom, transform.rotation, transform);
        Renderer body = model.GetComponentInChildren<Renderer>();

        if (body != null)
        {
            Vector3 size = body.bounds.size;
            model.transform.localScale *= itemSize / Mathf.Max(size.x, size.y, size.z);
        }

        return model;
    }

    public void SetSelected(bool isSelected)
    {
        selectedMark.SetActive(isSelected);
    }

    public string GetPrompt()
    {
        string prompt = "E - 재료 모두 보관";

        if (Item != ItemType.None)
            prompt += $"\n{ItemNames.Get(Item)}: 좌클릭 꺼내기 / 우클릭 지정";

        if (storage.Selected != null)
            prompt += $"\nF - 가마솥에 넣기 ({ItemNames.Get(storage.Selected.Item)})";

        return prompt;
    }

    public void Interact(PlayerFrogInteractor player)
    {
        storage.DepositAll(player.Inventory);
    }
}
