/// <summary>E를 꾹 눌러야 쓸 수 있는 대상.</summary>
public interface IHoldInteractable : IInteractable
{
    /// <summary>E를 누르고 있어야 하는 시간(초). 0이면 한 번만 눌러도 된다.</summary>
    float HoldTime { get; }

    /// <summary>누르고 있는 동안 띄울 문구.</summary>
    string HoldingPrompt { get; }

    /// <summary>누르기 시작할 때 부른다. 지금 쓸 수 없으면 이유를 알리고 false.</summary>
    bool CanStartHold(PlayerFrogInteractor player);
}
