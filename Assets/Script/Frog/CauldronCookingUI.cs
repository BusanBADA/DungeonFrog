using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>가마솥 화면: 요리 시작 확인, 조리 중 막대, 완성된 요리의 정보 카드와 손에 들기 버튼.</summary>
public class CauldronCookingUI : MonoBehaviour
{
    [Header("요리 시작 확인")]
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("조리 중")]
    [SerializeField] private GameObject progressPanel;
    [Tooltip("왼쪽을 기준으로 가로로 늘어나는 막대")]
    [SerializeField] private RectTransform progressFill;

    [Header("요리 완성")]
    [SerializeField] private GameObject dishPanel;
    [SerializeField] private TMP_Text dishNameText;
    [Tooltip("누르면 요리를 손에 든다. 글자는 실행할 때 바꾼다.")]
    [SerializeField] private Button serveButton;
    [SerializeField] private Button laterButton;

    // 요리 그림 자리. 씬을 고치지 않게 실행할 때 dishPanel 안에 만든다.
    private Image dishImage;
    private Image toppingImage;

    private Cauldron cauldron;

    public bool IsOpen => cauldron != null;

    private void Awake()
    {
        yesButton.onClick.AddListener(StartCooking);
        noButton.onClick.AddListener(Close);
        serveButton.onClick.AddListener(Take);
        laterButton.onClick.AddListener(Close);

        BuildConfirmPanel();
        BuildDishCard();
        ScreenDim.AddTo(dishPanel);
        ShowOnly(null);
    }

    private void OnDestroy()
    {
        UIFocus.Close(this);
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        if (progressPanel.activeSelf)
        {
            progressFill.localScale = new Vector3(cauldron.Progress, 1f, 1f);

            if (!cauldron.IsCooking)
                ShowDish();

            return;
        }

        if (UIFocus.IsTop(this) && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    public void Open(Cauldron target)
    {
        if (target.IsCooking)
            return;

        if (target.Dish == ItemType.None)
        {
            string reason = target.GetBlockedReason();

            if (reason != null)
            {
                GameHUD.ShowMessage(reason);
                UISoundPlayer.Play(UISoundType.Deny);
                return;
            }
        }

        cauldron = target;
        UIFocus.Open(this);

        if (target.Dish != ItemType.None)
            ShowDish();
        else
            ShowOnly(confirmPanel);
    }

    public void Close()
    {
        cauldron = null;
        ShowOnly(null);
        UIFocus.Close(this);
    }

    private void StartCooking()
    {
        if (!cauldron.StartCooking())
        {
            Close();
            return;
        }

        progressFill.localScale = new Vector3(0f, 1f, 1f);
        ShowOnly(progressPanel);
    }

    private void ShowDish()
    {
        DishRecipes.ShowPicture(cauldron.Dish, cauldron.DishIngredients, dishImage, toppingImage);

        dishNameText.text =
            DishRecipes.GetName(cauldron.Dish, cauldron.DishIngredients) +
            $"\n<size=60%>{Cauldron.Describe(cauldron.DishIngredients)}</size>";

        ShowOnly(dishPanel);
    }

    /// <summary>질문과 버튼 글자가 그림에 들어 있으므로 씬의 글자는 숨긴다.</summary>
    private void BuildConfirmPanel()
    {
        UISprites sprites = UISprites.Load();

        if (sprites == null)
            return;

        SetPicture(confirmPanel.GetComponent<Image>(), sprites.confirmPanel);

        foreach (TMP_Text text in confirmPanel.GetComponentsInChildren<TMP_Text>(true))
            text.gameObject.SetActive(false);

        SetPicture(yesButton.image, sprites.confirmYes);
        SetPicture(noButton.image, sprites.confirmNo);
        ((RectTransform)yesButton.transform).anchoredPosition = new Vector2(-180f, -52f);
        ((RectTransform)noButton.transform).anchoredPosition = new Vector2(180f, -52f);
    }

    private static void SetPicture(Image image, Sprite sprite)
    {
        UISprites.Apply(image, sprite);
        image.rectTransform.sizeDelta = sprite.rect.size;
    }

    /// <summary>카드 그림의 큰 칸에 요리 그림을, 작은 칸에 이름을 넣고 버튼은 카드 아래에 둔다.</summary>
    private void BuildDishCard()
    {
        const float pictureSize = 290f;

        UISprites sprites = UISprites.Load();

        if (sprites != null)
            SetPicture(dishPanel.GetComponent<Image>(), sprites.dishCard);

        RectTransform panel = (RectTransform)dishPanel.transform;
        panel.anchoredPosition = new Vector2(0f, 60f);

        dishImage = CreatePicture("DishImage", pictureSize);
        toppingImage = CreatePicture("ToppingImage", pictureSize);

        RectTransform nameRect = dishNameText.rectTransform;
        nameRect.anchoredPosition = new Vector2(-35f, -178f);
        nameRect.sizeDelta = new Vector2(380f, 72f);
        dishNameText.enableAutoSizing = true;
        dishNameText.fontSizeMin = 14f;
        dishNameText.fontSizeMax = 32f;

        serveButton.GetComponentInChildren<TMP_Text>().text = "손에 들기";
        MoveDown(serveButton);
        MoveDown(laterButton);
    }

    private Image CreatePicture(string objectName, float size)
    {
        GameObject holder = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)holder.transform;
        rect.SetParent(dishPanel.transform, false);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = new Vector2(-33f, 66f);

        Image image = holder.GetComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static void MoveDown(Button button)
    {
        RectTransform rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -440f);
    }

    private void Take()
    {
        cauldron.TakeDish();
        Close();
        GameHUD.ShowMessage("현자에게 가져가 E를 눌러 바치세요.");
    }

    private void ShowOnly(GameObject panel)
    {
        confirmPanel.SetActive(panel == confirmPanel);
        progressPanel.SetActive(panel == progressPanel);
        dishPanel.SetActive(panel == dishPanel);
    }
}
