using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 씬에 배치된 Canvas의 조준점 주변 원형 채집 게이지.
/// </summary>
public class GatherProgressUI : MonoBehaviour
{
    [Header("UI References")]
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

    private void Awake()
    {
        instance = this;

        if (content != null)
            content.SetActive(false);

        if (fill != null)
            fill.fillAmount = 0f;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public static void Show(float progress)
    {
        if (instance == null)
        {
            Debug.LogError("[GatherProgressUI] 씬에서 GatherProgressUI를 찾을 수 없습니다.");
            return;
        }

        if (instance.content == null || instance.fill == null)
        {
            Debug.LogError("[GatherProgressUI] Content 또는 Fill이 연결되지 않았습니다.");
            return;
        }

        instance.fill.fillAmount = Mathf.Clamp01(progress);
        instance.content.SetActive(true);
    }

    public static void Hide()
    {
        if (instance == null)
            return;

        if (instance.content != null)
            instance.content.SetActive(false);

        if (instance.fill != null)
            instance.fill.fillAmount = 0f;
    }
}
