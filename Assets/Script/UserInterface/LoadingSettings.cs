using UnityEngine;

/// <summary>
/// 로딩 화면의 시간과 도움말. Assets/Resources/UI/LoadingSettings 에서 고친다.
/// 그림은 Assets/Sprites/UI의 UI_LOADING_* 파일을 같은 이름으로 덮어쓰면 바뀐다.
/// </summary>
public class LoadingSettings : ScriptableObject
{
    [Tooltip("준비가 빨리 끝나도 로딩 화면을 보여 주는 최소 시간(초). 준비가 더 오래 걸리면 끝날 때까지 기다린다.")]
    [SerializeField, Min(0f)] private float minTime = 2.5f;

    [Tooltip("다음 스테이지로 갈 때 플레이어가 계단을 다 올라가는 최소 시간(초)")]
    [SerializeField, Min(0f)] private float climbTime = 4f;

    [Tooltip("로딩 화면이 나타나고 사라지는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeTime = 0.4f;

    [Tooltip("맵을 만들지 못해 플레이어가 나오지 않을 때 화면을 걷기까지 기다리는 시간(초)")]
    [SerializeField, Min(1f)] private float maxWaitTime = 15f;

    [Tooltip("아래쪽에 하나씩 무작위로 나오는 도움말")]
    [SerializeField, TextArea] private string[] tips;

    private int lastTip = -1;

    public float MinTime => minTime;
    public float ClimbTime => climbTime;
    public float FadeTime => fadeTime;
    public float MaxWaitTime => maxWaitTime;

    /// <summary>바로 앞에 나온 것과 다른 도움말</summary>
    public string PickTip()
    {
        if (tips == null || tips.Length == 0)
            return "";

        int index = Random.Range(0, tips.Length);

        if (index == lastTip)
            index = (index + 1) % tips.Length;

        lastTip = index;
        return tips[index];
    }
}
