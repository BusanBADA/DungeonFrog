
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FrogDialogueUI : MonoBehaviour
{
    [Header("Interaction UI")]
    [SerializeField] private GameObject interactionPrompt;

    [Header("Dialogue UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Button confirmButton;

    private Frog currentFrog;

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
            confirmButton.onClick.AddListener(Close);
    }

    public void SetInteractionPrompt(bool visible)
    {
        if (interactionPrompt == null)
            return;

        if (currentFrog != null)
            visible = false;

        if (interactionPrompt.activeSelf != visible)
            interactionPrompt.SetActive(visible);
    }

    public void Open(Frog frog)
    {
        if (frog == null)
            return;

        currentFrog = frog;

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

        dialoguePanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
