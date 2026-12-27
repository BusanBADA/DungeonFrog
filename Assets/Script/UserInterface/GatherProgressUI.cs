using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 조준점 아래에서 왼쪽부터 차오르는 채집 막대 (기획서 2.2의 UI_GATHER_PROGRESS). 재료를 먹을 때도 글자만 바꿔 쓴다.
/// 모양과 크기는 Assets/Resources/Prefabs/UI/GatherProgressUI 프리팹에서 바꾼다.
/// </summary>
public class GatherProgressUI : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/UI/GatherProgressUI";

    [SerializeField] private GameObject content;
    [Tooltip("왼쪽부터 채워지는 막대")]
    [SerializeField] private Image fill;
    [Tooltip("채움 그림의 양 끝이 테두리에 가려지는 길이. 그림 전체 너비에 대한 비율")]
    [SerializeField, Range(0f, 0.4f)] private float sidePadding;

    [Tooltip("\"채집중...\" 글자 그림")]
    [SerializeField] private Image gatherLabel;
    [Tooltip("채집이 아닐 때 그림 대신 쓰는 글자의 글꼴")]
    [SerializeField] private TMP_FontAsset font;

    private static GatherProgressUI instance;

    private TMP_Text otherLabel;

    /// <summary>progress는 0에서 1까지. label을 넘기면 "채집중..." 그림 대신 그 글자를 보여 준다.</summary>
    public static void Show(float progress, string label = null)
    {
        if (instance == null && !Create())
            return;

        instance.fill.fillAmount = Mathf.Lerp(instance.sidePadding, 1f - instance.sidePadding, progress);
        instance.SetLabel(label);
        instance.content.SetActive(true);
    }

    public static void Hide()
    {
        if (instance != null)
            instance.content.SetActive(false);
    }

    private void SetLabel(string label)
    {
        bool isGathering = string.IsNullOrEmpty(label);
        gatherLabel.enabled = isGathering;

        if (otherLabel == null)
        {
            if (isGathering)
                return;

            otherLabel = new GameObject("OtherLabel", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            otherLabel.rectTransform.SetParent(gatherLabel.transform.parent, false);
            otherLabel.rectTransform.anchoredPosition = gatherLabel.rectTransform.anchoredPosition;
            otherLabel.rectTransform.sizeDelta = new Vector2(400f, 40f);
            otherLabel.font = font;
            otherLabel.fontSize = 30f;
            otherLabel.alignment = TextAlignmentOptions.Center;
            otherLabel.raycastTarget = false;
        }

        otherLabel.enabled = !isGathering;
        otherLabel.text = label;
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
