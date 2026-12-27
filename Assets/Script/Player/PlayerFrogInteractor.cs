using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>화면 가운데로 조준한 대상(개구리, 가마솥, 보관대, 떨어진 재료)을 사용한다.</summary>
public class PlayerFrogInteractor : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 2f;

    private static readonly RaycastHit[] hits = new RaycastHit[32];

    private Camera playerCamera;
    private FrogDialogueUI dialogueUI;
    private IInteractable target;
    private IInteractable focused;
    private PlayerGathering gathering;

    public PlayerInventory Inventory { get; private set; }
    public FrogDialogueUI DialogueUI => dialogueUI;
    public CauldronCookingUI CookingUI { get; private set; }

    /// <summary>E를 꾹 눌러 채집하는 중</summary>
    public bool IsGathering => gathering != null && gathering.IsGathering;

    public bool IsAimingStorage => target is StorageSlot slot && slot != null;

    private void Awake()
    {
        gathering = gameObject.AddComponent<PlayerGathering>();
    }

    private void Start()
    {
        playerCamera = GetComponentInChildren<Camera>();
        Inventory = GetComponent<PlayerInventory>();
        dialogueUI = FindFirstObjectByType<FrogDialogueUI>();
        CookingUI = FindFirstObjectByType<CauldronCookingUI>();

        if (dialogueUI == null)
            Debug.LogError("[PlayerInteractor] FrogDialogueUI를 찾을 수 없습니다.");

        if (CookingUI == null)
            Debug.LogError("[PlayerInteractor] CauldronCookingUI를 찾을 수 없습니다.");
    }

    private void Update()
    {
        target = UIFocus.BlocksInput ? null : FindTarget();

        bool finished = gathering.Tick(target);
        string prompt = IsGathering ? ((IHoldInteractable)target).HoldingPrompt : target?.GetPrompt();

        if (dialogueUI != null)
            dialogueUI.SetInteractionPrompt(IsGathering ? null : prompt); // 채집 중에는 막대 위의 글자가 대신한다.

        UpdateFocusSound(string.IsNullOrEmpty(prompt) ? null : target);

        if (target == null || Keyboard.current == null)
            return;

        if (finished)
            target.Interact(this);
        else if (Keyboard.current.eKey.wasPressedThisFrame)
            Use(target);
        else if (target is StorageSlot slot)
            HandleStorageInput(slot);
        else if (target is Cauldron cauldron && cauldron.Storage != null &&
                 Keyboard.current.fKey.wasPressedThisFrame)
            cauldron.Storage.MoveSelectedToCauldron();
    }

    private void Use(IInteractable used)
    {
        if (!(used is IHoldInteractable hold) || hold.HoldTime <= 0f)
            used.Interact(this);
        else if (hold.CanStartHold(this))
            gathering.Begin(hold);
    }

    /// <summary>쓸 수 있는 대상을 새로 조준하면 소리를 낸다. 창을 닫고 같은 대상을 볼 때는 내지 않는다.</summary>
    private void UpdateFocusSound(IInteractable usable)
    {
        if (UIFocus.BlocksInput || usable == focused)
            return;

        focused = usable;

        if (focused != null)
            UISoundPlayer.Play(UISoundType.Focus);
    }

    private void HandleStorageInput(StorageSlot slot)
    {
        if (Keyboard.current.fKey.wasPressedThisFrame)
            slot.Storage.MoveSelectedToCauldron();
        else if (UIFocus.IsCursorHeld)
            return; // Alt로 꺼낸 커서의 클릭은 화면 버튼에만 쓴다.
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            slot.Storage.Withdraw(slot, Inventory);
        else if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            slot.Storage.Select(slot);
    }

    /// <summary>화면 가운데에서 가장 가까운 대상. 벽 등에 가려진 대상은 고르지 않는다.</summary>
    public IInteractable FindTarget()
    {
        Transform eye = playerCamera.transform;

        int count = Physics.RaycastNonAlloc(eye.position, eye.forward, hits, interactionDistance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        Array.Sort(hits, 0, count, HitDistanceComparer.Instance);

        for (int i = 0; i < count; i++)
        {
            Collider hit = hits[i].collider;

            if (hit.transform.IsChildOf(transform))
                continue;

            IInteractable found = hit.GetComponentInParent<IInteractable>();

            if (found != null)
                return found;

            if (!hit.isTrigger)
                return null;
        }

        return null;
    }

    private class HitDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
    {
        public static readonly HitDistanceComparer Instance = new HitDistanceComparer();

        public int Compare(RaycastHit a, RaycastHit b)
        {
            return a.distance.CompareTo(b.distance);
        }
    }
}
