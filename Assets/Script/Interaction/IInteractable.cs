/// <summary>화면 가운데로 조준하고 E를 눌러 쓰는 대상.</summary>
public interface IInteractable
{
    /// <summary>화면에 띄울 안내 문구. 지금 쓸 수 없으면 null.</summary>
    string GetPrompt();

    void Interact(PlayerFrogInteractor player);
}
