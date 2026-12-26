using UnityEngine;

public class RoomBounds : MonoBehaviour
{
    [Header("Bounds Settings")]
    [SerializeField] private bool includeInactive = true;

    [Header("Collision Bounds Inset")]
    [Tooltip("충돌 판정용 Bounds에서 각 축의 전체 크기를 얼마나 줄일지")]
    [SerializeField] private Vector3 boundsInset = new Vector3(1f, 0f, 1f);

    public Bounds GetWorldBounds()
    {
        Renderer[] renderers =
            GetComponentsInChildren<Renderer>(includeInactive);

        if (renderers.Length == 0)
        {
            Debug.LogWarning(
                $"[RoomBounds] {name}: Renderer를 찾을 수 없습니다."
            );

            return new Bounds(transform.position, Vector3.zero);
        }

        Bounds bounds = renderers[0].bounds;

        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        Vector3 adjustedSize = bounds.size - boundsInset;

        adjustedSize.x = Mathf.Max(0.1f, adjustedSize.x);
        adjustedSize.y = Mathf.Max(0.1f, adjustedSize.y);
        adjustedSize.z = Mathf.Max(0.1f, adjustedSize.z);

        bounds.size = adjustedSize;

        return bounds;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Bounds bounds = GetWorldBounds();

        Gizmos.DrawWireCube(
            bounds.center,
            bounds.size
        );
    }
}