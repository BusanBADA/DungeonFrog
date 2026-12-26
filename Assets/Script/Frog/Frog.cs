
using UnityEngine;

public class Frog : MonoBehaviour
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

    private bool isTalking;

    public bool IsTalking => isTalking;

    public void StartDialogue(FrogDialogueUI dialogueUI)
    {
        if (isTalking || dialogueUI == null)
            return;

        isTalking = true;

        dialogueUI.Open(this);
    }

    public void EndDialogue()
    {
        isTalking = false;
    }
}
