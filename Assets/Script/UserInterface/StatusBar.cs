using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 막대 하나(HP 또는 스태미나). 테두리 그림 위에 채움 그림을 겹치고, 채움 그림을 오른쪽부터 잘라 줄인다.
/// 그림은 Assets/Sprites/UI의 UI_BAR_* 파일을 같은 이름으로 바꾸면 적용된다.
/// </summary>
public class StatusBar : MonoBehaviour
{
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text valueText;
    [Tooltip("채움 그림의 왼쪽과 오른쪽에 비워 둔 여백. 그림 전체 너비에 대한 비율")]
    [SerializeField, Range(0f, 0.4f)] private float sidePadding = 0.0125f;

    private int shownValue = -1;
    private int shownMax = -1;

    public void Show(float current, float max)
    {
        float ratio = Mathf.Clamp01(current / max);
        fill.fillAmount = ratio <= 0f ? 0f : Mathf.Lerp(sidePadding, 1f - sidePadding, ratio);

        // 조금이라도 남아 있으면 0으로 보이지 않게 올림한다.
        int value = Mathf.CeilToInt(current);
        int maxValue = Mathf.CeilToInt(max);

        if (value == shownValue && maxValue == shownMax)
            return;

        shownValue = value;
        shownMax = maxValue;
        valueText.text = $"{value}/{maxValue}";
    }
}
