using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 조준점 둘레에 차오르는 원형 진행 바 (기획서 2.2의 UI_GATHER_PROGRESS).
/// 모양과 크기는 Assets/Resources/Prefabs/UI/GatherProgressUI 프리팹에서 바꾼다.
/// </summary>
public class GatherProgressUI : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/UI/GatherProgressUI";

    [SerializeField] private GameObject content;
    [Tooltip("시계 방향으로 채워지는 원")]
    [SerializeField] private Image fill;

    private static GatherProgressUI instance;

    /// <summary>progress는 0에서 1까지.</summary>
    public static void Show(float progress)
    {
        if (instance == null && !Create())
            return;

        instance.fill.fillAmount = progress;
        instance.content.SetActive(true);
    }

    public static void Hide()
    {
        if (instance != null)
            instance.content.SetActive(false);
    }

    private static bool Create()
    {
        GatherProgressUI prefab = Resources.Load<GatherProgressUI>(PrefabPath);

        if (prefab == null)
        {
            Debug.LogError($"[GatherProgressUI] Resources/{PrefabPath} 가 없습니다.");
            return false;
        }

        instance = Instantiate(prefab);
        return true;
    }
}
