using UnityEngine;

/// <summary>던전과 보관대에 보이는 향신료 주머니. 등급별 2D 그림이 항상 플레이어를 향한다 (기획서 7.3).</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpicePouch : MonoBehaviour
{
    /// <summary>주머니의 높이(m)</summary>
    public const float Size = 0.32f;

    private Camera view;

    /// <summary>향신료 주머니를 만든다. position은 주머니의 가운데이다.</summary>
    public static SpicePouch Create(ItemType spice, Transform parent, Vector3 position)
    {
        GameObject holder = new GameObject("SpicePouch", typeof(SpriteRenderer));
        SpicePouch pouch = holder.AddComponent<SpicePouch>();
        holder.transform.SetParent(parent, false);
        holder.transform.position = position;
        pouch.Show(spice);
        return pouch;
    }

    public void Show(ItemType spice)
    {
        Sprite sprite = AlbumData.FindIngredientIcon(spice);
        GetComponent<SpriteRenderer>().sprite = sprite;

        // 부모의 크기와 관계없이 항상 같은 크기로 보인다.
        float scale = sprite != null ? Size / sprite.bounds.size.y : 1f;
        Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(scale / parentScale.x, scale / parentScale.y, scale / parentScale.z);
    }

    private void LateUpdate()
    {
        if (view == null || !view.isActiveAndEnabled)
            view = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();

        if (view == null)
            return;

        Vector3 away = transform.position - view.transform.position;
        away.y = 0f;

        if (away.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(away);
    }
}
