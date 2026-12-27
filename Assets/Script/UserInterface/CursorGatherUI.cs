
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 중앙 조준점에 채집 진행도를 표시한다.
/// CursorGatherUI 오브젝트는 항상 활성화하고 ProgressRoot만 숨긴다.
/// </summary>
public class CursorGatherUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private RectTransform progressRoot;
    [SerializeField] private Image progressFill;

    private void Awake()
    {
        if (progressRoot == null)
            progressRoot = transform as RectTransform;

        if (progressFill == null)
            Debug.LogError("[CursorGatherUI] ProgressFill이 연결되지 않았습니다.", this);

        Hide();
    }

    public void Show(float progress)
    {
        if (progressRoot == null || progressFill == null)
            return;

        if (!progressRoot.gameObject.activeSelf)
            progressRoot.gameObject.SetActive(true);

        progressFill.fillAmount = Mathf.Clamp01(progress);
    }

    public void Hide()
    {
        if (progressFill != null)
            progressFill.fillAmount = 0f;

        if (progressRoot != null)
            progressRoot.gameObject.SetActive(false);
    }
}
