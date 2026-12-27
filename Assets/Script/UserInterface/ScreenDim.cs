using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 가운데에 크게 띄우는 창의 뒤를 어둡게 한다. 창이 켜지면 함께 나타나고 꺼지면 함께 사라진다.
/// 새 창에는 ScreenDim.AddTo(창)을 한 번만 부르면 된다. 창의 부모는 화면 전체 크기여야 한다.
/// 어둡기와 나타나는 시간은 Assets/Resources/UI/UISprites 에서 고친다. 설정과 도감도 같은 색을 쓴다.
/// </summary>
public class ScreenDim : MonoBehaviour
{
    private Image image;
    private Color color;
    private float fadeTime;
    private float elapsed;

    public static void AddTo(GameObject panel)
    {
        UISprites settings = UISprites.Load();

        if (settings == null || panel.GetComponent<ScreenDim>() != null)
            return;

        ScreenDim dim = panel.AddComponent<ScreenDim>();
        dim.color = settings.screenDim;
        dim.fadeTime = settings.screenDimTime;
        dim.CreateImage();
    }

    // 창 바로 뒤에 놓는다. 클릭은 받지 않으므로 다른 버튼을 막지 않는다.
    private void CreateImage()
    {
        image = new GameObject("ScreenDim", typeof(RectTransform)).AddComponent<Image>();
        image.gameObject.layer = gameObject.layer;
        image.raycastTarget = false;

        RectTransform rect = image.rectTransform;
        rect.SetParent(transform.parent, false);
        rect.SetSiblingIndex(transform.GetSiblingIndex());
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;

        Show(isActiveAndEnabled);
    }

    private void OnEnable()
    {
        Show(true);
    }

    private void OnDisable()
    {
        Show(false);
    }

    private void OnDestroy()
    {
        if (image != null)
            Destroy(image.gameObject);
    }

    private void Update()
    {
        if (elapsed < fadeTime)
            SetElapsed(elapsed + Time.unscaledDeltaTime);
    }

    private void Show(bool show)
    {
        if (image == null)
            return;

        image.enabled = show;
        SetElapsed(0f);
    }

    private void SetElapsed(float time)
    {
        elapsed = time;
        float progress = fadeTime > 0f ? Mathf.Clamp01(elapsed / fadeTime) : 1f;
        image.color = new Color(color.r, color.g, color.b, color.a * progress);
    }
}
