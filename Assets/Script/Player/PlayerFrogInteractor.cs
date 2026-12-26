
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFrogInteractor : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 4f;

    private FrogDialogueUI dialogueUI;
    private Frog nearbyFrog;

    private void Start()
    {
        dialogueUI = FindFirstObjectByType<FrogDialogueUI>();

        if (dialogueUI == null)
        {
            Debug.LogError(
                "[PlayerFrogInteractor] FrogDialogueUI를 찾을 수 없습니다."
            );
            return;
        }

        Debug.Log(
            "[PlayerFrogInteractor] FrogDialogueUI 연결 성공"
        );
    }

    private void Update()
    {
        if (dialogueUI == null)
            return;

        DetectFrog();

        bool canInteract =
            nearbyFrog != null &&
            !nearbyFrog.IsTalking;

        dialogueUI.SetInteractionPrompt(canInteract);

        if (canInteract &&
            Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            Debug.Log(
                $"[PlayerFrogInteractor] 대화 시작: {nearbyFrog.name}"
            );

            nearbyFrog.StartDialogue(dialogueUI);
        }
    }

    private void DetectFrog()
    {
        Frog[] frogs = FindObjectsByType<Frog>(
            FindObjectsSortMode.None
        );

        Frog closestFrog = null;
        float closestDistance = interactionDistance;

        Vector3 playerPosition = transform.position;

        Vector2 playerXZ = new Vector2(
            playerPosition.x,
            playerPosition.z
        );

        foreach (Frog frog in frogs)
        {
            if (frog == null)
                continue;

            Vector3 frogPosition = frog.transform.position;

            Vector2 frogXZ = new Vector2(
                frogPosition.x,
                frogPosition.z
            );

            float distance = Vector2.Distance(
                playerXZ,
                frogXZ
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestFrog = frog;
            }
        }

        if (nearbyFrog != closestFrog)
        {
            nearbyFrog = closestFrog;

            if (nearbyFrog != null)
            {
                Debug.Log(
                    $"[PlayerFrogInteractor] Frog 감지: " +
                    $"{nearbyFrog.name} | 거리: {closestDistance:F2}"
                );
            }
            else
            {
                Debug.Log(
                    "[PlayerFrogInteractor] Frog 감지 해제"
                );
            }
        }
    }
}
