using System;
using UnityEngine;

/// <summary>
/// 벽의 낙서. 조준하고 E를 누르면 그림을 화면에 크게 보여 준다.
/// 벽 앞에 가마솥과 보관대가 있어 다가갈 수 없으므로 멀리서도 쓸 수 있다. 거리는 PlayerFrogInteractor에 있다.
/// </summary>
public class WallScrawl : MonoBehaviour, IInteractable
{
    [Tooltip("E로 볼 수 있는 스테이지. 다른 스테이지에서는 벽 그림으로만 남는다.")]
    [SerializeField, Range(1, SaveSystem.StageCount)] private int stage = 1;
    [SerializeField] private Texture picture;
    [SerializeField] private string prompt = "E - 낙서 살펴보기";

    /// <summary>낙서를 열어 봤을 때.</summary>
    public static event Action Opened;

    private void Awake()
    {
        if (SaveSystem.CurrentStage != stage)
            GetComponent<Collider>().enabled = false;
    }

    public string GetPrompt() => prompt;

    public void Interact(PlayerFrogInteractor player)
    {
        ScrawlUI.Show(picture);
        Opened?.Invoke();
    }
}
