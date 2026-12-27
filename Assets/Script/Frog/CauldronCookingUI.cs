using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>가마솥 화면: 요리 시작 확인, 조리 중 막대, 완성된 요리의 정보 카드와 바치기 버튼.</summary>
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
        serveButton.onClick.AddListener(Serve);
        laterButton.onClick.AddListener(Close);

        BuildDishCard();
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
        SetPicture(dishImage, DishRecipes.GetPicture(cauldron.Dish, cauldron.DishIngredients, out Sprite topping));
        SetPicture(toppingImage, topping);

        dishNameText.text =
            "<size=70%>요리 완성!</size>\n" +
            DishRecipes.GetName(cauldron.Dish, cauldron.DishIngredients) +
            $"\n<size=60%>{Cauldron.Describe(cauldron.DishIngredients)}</size>";

        ShowOnly(dishPanel);
    }

    /// <summary>패널을 위로 늘려 그림을 넣고 글자와 버튼을 그 아래로 옮긴다.</summary>
    private void BuildDishCard()
    {
        const float pictureSize = 280f;

        RectTransform panel = (RectTransform)dishPanel.transform;
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, 640f);

        dishImage = CreatePicture("DishImage", pictureSize);
        toppingImage = CreatePicture("ToppingImage", pictureSize);

        RectTransform nameRect = dishNameText.rectTransform;
        nameRect.anchoredPosition = new Vector2(0f, -80f);
        nameRect.sizeDelta = new Vector2(nameRect.sizeDelta.x, 170f);

        MoveDown(serveButton);
        MoveDown(laterButton);
    }

    private Image CreatePicture(string objectName, float size)
    {
        GameObject holder = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)holder.transform;
        rect.SetParent(dishPanel.transform, false);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = new Vector2(0f, 160f);

        Image image = holder.GetComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static void SetPicture(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.enabled = sprite != null;
    }

    private static void MoveDown(Button button)
    {
        RectTransform rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -245f);
    }

    private void Serve()
    {
        cauldron.ServeDish();
        Close(); // 이어지는 심사는 JudgeUI가 보여준다.
    }

    private void ShowOnly(GameObject panel)
    {
        confirmPanel.SetActive(panel == confirmPanel);
        progressPanel.SetActive(panel == progressPanel);
        dishPanel.SetActive(panel == dishPanel);
    }
}
