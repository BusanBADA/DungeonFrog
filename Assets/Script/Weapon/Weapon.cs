using UnityEngine;

/// <summary>
/// 무기 하나의 수치와 공격 방식. PlayerCombat.Equip으로 바꿔 끼운다.
/// 새 무기는 이 클래스를 상속하거나 MeleeWeapon, RangedWeapon 에셋을 하나 더 만들어 추가한다.
/// </summary>
public abstract class Weapon : ScriptableObject
{
    [SerializeField, Min(0f)] private float damage = 25f;
    [SerializeField, Min(0f)] private float range = 1.8f;
    [SerializeField, Min(0f)] private float cooldown = 0.6f;
    [SerializeField, Min(0f)] private float staminaCost = 5f;

    public float Damage => damage;
    public float Range => range;
    public float Cooldown => cooldown;
    public float StaminaCost => staminaCost;

    /// <summary>aim 방향으로 공격했을 때 맞는 적 한 마리. 없으면 null.</summary>
    public abstract EnemyBase FindTarget(Ray aim);

    protected static EnemyBase GetEnemy(RaycastHit hit)
    {
        return hit.collider.GetComponentInParent<EnemyBase>();
    }
}
