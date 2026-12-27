using UnityEngine;

public class Frog : MonoBehaviour, IInteractable
{
    [Header("Dialogue")]
    [SerializeField]
    private string greetingMessage =
        "안녕! 오늘은 특별한 요리를 부탁하고 싶어.";

    [SerializeField]
    private string requestMessage =
        "내가 원하는 요리를 만들어 줄 수 있겠니?";

    public string GreetingMessage => greetingMessage;
    public string RequestMessage => requestMessage;

    public string GetPrompt()
    {
        return "E - 대화하기";
    }

    public void Interact(PlayerFrogInteractor player)
    {
        if (player.DialogueUI != null)
            player.DialogueUI.Open(this);
    }
}
