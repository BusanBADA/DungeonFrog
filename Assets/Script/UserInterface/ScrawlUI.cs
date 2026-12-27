using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 벽의 낙서를 크게 보여 주는 창. 닫기 버튼이나 Esc로 닫는다.
/// 위치와 크기는 Assets/Resources/Prefabs/UI/ScrawlUI 에서 고친다.
/// </summary>
public class ScrawlUI : MenuWindow
{
    private const string PrefabPath = "Prefabs/UI/ScrawlUI";

    [SerializeField] private RawImage image;
    [SerializeField] private AspectRatioFitter fitter;

    private static ScrawlUI instance;

    /// <summary>창은 처음 열 때 만들어지므로 씬에 직접 넣지 않는다.</summary>
    public static void Show(Texture picture)
    {
        if (instance == null)
        {
            ScrawlUI prefab = Resources.Load<ScrawlUI>(PrefabPath);

            if (prefab == null)
            {
                Debug.LogError($"[ScrawlUI] Resources/{PrefabPath} 가 없습니다.");
                return;
            }

            instance = Instantiate(prefab);
        }

        instance.image.texture = picture;
        instance.fitter.aspectRatio = (float)picture.width / picture.height;
        instance.Open();
    }
}
