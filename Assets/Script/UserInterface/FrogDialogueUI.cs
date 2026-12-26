
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FrogDialogueUI : MonoBehaviour
{
    [Header("Interaction UI")]
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TMP_Text interactionPromptText;

    [Header("Dialogue UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Button confirmButton;

    private Frog currentFrog;

    public bool IsDialogueOpen => currentFrog != null;

    private void Awake()
    {
        if (interactionPrompt == null)
            Debug.LogError("[FrogDialogueUI] InteractionPrompt가 비어 있습니다.");

        if (dialoguePanel == null)
            Debug.LogError("[FrogDialogueUI] DialoguePanel이 비어 있습니다.");

        if (confirmButton == null)
            Debug.LogError("[FrogDialogueUI] ConfirmButton이 비어 있습니다.");

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveListener(Close);
            confirmButton.onClick.AddListener(Close);
        }
    }

    // 상호작용 안내 표시
    public void SetInteractionPrompt(string message)
    {
        if (interactionPrompt == null)
            return;

        if (IsDialogueOpen || string.IsNullOrEmpty(message))
        {
            interactionPrompt.SetActive(false);
            return;
        }

        if (interactionPromptText != null)
            interactionPromptText.text = message;

        interactionPrompt.SetActive(true);
    }

    // 기존 호출과의 호환성 유지
    public void SetInteractionPrompt(bool visible)
    {
        SetInteractionPrompt(visible ? "E - 상호작용" : null);
    }

    public void Open(Frog frog)
    {
        if (frog == null || IsDialogueOpen)
            return;

        currentFrog = frog;

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        dialoguePanel.SetActive(true);

        nameText.text = "Frog";

        dialogueText.text =
            frog.GreetingMessage + "\n\n" +
            frog.RequestMessage;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (currentFrog != null)
        {
            currentFrog.EndDialogue();
            currentFrog = null;
        }

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
