using System;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 플레이어 체력. 수치는 기획서 2.4와 2.2의 임시값이다.
/// 몬스터 공격은 TakeDamage, 재료 먹기는 Heal을 부른다. 0이 되면 OnDied가 한 번 불리고 GameOverUI가 실패 화면을 연다.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    private const int GroanCount = 4;

    // 방어력이 아무리 높아도 받는 피해
    private const float MinDamage = 1f;

    [SerializeField, Min(1f)] private float max = 100f;
    [Tooltip("맞은 직후 다시 맞지 않는 시간(초)")]
    [SerializeField, Min(0f)] private float invincibleTime = 0.5f;

    private float invincibleUntil = float.NegativeInfinity;
    private int lastGroan = -1;

    public float Current { get; private set; }
    public float Max => max + PlayerRewards.Get(PlayerRewards.FlowerRing);
    public bool IsDead { get; private set; }

    /// <summary>이번 시도에서 한 번이라도 맞았는지. 심사의 특정 조건 점수에 쓴다.</summary>
    public bool HasBeenHurt { get; private set; }

    public event Action OnDied;

    /// <summary>실제로 맞을 때마다 불린다. 채집을 취소하는 데 쓴다.</summary>
    public event Action OnHurt;

    private void Awake()
    {
        Current = Max;
    }

    /// <summary>
    /// 피해를 준다. 실제로 맞았으면 true, 무적 시간이거나 이미 죽었으면 false.
    /// hurtSound에는 몬스터에 맞는 GameSound.HurtScratch(늑대), HurtHarpoon(어인), HurtFist(걷는 나무)를 넘긴다.
    /// </summary>
    public bool TakeDamage(float damage, GameSound hurtSound = GameSound.None)
    {
        if (IsDead || damage <= 0f || Time.time < invincibleUntil)
            return false;

        // 방어력만큼 피해가 줄지만 1보다 작아지지는 않는다.
        float defense = PlayerRewards.Get(PlayerRewards.ShieldPendant);
        damage = Mathf.Max(Mathf.Min(damage, MinDamage), damage - defense);

        HasBeenHurt = true;
        Current = Mathf.Max(0f, Current - damage);
        invincibleUntil = Time.time + invincibleTime;

        GameSoundPlayer.Play(hurtSound);
        PlayGroan();
        OnHurt?.Invoke();

        if (Current <= 0f)
        {
            IsDead = true;
            OnDied?.Invoke();
        }

        return true;
    }

    /// <summary>회복한다. 이미 가득 찼거나 죽었으면 false.</summary>
    public bool Heal(float amount)
    {
        if (IsDead || amount <= 0f || Current >= Max)
            return false;

        Current = Mathf.Min(Max, Current + amount);
        return true;
    }

    /// <summary>신음소리 4종 중 하나. 같은 소리를 연속으로 내지 않는다.</summary>
    private void PlayGroan()
    {
        int next = lastGroan < 0
            ? UnityEngine.Random.Range(0, GroanCount)
            : (lastGroan + UnityEngine.Random.Range(1, GroanCount)) % GroanCount;

        lastGroan = next;
        GameSoundPlayer.Play(GameSound.GroanA + next);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // 몬스터 공격과 먹기가 생기기 전에 확인하는 개발용 키. 정식 빌드에는 들어가지 않는다.
    private const float DebugAmount = 20f;

    private void Update()
    {
        if (Keyboard.current == null || UIFocus.BlocksInput)
            return;

        if (Keyboard.current.kKey.wasPressedThisFrame)
            TakeDamage(DebugAmount, GameSound.HurtScratch);
        else if (Keyboard.current.lKey.wasPressedThisFrame)
            Heal(DebugAmount);
    }
#endif
}
