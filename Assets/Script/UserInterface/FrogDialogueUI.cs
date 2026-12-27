
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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
    [Tooltip("대화창을 위로 올리는 높이. 흰 인벤토리 칸과 겹치면 주문 대사가 보이지 않는다.")]
    [SerializeField] private float raiseHeight = 110f;

    private Frog currentFrog;

    public bool IsDialogueOpen => currentFrog != null;

    private void Awake()
    {
        if (interactionPrompt == null)
            Debug.LogError("[FrogDialogueUI] InteractionPrompt가 비어 있습니다.");

        if (dialoguePanel == null)
            Debug.LogError("[FrogDialogueUI] DialoguePanel이 비어 있습니다.");

        if (nameText == null)
            Debug.LogError("[FrogDialogueUI] NameText가 비어 있습니다.");

        if (dialogueText == null)
            Debug.LogError("[FrogDialogueUI] DialogueText가 비어 있습니다.");

        if (confirmButton == null)
            Debug.LogError("[FrogDialogueUI] ConfirmButton이 비어 있습니다.");

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        if (dialoguePanel != null)
        {
            ((RectTransform)dialoguePanel.transform).anchoredPosition += Vector2.up * raiseHeight;
            dialoguePanel.SetActive(false);
        }

        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveListener(Confirm);
            confirmButton.onClick.AddListener(Confirm);
        }
    }

    private void OnDestroy()
    {
        UIFocus.Close(this);
    }

    private void Update()
    {
        if (IsDialogueOpen &&
            UIFocus.IsTop(this) &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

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

    public void Open(Frog frog)
    {
        if (frog == null || IsDialogueOpen)
            return;

        if (dialoguePanel == null)
            return;

        currentFrog = frog;

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        dialoguePanel.SetActive(true);

        if (nameText != null)
            nameText.text = "Frog";

        if (dialogueText != null)
        {
            dialogueText.text =
                frog.GreetingMessage + "\n\n" +
                frog.RequestMessage;
        }

        UIFocus.Open(this);

        GameSoundPlayer.PlayAt(
            GameSound.SageSpeak,
            frog.transform.position
        );
    }

    private void Confirm()
    {
        UISoundPlayer.Play(UISoundType.Click);
        Close();
    }

    public void Close()
    {
        currentFrog = null;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        UIFocus.Close(this);
    }
}
