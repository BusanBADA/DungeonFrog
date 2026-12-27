
using UnityEngine;

public class Frog : MonoBehaviour, IInteractable
{
    [Header("Dialogue")]
    [SerializeField]
    private string greetingMessage =
        "왔는가. 오늘 내 상에 올릴 것을 명한다.";

    private ItemType requestedDish;
    private string orderLine = "";

    public string GreetingMessage => greetingMessage;

    /// <summary>주문 대사. 요리 이름과 개수를 숫자로 말하지 않고 수식어로 알려 준다.</summary>
    public string RequestMessage => orderLine;

    public ItemType RequestedDish => requestedDish;
    public string RequestedDishName { get; private set; } = "";
    public int RequestedMainCount { get; private set; }
    public int RequestedSubCount { get; private set; }

    private void Awake()
    {
        SelectOrder();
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
        orderLine = SageOrderLines.Load().Compose(recipe.main, recipe.mainCount, recipe.sub, recipe.subCount);

        Debug.Log($"[Frog] 이번 주문 요리: {RequestedDishName} " +
            $"(메인 {RequestedMainCount}개, 서브 {RequestedSubCount}개) {orderLine}");
    }

    public string GetPrompt()
    {
        return "E - 대화하기";
    }

    public void Interact(PlayerFrogInteractor player)
    {
        if (player == null || player.DialogueUI == null)
            return;

        player.DialogueUI.Open(this);
    }
}
