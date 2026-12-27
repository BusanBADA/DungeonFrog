using UnityEngine;

/// <summary>
/// 원거리 무기. 조준한 곳에 처음 닿는 적을 맞힌다. 현자의 보상인 뼈 소지팡이(Resources/Weapons/BoneStaff)가 쓴다.
/// </summary>
[CreateAssetMenu(menuName = "Gourmet in Toad/원거리 무기", fileName = "RangedWeapon")]
public class RangedWeapon : Weapon
{
    [Header("날아가는 구슬")]
    [Tooltip("1초에 날아가는 거리(m)")]
    [SerializeField, Min(0.1f)] private float projectileSpeed = 20f;
    [Tooltip("조준이 살짝 빗나가도 맞는 정도(m)")]
    [SerializeField, Min(0.01f)] private float projectileRadius = 0.2f;

    public float ProjectileSpeed => projectileSpeed;
    public float ProjectileRadius => projectileRadius;

    public override EnemyBase FindTarget(Ray aim)
    {
        return Physics.Raycast(aim, out RaycastHit hit, Range,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? GetEnemy(hit)
            : null;
    }
}
