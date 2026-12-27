using UnityEngine;

/// <summary>근접 무기. 정면의 적 한 마리만 때리며 벽 너머는 맞지 않는다.</summary>
[CreateAssetMenu(menuName = "Gourmet in Toad/근접 무기", fileName = "MeleeWeapon")]
public class MeleeWeapon : Weapon
{
    [Tooltip("조준이 살짝 빗나가도 맞는 정도")]
    [SerializeField, Min(0f)] private float hitRadius = 0.3f;

    public override EnemyBase FindTarget(Ray aim)
    {
        // 덮친 적의 몸 안에 있으면 광선이 그 적을 지나치므로 먼저 확인한다.
        foreach (Collider overlap in Physics.OverlapSphere(aim.origin, 0.05f,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            EnemyBase inside = overlap.GetComponentInParent<EnemyBase>();

            if (inside != null)
                return inside;
        }

        if (Physics.Raycast(aim, out RaycastHit hit, Range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            EnemyBase enemy = GetEnemy(hit);

            if (enemy != null)
                return enemy;
        }

        float distance = Range - hitRadius;

        if (distance <= 0f || !Physics.SphereCast(aim, hitRadius, out hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return null;

        EnemyBase nearby = GetEnemy(hit);

        if (nearby == null)
            return null;

        // 벽 모서리 너머로 맞지 않게 가려진 것이 없는지 확인한다.
        bool blocked = Physics.Linecast(aim.origin, hit.point, out RaycastHit wall,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && GetEnemy(wall) != nearby;

        return blocked ? null : nearby;
    }
}
