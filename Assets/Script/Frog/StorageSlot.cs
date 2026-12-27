using TMPro;
using UnityEngine;

/// <summary>보관대의 한 칸.</summary>
public class StorageSlot : MonoBehaviour, IInteractable
{
    [SerializeField] private Storage storage;
    [Tooltip("재료가 있을 때만 보이는 임시 모양")]
    [SerializeField] private GameObject itemVisual;
    [SerializeField] private TMP_Text label;
    [Tooltip("가마솥에 넣을 재료로 지정했을 때 보이는 표시")]
    [SerializeField] private GameObject selectedMark;

    public Storage Storage => storage;
    public GameObject ItemVisual => itemVisual;
    public ItemType Item { get; private set; } = ItemType.None;

    private void Awake()
    {
        SetItem(ItemType.None);
        SetSelected(false);
    }

    public void SetItem(ItemType item)
    {
        Item = item;
        itemVisual.SetActive(item != ItemType.None);
        label.text = item == ItemType.None ? "" : ItemNames.Get(item);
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
