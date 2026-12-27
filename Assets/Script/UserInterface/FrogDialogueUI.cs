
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

    // 1920x1080 화면에서의 크기. 창과 이름표는 그림(UI_DIALOG)의 원래 크기 그대로 쓴다.
    private static readonly Vector2 ReferenceScreen = new Vector2(1920f, 1080f);
    private const float BottomMargin = 51f;

    private Frog currentFrog;
    private Canvas canvas;
    private Vector2 promptPosition;

    public bool IsDialogueOpen => currentFrog != null;

    /// <summary>대화창이 떠 있는지. 큰 대화창과 겹치는 인벤토리와 미션 창은 이 동안 숨는다.</summary>
    public static bool IsShowing { get; private set; }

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

        if (interactionPromptText != null)
            promptPosition = interactionPromptText.rectTransform.anchoredPosition;

        if (dialoguePanel != null)
        {
            canvas = dialoguePanel.GetComponentInParent<Canvas>(true).rootCanvas;
            ApplySprites();
            FitToScreen();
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
        panel.sizeDelta = sprites.dialogPanel.rect.size;
        UISprites.Apply(dialoguePanel.GetComponent<Image>(), sprites.dialogPanel);

        RectTransform tab = (RectTransform)new GameObject("NameTab", typeof(RectTransform), typeof(Image)).transform;
        tab.SetParent(panel, false);
        tab.SetAsFirstSibling();
        tab.anchorMin = tab.anchorMax = new Vector2(0f, 1f);
        tab.pivot = Vector2.zero;
        tab.anchoredPosition = new Vector2(28f, 0f);
        tab.sizeDelta = sprites.dialogName.rect.size;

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
            rect.offsetMax = new Vector2(0f, -22f);
            nameText.alignment = TextAlignmentOptions.Center;
            nameText.fontSize = 48f;
        }

        if (dialogueText != null)
        {
            RectTransform rect = dialogueText.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(76f, 116f);
            rect.offsetMax = new Vector2(-76f, -60f);
            dialogueText.enableAutoSizing = true; // 긴 주문도 버튼 위까지만 내려오게 한다.
            dialogueText.fontSizeMin = 26f;
            dialogueText.fontSizeMax = 42f;
        }

        if (confirmButton != null)
        {
            RectTransform rect = (RectTransform)confirmButton.transform;
            rect.anchoredPosition = new Vector2(-64f, 54f);
            rect.sizeDelta = new Vector2(240f, 56f);

            TMP_Text label = confirmButton.GetComponentInChildren<TMP_Text>(true);

            if (label != null)
                label.fontSize = 36f;
        }
    }

    // 이 캔버스는 해상도가 바뀌어도 크기를 조절하지 않으므로, 다른 화면과 같은 비율로 직접 맞춘다.
    private void FitToScreen()
    {
        Vector2 screen = canvas.pixelRect.size;

        if (screen.x <= 0f || screen.y <= 0f)
            return;

        float scale = Mathf.Sqrt(screen.x / ReferenceScreen.x * (screen.y / ReferenceScreen.y)) / canvas.scaleFactor;
        RectTransform panel = (RectTransform)dialoguePanel.transform;
        panel.localScale = new Vector3(scale, scale, 1f);
        panel.anchoredPosition = new Vector2(0f, BottomMargin * scale);
    }

    private void OnDestroy()
    {
        IsShowing = false;
        UIFocus.Close(this);
    }

    private void Update()
    {
        if (IsDialogueOpen)
            FitToScreen();

        if (IsDialogueOpen &&
            UIFocus.IsTop(this) &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    // 작은 화면에서 보관대의 세 줄 안내가 인벤토리 위의 획득 문구와 겹치면, 겹치는 만큼 위로 올린다.
    private void LateUpdate()
    {
        if (interactionPromptText == null || !interactionPromptText.isActiveAndEnabled)
            return;

        RectTransform rect = interactionPromptText.rectTransform;
        rect.anchoredPosition = promptPosition;

        if (!GameHUD.IsShowingMessage && !EnemyHealthUI.IsShowing)
            return;

        // 획득 문구나 적 체력 막대와 겹치면 그 위로 올린다.
        float top = EnemyHealthUI.IsShowing ? EnemyHealthUI.Top : GameHUD.MessageTop;

        float bottom = rect.TransformPoint(interactionPromptText.textBounds.min).y;
        float overlap = (top - bottom) / rect.lossyScale.y;

        if (overlap > 0f)
            rect.anchoredPosition = promptPosition + Vector2.up * (overlap + 4f);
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
        IsShowing = true;
        FitToScreen();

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
        IsShowing = false;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        UIFocus.Close(this);
    }
}
