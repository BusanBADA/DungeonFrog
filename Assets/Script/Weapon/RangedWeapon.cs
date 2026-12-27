using UnityEngine;

/// <summary>
/// 원거리 무기. 조준한 곳에 처음 닿는 적을 맞힌다. 현자의 보상인 뼈 소지팡이(Resources/Weapons/BoneStaff)가 쓴다.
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
