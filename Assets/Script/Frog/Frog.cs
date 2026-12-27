
using UnityEngine;

public class Frog : MonoBehaviour, IInteractable
{
    [Header("Dialogue")]
    [SerializeField]
    private string greetingMessage =
        "안녕! 오늘은 특별한 요리를 부탁하고 싶어.";

    [Header("Food Request")]
    [SerializeField]
    private ItemType[] requestableDishes =
    {
        ItemType.Dish_AA,
        ItemType.Dish_AB,
        ItemType.Dish_AC,
        ItemType.Dish_BA,
        ItemType.Dish_BB,
        ItemType.Dish_BC,
        ItemType.Dish_CA,
        ItemType.Dish_CB,
        ItemType.Dish_CC
    };

    private ItemType requestedDish;

    public string GreetingMessage => greetingMessage;

    public string RequestMessage =>
        $"내가 원하는 요리는\n" +
        $"'{ItemNames.Get(requestedDish)}'이야!\n\n" +
        "만들어 줄 수 있겠니?";

    public ItemType RequestedDish => requestedDish;

    private void Awake()
    {
        SelectRandomDish();
    }

    private void SelectRandomDish()
    {
        if (requestableDishes == null ||
            requestableDishes.Length == 0)
        {
            Debug.LogError("[Frog] 주문 가능한 요리가 없습니다.");
            requestedDish = ItemType.None;
            return;
        }

        int randomIndex = Random.Range(0, requestableDishes.Length);

        requestedDish = requestableDishes[randomIndex];

        Debug.Log(
            $"[Frog] 이번 주문 요리: {ItemNames.Get(requestedDish)}"
        );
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
