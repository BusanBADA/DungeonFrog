
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFrogInteractor : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 4f;

    private FrogDialogueUI dialogueUI;
    private CauldronCookingUI cookingUI;
    private PlayerInventory inventory;
    private InventoryUI inventoryUI;

    private Frog nearbyFrog;
    private Cauldron nearbyCauldron;

    private void Start()
    {
        dialogueUI = FindFirstObjectByType<FrogDialogueUI>();
        cookingUI = FindFirstObjectByType<CauldronCookingUI>();
        inventory = GetComponent<PlayerInventory>();
        inventoryUI = FindFirstObjectByType<InventoryUI>();

        if (dialogueUI == null)
            Debug.LogError("[PlayerInteractor] FrogDialogueUI를 찾을 수 없습니다.");

        if (cookingUI == null)
            Debug.LogError("[PlayerInteractor] CauldronCookingUI를 찾을 수 없습니다.");

        if (inventory == null)
            Debug.LogError("[PlayerInteractor] PlayerInventory를 찾을 수 없습니다.");

        if (inventoryUI == null)
            Debug.LogWarning("[PlayerInteractor] InventoryUI를 찾을 수 없습니다.");
    }

    private void Update()
    {
        if (dialogueUI == null || cookingUI == null)
            return;

        // 대화 또는 요리 UI가 열려 있다면 월드 상호작용 중단

        if (dialogueUI.IsDialogueOpen || cookingUI.IsOpen)
        {
            dialogueUI.SetInteractionPrompt((string)null);

            if (inventoryUI != null)
                inventoryUI.SetInputEnabled(false);

            return;
        }

        if (inventoryUI != null)
            inventoryUI.SetInputEnabled(true);


        DetectInteractionTarget();

        UpdateInteractionPrompt();

        HandleInteractionInput();
    }

    private void DetectInteractionTarget()
    {
        nearbyFrog = null;
        nearbyCauldron = null;

        float closestDistance = interactionDistance;

        Vector3 playerPosition = transform.position;

        Frog[] frogs = FindObjectsByType<Frog>(
            FindObjectsSortMode.None
        );

        foreach (Frog frog in frogs)
        {
            if (frog == null || frog.IsTalking)
                continue;

            float distance = GetHorizontalDistance(
                playerPosition,
                frog.transform.position
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                nearbyFrog = frog;
                nearbyCauldron = null;
            }
        }

        Cauldron[] cauldrons = FindObjectsByType<Cauldron>(
            FindObjectsSortMode.None
        );

        foreach (Cauldron cauldron in cauldrons)
        {
            if (cauldron == null)
                continue;

            float distance = GetHorizontalDistance(
                playerPosition,
                cauldron.transform.position
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                nearbyCauldron = cauldron;
                nearbyFrog = null;
            }
        }
    }

    private float GetHorizontalDistance(
        Vector3 a,
        Vector3 b)
    {
        Vector2 aXZ = new Vector2(a.x, a.z);
        Vector2 bXZ = new Vector2(b.x, b.z);

        return Vector2.Distance(aXZ, bXZ);
    }

    private void UpdateInteractionPrompt()
    {
        if (nearbyFrog != null)
        {
            dialogueUI.SetInteractionPrompt("E - 대화하기");
        }
        else if (nearbyCauldron != null)
        {
            dialogueUI.SetInteractionPrompt("E - 요리하기");
        }
        else
        {
            dialogueUI.SetInteractionPrompt((string)null);
        }
    }

    private void HandleInteractionInput()
    {
        if (Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        if (nearbyFrog != null)
        {
            nearbyFrog.StartDialogue(dialogueUI);

            Debug.Log("[PlayerInteractor] 개구리와 대화 시작");
        }
        else if (nearbyCauldron != null)
        {
            if (inventory == null)
                return;

            cookingUI.Open(nearbyCauldron, inventory);

            Debug.Log("[PlayerInteractor] 가마솥 요리 UI 열기");
        }
    }
}
