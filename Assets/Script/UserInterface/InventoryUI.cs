
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [Serializable]
    public class ItemDisplayData
    {
        public ItemType itemType;
        public string displayName;
        public Sprite icon;
    }

    [Serializable]
    public class InventorySlotUI
    {
        public Button button;
        public Image iconImage;
        public TMP_Text nameText;
        public TMP_Text amountText;
        public GameObject selectionHighlight;
    }

    [Header("References")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private Transform playerTransform;

    [Header("World Item")]
    [SerializeField] private WorldItem worldItemPrefab;
    [SerializeField] private float dropDistance = 0.7f;
    [SerializeField] private float dropHeight = 0.5f;

    [Header("Slot UI")]
    [SerializeField]
    private InventorySlotUI[] slots =
        new InventorySlotUI[5];

    [Header("Item Display Data")]
    [SerializeField] private ItemDisplayData[] itemDisplays;

    [Header("Selection")]
    [SerializeField] private int selectedSlotIndex = 0;

    private bool isSubscribed;

    private void Awake()
    {
        selectedSlotIndex = Mathf.Clamp(
            selectedSlotIndex, 0, PlayerInventory.MaxSlots - 1
        );

        // 마우스 버튼 클릭 기능 제거
        foreach (InventorySlotUI slot in slots)
        {
            if (slot != null && slot.button != null)
            {
                slot.button.interactable = false;
            }

            if (slot != null && slot.iconImage != null)
                PlaceIcon(slot.iconImage);
        }
    }

    // 칸 아래쪽의 이름을 가리지 않게 그림을 줄여 위로 올린다.
    private static void PlaceIcon(Image icon)
    {
        icon.rectTransform.sizeDelta = new Vector2(70f, 70f);
        icon.rectTransform.anchoredPosition = new Vector2(0f, 13f);
        icon.preserveAspect = true;
    }

    private void OnEnable()
    {
        BindInventory();
    }

    private void Start()
    {
        TryFindInventory();
    }

    private void Update()
    {
        if (inventory == null)
            TryFindInventory();

        if (UIFocus.BlocksInput)
            return;

        HandleKeyboardInput();
        HandleMouseWheel();
    }

    private void OnDisable()
    {
        if (isSubscribed && inventory != null)
        {
            inventory.OnInventoryChanged -= RefreshUI;
            isSubscribed = false;
        }
    }

    private void TryFindInventory()
    {
        PlayerInventory found =
            FindFirstObjectByType<PlayerInventory>();

        if (found == null)
            return;

        inventory = found;
        playerTransform = found.transform;

        BindInventory();

        Debug.Log("[InventoryUI] 플레이어 인벤토리 연결 완료");
    }

    private void BindInventory()
    {
        if (inventory == null || isSubscribed)
            return;

        inventory.OnInventoryChanged += RefreshUI;
        isSubscribed = true;

        RefreshUI();
    }

    private void HandleKeyboardInput()
    {
        if (Keyboard.current == null)
            return;

        // 숫자키 1~5로 슬롯 선택
        if (Keyboard.current.digit1Key.wasPressedThisFrame)
            SelectSlot(0);

        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
            SelectSlot(1);

        else if (Keyboard.current.digit3Key.wasPressedThisFrame)
            SelectSlot(2);

        else if (Keyboard.current.digit4Key.wasPressedThisFrame)
            SelectSlot(3);

        else if (Keyboard.current.digit5Key.wasPressedThisFrame)
            SelectSlot(4);

        // G키로 아이템 버리기
        if (Keyboard.current.gKey.wasPressedThisFrame)
            DropSelectedItem();
    }

    // 휠을 내리면 다음 칸, 올리면 이전 칸
    private void HandleMouseWheel()
    {
        if (Mouse.current == null)
            return;

        float scroll = Mouse.current.scroll.ReadValue().y;

        if (scroll == 0f)
            return;

        int step = scroll < 0f ? 1 : PlayerInventory.MaxSlots - 1;
        SelectSlot((selectedSlotIndex + step) % PlayerInventory.MaxSlots);
    }

    private void SelectSlot(int index)
    {
        if (index != selectedSlotIndex)
            UISoundPlayer.Play(UISoundType.Focus);

        selectedSlotIndex = index;

        RefreshUI();
    }

    private void DropSelectedItem()
    {
        if (inventory == null || playerTransform == null)
            return;

        if (worldItemPrefab == null)
        {
            Debug.LogError(
                "[InventoryUI] WorldItem Prefab이 설정되지 않았습니다."
            );
            return;
        }

        ItemType item = inventory.RemoveAt(selectedSlotIndex);

        if (item == ItemType.None)
            return;

        // 발밑에서 살짝 앞. 바로 앞이 벽이면 제자리에 떨군다.
        Vector3 dropPosition = playerTransform.position;

        if (!Physics.Raycast(dropPosition, playerTransform.forward, dropDistance + 0.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            dropPosition += playerTransform.forward * dropDistance;

        if (Physics.Raycast(dropPosition, Vector3.down, out RaycastHit floor, 10f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            dropPosition = floor.point;

        dropPosition += Vector3.up * dropHeight;

        // 월드 아이템 생성
        WorldItem worldItem = Instantiate(
            worldItemPrefab,
            dropPosition,
            Quaternion.identity
        );

        worldItem.Initialize(item, 1, gathered: true);
        GameSoundPlayer.PlayAt(GameSound.ItemDrop, dropPosition);
    }

    public void RefreshUI()
    {
        if (inventory == null)
            return;

        for (int i = 0; i < slots.Length; i++)
        {
            InventorySlotUI slot = slots[i];

            if (slot == null)
                continue;

            ItemType item = inventory.GetItemAt(i);

            if (item == ItemType.None)
                SetEmptySlot(slot);
            else
                SetOccupiedSlot(slot, item);

            if (slot.selectionHighlight != null)
            {
                slot.selectionHighlight.SetActive(
                    i == selectedSlotIndex
                );
            }
        }
    }

    private void SetEmptySlot(InventorySlotUI slot)
    {
        if (slot.iconImage != null)
        {
            slot.iconImage.sprite = null;
            slot.iconImage.enabled = false;
        }

        if (slot.nameText != null)
            slot.nameText.text = "";

        if (slot.amountText != null)
            slot.amountText.text = "";
    }

    private void SetOccupiedSlot(
        InventorySlotUI slot,
        ItemType item)
    {
        ItemDisplayData display =
            GetDisplayData(item);

        if (slot.iconImage != null)
        {
            slot.iconImage.sprite =
                display != null && display.icon != null
                ? display.icon
                : AlbumData.FindIngredientIcon(item);

            slot.iconImage.enabled = slot.iconImage.sprite != null;
        }

        if (slot.nameText != null)
        {
            slot.nameText.text =
                display != null &&
                !string.IsNullOrEmpty(display.displayName)
                ? display.displayName
                : ItemNames.Get(item);
        }

        if (slot.amountText != null)
            slot.amountText.text = "";
    }

    private ItemDisplayData GetDisplayData(ItemType type)
    {
        foreach (ItemDisplayData data in itemDisplays)
        {
            if (data != null && data.itemType == type)
                return data;
        }

        return null;
    }
}
