
using UnityEngine;

public class Frog : MonoBehaviour, IInteractable
{
    [Header("Dialogue")]
    [SerializeField]
    private string greetingMessage =
        "왔는가. 오늘 내 상에 올릴 것을 명한다.";

    [Header("View")]
    [Tooltip("얼굴이 향하는 방향(이 오브젝트 기준). 요리를 먹을 때 카메라가 이쪽에서 올려다본다.")]
    [SerializeField] private Vector3 frontDirection = Vector3.back;

    private Cauldron cauldron;
    private ItemType requestedDish;
    private string orderLine = "";

    public string GreetingMessage => greetingMessage;

    /// <summary>주문 대사. 요리 이름과 개수를 숫자로 말하지 않고 수식어로 알려 준다.</summary>
    public string RequestMessage => orderLine;

    public ItemType RequestedDish => requestedDish;
    public string RequestedDishName { get; private set; } = "";
    public int RequestedMainCount { get; private set; }
    public int RequestedSubCount { get; private set; }

    /// <summary>얼굴이 향하는 수평 방향.</summary>
    public Vector3 Front => Vector3.ProjectOnPlane(transform.TransformDirection(frontDirection), Vector3.up).normalized;

    private void Awake()
    {
        SelectOrder();
    }

    private void Start()
    {
        cauldron = FindFirstObjectByType<Cauldron>();
    }

    // 그림이 있는 조합법 중에서 고른다 (DishRecipes). 심사도 여기에서 정한 요리와 개수를 쓰므로
    // 대사와 심사 기준이 항상 같다.
    private void SelectOrder()
    {
        DishRecipes.Recipe recipe = DishRecipes.Load().PickOrder(SaveSystem.CurrentStage);

        if (recipe == null)
        {
            Debug.LogError("[Frog] 주문 가능한 요리가 없습니다.");
            requestedDish = ItemType.None;
            return;
        }

        requestedDish = recipe.Dish;
        RequestedDishName = recipe.displayName;
        RequestedMainCount = recipe.mainCount;
        RequestedSubCount = recipe.subCount;
        orderLine = SageOrderLines.Load().Compose(recipe.main, recipe.mainCount, recipe.sub, recipe.subCount,
            SaveSystem.CurrentStage);

        Debug.Log($"[Frog] 이번 주문 요리: {RequestedDishName} " +
            $"(메인 {RequestedMainCount}개, 서브 {RequestedSubCount}개) {orderLine}");
    }

    private bool IsDishOffered => cauldron != null && cauldron.IsDishHeld;

    public string GetPrompt()
    {
        return IsDishOffered ? "E - 요리 바치기" : "E - 대화하기";
    }

    /// <summary>요리를 들고 있으면 바치고, 아니면 대화한다. 이어지는 심사는 JudgeUI가 보여 준다.</summary>
    public void Interact(PlayerFrogInteractor player)
    {
        if (IsDishOffered)
        {
            cauldron.ServeDish();
            return;
        }

        if (player == null || player.DialogueUI == null)
            return;

        player.DialogueUI.Open(this);
    }
}
