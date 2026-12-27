using UnityEngine;

/// <summary>
/// 걷기와 공격 클립이 몸을 앞으로 옮기는 만큼 모델을 되돌려 제자리에서 움직이게 한다.
/// 이것이 없으면 보이는 몸이 맞는 판정(CapsuleCollider)보다 몇 미터 앞으로 나갔다가 되돌아온다.
/// 위아래 움직임은 그대로 둔다.
/// </summary>
public class EnemyInPlaceModel : MonoBehaviour
{
    [Tooltip("몸의 중심이 되는 뼈 (Hips)")]
    [SerializeField] private Transform hips;

    private Transform model;
    private Vector3 restHips;

    private void Awake()
    {
        model = GetComponentInChildren<Animator>().transform;
        restHips = transform.InverseTransformPoint(hips.position);
    }

    // 애니메이션이 뼈를 옮긴 뒤에 맞춘다.
    private void LateUpdate()
    {
        Vector3 moved = transform.InverseTransformPoint(hips.position) - restHips;
        moved.y = 0f;

        model.localPosition -= moved;
    }
}
