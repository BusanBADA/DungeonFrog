
using System;
using UnityEngine;

public abstract class EnemyBase : MonoBehaviour
{
    [Header("Enemy Stats")]
    [SerializeField] private float maxHealth = 100f;

    public float CurrentHealth { get; private set; }

    public float MaxHealth => maxHealth;

    public bool IsDead { get; private set; }

    public event Action<EnemyBase> OnDied;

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

        OnDied?.Invoke(this);

        Debug.Log($"[Enemy] {name} »ç¸Á");

        Destroy(gameObject);
    }
}
