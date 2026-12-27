using UnityEngine;

/// <summary>
/// 바닥에 떨어진 메모 뭉치. 조준하고 E를 누르면 메모 창이 열린다. 읽어도 사라지지 않는다.
/// StartRoom 프리팹 안에 놓여 있고, 정해진 스테이지가 아니면 나오지 않는다.
/// </summary>
public class MemoPile : MonoBehaviour, IInteractable
{
    [Tooltip("메모가 나오는 스테이지")]
    [SerializeField, Range(1, SaveSystem.StageCount)] private int stage = 1;
    [SerializeField] private string prompt = "E - 일기장 읽기";

    private void Awake()
    {
        gameObject.SetActive(SaveSystem.CurrentStage == stage);
    }

    public string GetPrompt() => prompt;

    public void Interact(PlayerFrogInteractor player)
    {
        MemoUI.Show();
    }
}
