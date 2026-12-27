
using System;
using UnityEngine;

public abstract class EnemyBase : MonoBehaviour
{
    [Header("Enemy Stats")]
    [SerializeField] private float maxHealth = 50f;

    public float CurrentHealth { get; private set; }

    public float MaxHealth => maxHealth;

    public bool IsDead { get; private set; }

    public event Action<EnemyBase> OnDied;

    /// <summary>체력 막대 위에 보이는 이름. 몬스터 종류마다 정한다.</summary>
    public virtual string DisplayName => name;

    /// <summary>죽을 때 나는 소리. 몬스터 종류마다 정한다.</summary>
    protected virtual GameSound DeathSound => GameSound.None;

    protected virtual void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public virtual void TakeDamage(float damage)
    {
        if (IsDead || damage <= 0f)
            return;

        CurrentHealth -= damage;

        Debug.Log(
            $"[{name}] Damage: {damage}, " +
            $"HP: {CurrentHealth}/{maxHealth}"
        );

        if (CurrentHealth <= 0f)
        {
            Die();
        }
    }

    protected virtual void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        GameSoundPlayer.PlayAt(DeathSound, transform.position);

        OnDied?.Invoke(this);

        Debug.Log($"[Enemy] {name} 사망");

        Destroy(gameObject);
    }
}
