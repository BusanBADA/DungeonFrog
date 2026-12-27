using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 가마솥에서 든 요리의 2D 그림을 1인칭 손 위치에 보여 준다. 걸으면 조금 흔들린다.
/// 요리를 들고 있는지는 Cauldron이 기억하고, 이 스크립트는 보여 주기만 한다.
/// </summary>
public class HeldDishView : MonoBehaviour
{
    [Tooltip("화면 오른쪽 아래 모서리에서 그림 가운데까지의 위치 (1920x1080 기준)")]
    [SerializeField] private Vector2 position = new Vector2(-250f, 340f);
    [SerializeField, Min(1f)] private float size = 460f;
    [SerializeField] private float tilt = 6f;

    [Header("흔들림")]
    [Tooltip("걸을 때 흔들리는 크기")]
    [SerializeField, Min(0f)] private float walkSway = 14f;
    [Tooltip("1m를 걷는 동안 흔들리는 빠르기")]
    [SerializeField, Min(0f)] private float swayPerMeter = 1.6f;

    private Cauldron cauldron;
    private GameObject canvas;
    private RectTransform holder;
    private Image dishImage;
    private Image toppingImage;
    private Vector3 lastPosition;
    private float walked;
    private float swayAmount;

    /// <summary>요리를 들고 있으면 두 손을 쓰므로 공격할 수 없다.</summary>
    public bool IsHolding => cauldron != null && cauldron.IsDishHeld;

    private void Start()
    {
        cauldron = FindFirstObjectByType<Cauldron>();
        lastPosition = transform.position;
        Build();
    }

    private void OnDestroy()
    {
        Destroy(canvas);
    }

    private void LateUpdate()
    {
        if (canvas.activeSelf != IsHolding)
            Show(IsHolding);

        Vector3 moved = transform.position - lastPosition;
        lastPosition = transform.position;

        if (!IsHolding || Time.deltaTime <= 0f)
            return;

        moved.y = 0f;
        walked += moved.magnitude;
        float target = moved.magnitude > 0.001f ? walkSway : 0f;
        swayAmount = Mathf.MoveTowards(swayAmount, target, walkSway * 5f * Time.deltaTime);

        float angle = walked * swayPerMeter;
        holder.anchoredPosition = position +
            new Vector2(Mathf.Sin(angle), -Mathf.Abs(Mathf.Cos(angle))) * swayAmount;
    }

    private void Show(bool show)
    {
        if (show)
            DishRecipes.ShowPicture(cauldron.Dish, cauldron.DishIngredients, dishImage, toppingImage);

        canvas.SetActive(show);
    }

    // 다른 화면(HUD, 창)보다 뒤에 그려지도록 캔버스를 따로 만든다.
    private void Build()
    {
        canvas = new GameObject("HeldDish", typeof(Canvas), typeof(CanvasScaler));
        Canvas drawing = canvas.GetComponent<Canvas>();
        drawing.renderMode = RenderMode.ScreenSpaceOverlay;
        drawing.sortingOrder = -10;

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        holder = new GameObject("Dish", typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(canvas.transform, false);
        holder.anchorMin = holder.anchorMax = new Vector2(1f, 0f);
        holder.sizeDelta = new Vector2(size, size);
        holder.localRotation = Quaternion.Euler(0f, 0f, tilt);
        holder.anchoredPosition = position;

        dishImage = CreateImage("Plate");
        toppingImage = CreateImage("Topping");
        canvas.SetActive(false);
    }

    private Image CreateImage(string objectName)
    {
        Image image = new GameObject(objectName, typeof(RectTransform)).AddComponent<Image>();
        RectTransform rect = image.rectTransform;
        rect.SetParent(holder, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }
}
