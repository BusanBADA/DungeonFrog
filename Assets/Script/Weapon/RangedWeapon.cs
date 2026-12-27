using UnityEngine;

/// <summary>
/// 원거리 무기. 조준한 곳에 처음 닿는 적을 맞힌다. 기본 무기로는 쓰지 않으며,
/// 나중에 현자의 보상(뼈 소지팡이 등)으로 원거리 공격이 생기면 에셋을 만들어 PlayerCombat.Equip에 넘긴다.
/// </summary>
[CreateAssetMenu(menuName = "Gourmet in Toad/원거리 무기", fileName = "RangedWeapon")]
public class RangedWeapon : Weapon
{
    public override EnemyBase FindTarget(Ray aim)
    {
        return Physics.Raycast(aim, out RaycastHit hit, Range,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? GetEnemy(hit)
            : null;
    }
}
