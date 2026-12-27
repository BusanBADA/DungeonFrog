using UnityEngine;

/// <summary>
/// 안전 구역과 던전에 들어갈 때 뜨는 문구와 시간. Assets/Resources/UI/AreaTitleSettings 에서 고친다.
/// 글자 크기와 위치는 Assets/Resources/Prefabs/UI/AreaTitleUI 프리팹에서 바꾼다.
/// </summary>
public class AreaTitleSettings : ScriptableObject
{
    [Header("문구")]
    [SerializeField] private string safeText = "안전 지역: 현자의 방";
    [SerializeField] private Color safeColor = new Color32(0xF2, 0xD3, 0x9B, 0xFF);
    [SerializeField] private string dungeonText = "위험 지역: 던전 입장";
    [SerializeField] private Color dungeonColor = new Color32(0xE1, 0x6A, 0x35, 0xFF);
    [Tooltip("스테이지가 시작될 때 지역 문구 위에 함께 뜬다. {0}은 스테이지 번호")]
    [SerializeField] private string stageText = "스테이지 {0}";
    [SerializeField] private Color stageColor = Color.white;

    [Header("시간(초)")]
    [Tooltip("서서히 나타나는 시간")]
    [SerializeField, Min(0.01f)] private float fadeInTime = 0.3f;
    [Tooltip("다 나타난 뒤 그대로 보이는 시간")]
    [SerializeField, Min(0f)] private float holdTime = 1.5f;
    [Tooltip("서서히 사라지는 시간")]
    [SerializeField, Min(0.01f)] private float fadeOutTime = 1f;

    public float TotalTime => fadeInTime + holdTime + fadeOutTime;

    public Color StageColor => stageColor;

    public string GetStageText(int stage) => string.Format(stageText, stage);

    public string GetText(bool isSafe) => isSafe ? safeText : dungeonText;

    public Color GetColor(bool isSafe) => isSafe ? safeColor : dungeonColor;

    /// <summary>문구가 뜬 지 elapsed초가 지났을 때의 투명도. 0이면 보이지 않는다.</summary>
    public float GetAlpha(float elapsed)
    {
        return Mathf.Clamp01(Mathf.Min(elapsed / fadeInTime, (TotalTime - elapsed) / fadeOutTime));
    }
}
