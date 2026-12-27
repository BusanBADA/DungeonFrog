using UnityEngine;

/// <summary>
/// 던전 제한시간과 경고. Assets/Resources/UI/StageTimerSettings 에서 고친다 (기획서 2.4).
/// 글자 크기와 위치는 Assets/Resources/Prefabs/UI/StageTimerUI 프리팹에서 바꾼다.
/// </summary>
public class StageTimerSettings : ScriptableObject
{
    [Tooltip("스테이지 1부터 차례로 적은 제한시간(초)")]
    [SerializeField] private float[] stageSeconds = { 600f, 540f, 480f };
    [Tooltip("남은 시간이 여기에 닿을 때마다 경고음이 한 번 난다(초)")]
    [SerializeField] private float[] warningSeconds = { 60f, 10f };

    [Header("글자색")]
    [SerializeField] private Color normalColor = Color.white;
    [Tooltip("첫 경고음이 난 뒤의 색")]
    [SerializeField] private Color warningColor = new Color32(0xFF, 0x5A, 0x4A, 0xFF);

    public float GetLimit(int stage) => stageSeconds[Mathf.Clamp(stage, 1, stageSeconds.Length) - 1];

    public Color GetColor(float remaining) => remaining <= Mathf.Max(warningSeconds) ? warningColor : normalColor;

    /// <summary>남은 시간이 before에서 after로 줄면서 경고할 때를 지났는지.</summary>
    public bool CrossesWarning(float before, float after)
    {
        foreach (float seconds in warningSeconds)
        {
            if (before > seconds && after <= seconds)
                return true;
        }

        return false;
    }
}
