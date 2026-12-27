using UnityEngine;

/// <summary>달리기와 공격에 쓰는 스태미나. 수치는 기획서 2.4의 임시값이다.</summary>
public class PlayerStamina : MonoBehaviour
{
    [SerializeField, Min(1f)] private float max = 100f;
    [SerializeField, Min(0f)] private float regenPerSecond = 25f;
    [Tooltip("마지막으로 쓴 뒤 다시 차기 시작할 때까지의 시간(초)")]
    [SerializeField, Min(0f)] private float regenDelay = 1f;

    private float lastUseTime = float.NegativeInfinity;

    public float Current { get; private set; }
    public float Max => max + PlayerRewards.Get(PlayerRewards.LizardCharm);

    private void Awake()
    {
        Current = Max;
    }

    private void Update()
    {
        if (Current < Max && Time.time >= lastUseTime + regenDelay)
            Current = Mathf.Min(Max, Current + regenPerSecond * Time.deltaTime);
    }

    /// <summary>한 번에 amount만큼 쓴다. 모자라면 쓰지 않고 false.</summary>
    public bool TryUse(float amount)
    {
        if (amount <= 0f)
            return true;

        if (Current < amount)
            return false;

        Current -= amount;
        lastUseTime = Time.time;
        return true;
    }

    /// <summary>달리기처럼 계속 쓴다. 남은 것이 없으면 false.</summary>
    public bool Drain(float amount)
    {
        if (Current <= 0f)
            return false;

        Current = Mathf.Max(0f, Current - amount);
        lastUseTime = Time.time;
        return true;
    }
}
