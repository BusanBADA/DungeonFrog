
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
            ApplySprites();
            dialoguePanel.SetActive(false);
        }

        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveListener(Confirm);
            confirmButton.onClick.AddListener(Confirm);
        }
    }

    // 이름표는 대화창 위에 붙이고, 글자는 테두리 안쪽으로 옮긴다.
    private void ApplySprites()
    {
        UISprites sprites = UISprites.Load();

        if (sprites == null)
            return;

        RectTransform panel = (RectTransform)dialoguePanel.transform;
        panel.sizeDelta = new Vector2(760f, 240f);
        panel.anchoredPosition += Vector2.up * 20f;
        UISprites.Apply(dialoguePanel.GetComponent<Image>(), sprites.dialogPanel);

        RectTransform tab = (RectTransform)new GameObject("NameTab", typeof(RectTransform), typeof(Image)).transform;
        tab.SetParent(panel, false);
        tab.SetAsFirstSibling();
        tab.anchorMin = tab.anchorMax = new Vector2(0f, 1f);
        tab.pivot = Vector2.zero;
        tab.anchoredPosition = new Vector2(16f, -3f);
        tab.sizeDelta = new Vector2(210f, 210f * sprites.dialogName.rect.height / sprites.dialogName.rect.width);

        Image tabImage = tab.GetComponent<Image>();
        UISprites.Apply(tabImage, sprites.dialogName);
        tabImage.raycastTarget = false;

        if (nameText != null)
        {
            RectTransform rect = nameText.rectTransform;
            rect.SetParent(tab, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = new Vector2(0f, -12f);
            nameText.alignment = TextAlignmentOptions.Center;
            nameText.fontSize = 30f;
        }

        if (dialogueText != null)
        {
            RectTransform rect = dialogueText.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(52f, 44f);
            rect.offsetMax = new Vector2(-52f, -44f);
        }

        if (confirmButton != null)
            ((RectTransform)confirmButton.transform).anchoredPosition = new Vector2(-52f, 46f);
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
