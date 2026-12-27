using UnityEngine;

/// <summary>던전과 보관대에 2D 그림으로 보이는 재료와 향신료. 그림이 항상 플레이어를 향한다 (기획서 7.3).</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ItemPicture : MonoBehaviour
{
    /// <summary>향신료 주머니의 높이(m)</summary>
    public const float SpiceSize = 0.32f;

    private Camera view;

    /// <summary>그림을 만든다. position은 그림의 가운데, size는 높이(m)이다. 그림이 없는 아이템이면 null.</summary>
    public static ItemPicture Create(ItemType item, Transform parent, Vector3 position, float size)
    {
        Sprite sprite = AlbumData.FindIngredientIcon(item);

        if (sprite == null)
            return null;

        GameObject holder = new GameObject("ItemPicture", typeof(SpriteRenderer));
        holder.GetComponent<SpriteRenderer>().sprite = sprite;
        holder.transform.SetParent(parent, false);
        holder.transform.position = position;

        // 부모의 크기와 관계없이 항상 같은 크기로 보인다.
        float scale = size / sprite.bounds.size.y;
        Vector3 parentScale = parent != null ? parent.lossyScale : Vector3.one;
        holder.transform.localScale = new Vector3(scale / parentScale.x, scale / parentScale.y, scale / parentScale.z);

        return holder.AddComponent<ItemPicture>();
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
