
using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 화면 가운데로 조준한 대상(개구리, 가마솥, 보관대, 떨어진 재료)을 사용한다.
/// 홀드 상호작용은 PlayerGathering이 처리한다.
/// </summary>
public class PlayerFrogInteractor : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 2f;
    [Tooltip("벽의 낙서(WallScrawl)를 볼 수 있는 거리(m)")]
    [SerializeField] private float scrawlDistance = 6f;

    private static readonly RaycastHit[] hits = new RaycastHit[32];

    private Camera playerCamera;
    private FrogDialogueUI dialogueUI;
    private IInteractable target;
    private IInteractable focused;
    private PlayerGathering gathering;

    public PlayerInventory Inventory { get; private set; }
    public FrogDialogueUI DialogueUI => dialogueUI;
    public CauldronCookingUI CookingUI { get; private set; }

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

        if (UIFocus.BlocksInput)
        {
            gathering.Cancel();
            UpdatePrompt(null);
            return;
        }

        bool finished = gathering.Tick(target);

        string prompt = IsGathering && target is IHoldInteractable holdTarget
            ? holdTarget.HoldingPrompt
            : target?.GetPrompt();

        UpdatePrompt(prompt);
        UpdateFocusSound(string.IsNullOrEmpty(prompt) ? null : target);

        if (target == null || Keyboard.current == null)
        {
            if (!IsGathering)
                gathering.Cancel();

            return;
        }

        // 채집이 완료된 경우 아이템 획득
        if (finished)
        {
            target.Interact(this);
            return;
        }

        // 이미 홀드 상호작용 중이면 다른 입력을 처리하지 않는다.
        if (IsGathering)
            return;

        // E키를 처음 누른 순간
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            Debug.Log($"[Interactor] E 입력 감지 / 대상: {target?.GetType().Name}");

            Use(target);
            return;
        }

        if (target is StorageSlot slot)
            HandleStorageInput(slot);
        else if (target is Cauldron cauldron &&
                 cauldron.Storage != null &&
                 Keyboard.current.fKey.wasPressedThisFrame)
            cauldron.Storage.MoveSelectedToCauldron();
    }

    private void Use(IInteractable interactable)
    {
        Debug.Log($"[Interactor] Use 호출: {interactable?.GetType().Name}");

        Debug.Log($"[Interactor] IHoldInteractable 구현 여부: {interactable is IHoldInteractable}");

        if (interactable is IHoldInteractable holdTarget)
        {
            Debug.Log($"[Interactor] 홀드 시간: {holdTarget.HoldTime}");

            if (holdTarget.HoldTime <= 0f)
            {
                Debug.Log("[Interactor] 일반 줍기 실행");
                interactable.Interact(this);
                return;
            }

            bool canStart = holdTarget.CanStartHold(this);

            Debug.Log($"[Interactor] CanStartHold 결과: {canStart}");

            if (canStart)
            {
                Debug.Log("[Interactor] Begin 호출 직전");
                gathering.Begin(holdTarget);
            }

            return;
        }

        Debug.Log("[Interactor] 홀드 인터페이스가 없어 일반 상호작용 실행");
        interactable.Interact(this);
    }

    private void UpdatePrompt(string prompt)
    {
        if (dialogueUI != null)
            dialogueUI.SetInteractionPrompt(prompt);
    }

    private void UpdateFocusSound(IInteractable usable)
    {
        if (usable == focused)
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
            return;
        else if (Mouse.current != null &&
                 Mouse.current.leftButton.wasPressedThisFrame)
            slot.Storage.Withdraw(slot, Inventory);
        else if (Mouse.current != null &&
                 Mouse.current.rightButton.wasPressedThisFrame)
            slot.Storage.Select(slot);
    }

    /// <summary>
    /// 화면 가운데에서 가장 가까운 대상.
    /// 벽 등에 가려진 대상과, 튜토리얼에서 아직 쓸 수 없는 대상은 고르지 않는다.
    /// </summary>
    public IInteractable FindTarget()
    {
        if (playerCamera == null)
            return null;

        Transform eye = playerCamera.transform;

        int count = Physics.RaycastNonAlloc(
            eye.position,
            eye.forward,
            hits,
            Mathf.Max(interactionDistance, scrawlDistance),
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide);

        Array.Sort(hits, 0, count, HitDistanceComparer.Instance);

        for (int i = 0; i < count; i++)
        {
            Collider hit = hits[i].collider;

            if (hit.transform.IsChildOf(transform))
                continue;

            IInteractable found = hit.GetComponentInParent<IInteractable>();

            bool inReach = hits[i].distance <=
                (found is WallScrawl ? scrawlDistance : interactionDistance);

            if (found != null && inReach)
                return StageTutorial.CanUse(found) ? found : null;

            if (!hit.isTrigger)
                return null;
        }

        return null;
    }

    private class HitDistanceComparer :
        System.Collections.Generic.IComparer<RaycastHit>
    {
        public static readonly HitDistanceComparer Instance =
            new HitDistanceComparer();

        public int Compare(RaycastHit a, RaycastHit b)
        {
            return a.distance.CompareTo(b.distance);
        }
    }
}
