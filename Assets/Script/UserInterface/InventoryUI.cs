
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
    [SerializeField] private float dropDistance = 1.5f;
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
        }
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

        if (!inputEnabled)
            return;

        HandleKeyboardInput();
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

        // Q키로 아이템 버리기
        if (Keyboard.current.qKey.wasPressedThisFrame)
            DropSelectedItem();
    }

    private void SelectSlot(int index)
    {
        selectedSlotIndex = index;

        RefreshUI();

        Debug.Log($"[InventoryUI] 슬롯 {index + 1} 선택");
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

        InventoryItem item =
            inventory.GetItemAt(selectedSlotIndex);

        if (item == null)
        {
            Debug.Log("[InventoryUI] 선택한 슬롯이 비어 있습니다.");
            return;
        }

        // 월드 아이템 생성 위치
        Vector3 dropPosition =
            playerTransform.position +
            playerTransform.forward * dropDistance +
            Vector3.up * dropHeight;

        // 월드 아이템 생성
        WorldItem worldItem = Instantiate(
            worldItemPrefab,
            dropPosition,
            Quaternion.identity
        );

        worldItem.Initialize(
            item.itemType,
            1,
            0.75f
        );

        // 인벤토리에서 1개 제거
        inventory.RemoveItem(item.itemType, 1);

        Debug.Log(
            $"[InventoryUI] 슬롯 {selectedSlotIndex + 1}에서 " +
            $"{item.itemType} 1개 버림"
        );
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

            InventoryItem item = inventory.GetItemAt(i);

            if (item == null)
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
        InventoryItem item)
    {
        ItemDisplayData display =
            GetDisplayData(item.itemType);

        if (slot.iconImage != null)
        {
            slot.iconImage.sprite =
                display != null ? display.icon : null;

            slot.iconImage.enabled =
                display != null && display.icon != null;
        }

        if (slot.nameText != null)
        {
            slot.nameText.text =
                display != null &&
                !string.IsNullOrEmpty(display.displayName)
                ? display.displayName
                : item.itemType.ToString();
        }

        if (slot.amountText != null)
            slot.amountText.text = $"x{item.amount}";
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

    private bool inputEnabled = true;

    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
    }
}
