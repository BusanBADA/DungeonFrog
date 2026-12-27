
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

    [Tooltip("인벤토리 줄의 크기. 1이면 너비 500이고, 칸과 그림과 글자가 함께 커진다.")]
    [SerializeField, Min(0.1f)] private float panelScale = 2f;

    [Header("Item Display Data")]
    [SerializeField] private ItemDisplayData[] itemDisplays;

    private const string EatPromptText = "우클릭을 눌러 섭취";

    // 작은 화면에서는 이 비율을 넘지 않게 줄인다.
    private const float MaxScreenWidth = 0.9f;
    private const float MaxScreenHeight = 0.3f;
    private const float EatPromptGap = 8f;

    private static readonly Color NameColor = new Color(1f, 0.96f, 0.88f);
    private static readonly Color SelectedNameColor = new Color(0.24f, 0.12f, 0.1f);

    /// <summary>인벤토리 위에 뜨는 안내 글자의 위쪽 끝 (화면 좌표). 적 체력 막대가 그 위에 놓인다.</summary>
    public static float PromptTop { get; private set; }

    private bool isSubscribed;
    private CanvasGroup panelGroup;
    private Image rowImage;
    private Sprite[] rows;
    private GameObject emptyRow;
    private PlayerEating eating;
    private TMP_Text eatPrompt;

    private void Awake()
    {
        // 마우스 버튼 클릭 기능 제거
        foreach (InventorySlotUI slot in slots)
        {
            if (slot != null && slot.button != null)
            {
                slot.button.interactable = false;
            }

            if (slot != null && slot.iconImage != null)
                PlaceIcon(slot.iconImage);

            if (slot != null && slot.nameText != null)
                PlaceName(slot.nameText);
        }

        panelGroup = slots[0].button.transform.parent.parent.gameObject.AddComponent<CanvasGroup>();
        BuildRow();
        BuildEatPrompt();
    }

    // 칸 다섯 개를 한 장으로 그린 그림을 뒤에 깔고, 씬에 있던 흰 칸은 숨긴다.
    private void BuildRow()
    {
        UISprites sprites = UISprites.Load();

        if (sprites == null)
            return;

        rows = sprites.inventoryRows;

        foreach (InventorySlotUI slot in slots)
        {
            if (slot == null || slot.button == null)
                continue;

            slot.button.image.enabled = false;

            Transform background = slot.button.transform.Find("BackGround");

            if (background != null)
                background.gameObject.SetActive(false);

            if (slot.selectionHighlight != null)
                slot.selectionHighlight.SetActive(false);
        }

        RectTransform container = (RectTransform)slots[0].button.transform.parent;
        rowImage = container.parent.GetComponent<Image>();
        UISprites.Apply(rowImage, rows[0]);

        RectTransform panel = rowImage.rectTransform;
        Rect size = rows[0].rect;
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, panel.sizeDelta.x * size.height / size.width);
        panel.anchoredPosition += Vector2.up * 10f;

        BuildEmptyRow(panel);
    }

    // 고른 칸이 없는 줄은 그림에 없으므로, 고르지 않은 칸만 보이게 두 줄을 잘라 이어 붙인다.
    private void BuildEmptyRow(RectTransform panel)
    {
        const float Cut = 0.785f; // 네 번째 칸과 다섯 번째 칸의 경계

        emptyRow = new GameObject("EmptyRow", typeof(RectTransform));
        RectTransform holder = (RectTransform)emptyRow.transform;
        holder.SetParent(panel, false);
        holder.SetAsFirstSibling();
        Stretch(holder, 0f, 1f);

        AddRowPart(holder, rows[PlayerInventory.MaxSlots - 1], 0f, Cut);
        AddRowPart(holder, rows[0], Cut, 1f);
    }

    private static void AddRowPart(RectTransform parent, Sprite row, float from, float to)
    {
        Rect area = row.rect;
        area.xMin = row.rect.xMin + Mathf.Round(row.rect.width * from);
        area.xMax = row.rect.xMin + Mathf.Round(row.rect.width * to);

        Image part = new GameObject(row.name, typeof(RectTransform)).AddComponent<Image>();
        part.rectTransform.SetParent(parent, false);
        Stretch(part.rectTransform, from, to);
        part.sprite = Sprite.Create(row.texture, area, new Vector2(0.5f, 0.5f), row.pixelsPerUnit);
        part.raycastTarget = false;
    }

    private static void Stretch(RectTransform rect, float from, float to)
    {
        rect.anchorMin = new Vector2(from, 0f);
        rect.anchorMax = new Vector2(to, 1f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // 먹을 수 있는 재료를 고르면 인벤토리 바로 위에 뜨는 안내
    private void BuildEatPrompt()
    {
        Transform panel = slots[0].button.transform.parent.parent;

        eatPrompt = new GameObject("EatPrompt", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        RectTransform rect = eatPrompt.rectTransform;
        rect.SetParent(panel, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(500f, 36f);

        eatPrompt.font = slots[0].nameText.font;
        eatPrompt.fontSize = 28f;
        eatPrompt.alignment = TextAlignmentOptions.Center;
        eatPrompt.raycastTarget = false;
        eatPrompt.text = EatPromptText;
        eatPrompt.enabled = false;
    }

    // 줄 전체를 키우고, 바로 위에 뜨는 안내 글자는 원래 크기로 둔다.
    private void FitToScreen()
    {
        RectTransform panel = (RectTransform)panelGroup.transform;
        Vector2 screen = ((RectTransform)panel.parent).rect.size;

        if (screen.x <= 0f || screen.y <= 0f)
            return;

        float scale = Mathf.Min(
            panelScale,
            screen.x * MaxScreenWidth / panel.rect.width,
            screen.y * MaxScreenHeight / panel.rect.height);

        panel.localScale = new Vector3(scale, scale, 1f);

        RectTransform prompt = eatPrompt.rectTransform;
        prompt.localScale = new Vector3(1f / scale, 1f / scale, 1f);
        prompt.anchoredPosition = new Vector2(0f, EatPromptGap / scale);

        // 획득과 섭취 문구도 같은 자리에 띄운다. 그동안 섭취 안내는 숨긴다.
        GameHUD.PlaceMessage(prompt.TransformPoint(prompt.rect.center));
        PromptTop = prompt.TransformPoint(prompt.rect.max).y;
    }

    // 칸 테두리 안쪽에 그림과 이름을 위아래로 넣는다.
    private static void PlaceIcon(Image icon)
    {
        icon.rectTransform.sizeDelta = new Vector2(54f, 54f);
        icon.rectTransform.anchoredPosition = new Vector2(0f, 9f);
        icon.preserveAspect = true;
    }

    private static void PlaceName(TMP_Text text)
    {
        text.rectTransform.sizeDelta = new Vector2(70f, 18f);
        text.rectTransform.anchoredPosition = new Vector2(0f, 14f);
        text.enableAutoSizing = true;
        text.fontSizeMin = 8f;
        text.fontSizeMax = 16f;
        text.textWrappingMode = TextWrappingModes.NoWrap;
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

    private void LateUpdate()
    {
        panelGroup.alpha = FrogDialogueUI.IsShowing ? 0f : 1f; // 큰 대화창과 겹친다.
        eatPrompt.enabled = eating != null && eating.ShowsPrompt && !GameHUD.IsShowingMessage;
        FitToScreen();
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
        eating = found.GetComponent<PlayerEating>();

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

        // 숫자키 1~5로 슬롯 선택, 고른 칸의 숫자를 다시 누르면 선택 해제
        if (Keyboard.current.digit1Key.wasPressedThisFrame)
            ToggleSlot(0);

        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
            ToggleSlot(1);

        else if (Keyboard.current.digit3Key.wasPressedThisFrame)
            ToggleSlot(2);

        else if (Keyboard.current.digit4Key.wasPressedThisFrame)
            ToggleSlot(3);

        else if (Keyboard.current.digit5Key.wasPressedThisFrame)
            ToggleSlot(4);

        // G키로 아이템 버리기
        if (Keyboard.current.gKey.wasPressedThisFrame)
            DropSelectedItem();
    }

    // 휠을 내리면 다음 칸, 올리면 이전 칸
    private void HandleMouseWheel()
    {
        if (Mouse.current == null || inventory == null)
            return;

        float scroll = Mouse.current.scroll.ReadValue().y;

        if (scroll == 0f)
            return;

        int last = PlayerInventory.MaxSlots - 1;
        int index = inventory.SelectedIndex;

        if (scroll < 0f)
            SelectSlot(index >= last ? 0 : index + 1);
        else
            SelectSlot(index <= 0 ? last : index - 1);
    }

    private void ToggleSlot(int index)
    {
        if (inventory != null)
            SelectSlot(index == inventory.SelectedIndex ? -1 : index);
    }

    private void SelectSlot(int index)
    {
        UISoundPlayer.Play(UISoundType.Focus);
        inventory.Select(index); // OnInventoryChanged로 화면도 바뀐다.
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

        if (inventory.SelectedIndex < 0)
        {
            GameHUD.ShowMessage("숫자키로 버릴 재료를 먼저 고르세요.");
            return;
        }

        ItemType item = inventory.RemoveAt(inventory.SelectedIndex);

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

            if (rowImage != null)
            {
                if (slot.nameText != null)
                    slot.nameText.color = i == inventory.SelectedIndex ? SelectedNameColor : NameColor;
            }
            else if (slot.selectionHighlight != null)
            {
                slot.selectionHighlight.SetActive(
                    i == inventory.SelectedIndex
                );
            }
        }

        if (rowImage != null)
        {
            bool hasSelection = inventory.SelectedIndex >= 0;
            rowImage.enabled = hasSelection;
            emptyRow.SetActive(!hasSelection);

            if (hasSelection)
                rowImage.sprite = rows[inventory.SelectedIndex];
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
