using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 게임을 시작하거나 다음 스테이지로 갈 때의 로딩 화면 (기획서 1.6의 UI_LOADING).
/// LoadingScreen.Load(씬 이름)을 부르면 화면을 덮고, 맵과 플레이어가 준비된 뒤에 걷힌다.
/// 덮여 있는 동안 게임 시간과 조작이 멈춘다. 시간과 도움말은 LoadingSettings,
/// 다음 스테이지로 갈 때는 가마솥 대신 플레이어가 계단을 올라가는 장면을 보여 준다.
/// 모양은 Assets/Resources/Prefabs/UI/LoadingScreen 프리팹에서 바꾼다.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/UI/LoadingScreen";

    // 맵이 만들어진 뒤 처음 몇 프레임은 끊기므로 화면을 걷기 전에 지나가게 한다.
    private const int WarmUpFrames = 5;

    [SerializeField] private LoadingSettings settings;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private TMP_Text tipText;
    [SerializeField] private RectTransform barFill;

    [Header("움직임")]
    [SerializeField] private RectTransform pot;
    [Tooltip("가마솥이 흔들리는 각도")]
    [SerializeField, Min(0f)] private float potShakeAngle = 1.2f;
    [SerializeField] private Graphic[] steams;
    [Tooltip("김이 올라가는 높이")]
    [SerializeField, Min(0f)] private float steamHeight = 200f;
    [SerializeField, Min(0.1f)] private float steamTime = 2.4f;
    [SerializeField, Range(0f, 1f)] private float steamAlpha = 0.35f;

    [Header("계단 올라가기 (다음 스테이지로 갈 때)")]
    [Tooltip("평소에 보이는 가마솥 그림")]
    [SerializeField] private GameObject potArt;
    [SerializeField] private GameObject climbArt;
    [SerializeField] private Image climber;
    [Tooltip("계단 두 칸을 올라가는 그림들. 순서대로 반복한다.")]
    [SerializeField] private Sprite[] climbSprites;
    [Tooltip("올라가는 계단 수")]
    [SerializeField, Min(1)] private int stairCount = 11;
    [Tooltip("계단 한 칸의 너비와 높이. UI_LOADING_STAIRS 그림에 맞춘다.")]
    [SerializeField] private Vector2 stairSize = new Vector2(90f, 42f);

    private static LoadingScreen instance;

    private Vector2[] steamPositions;
    private float shownProgress;
    private bool isCovering;
    private bool isClimbing;
    private Vector2 climbStart;
    private int climbFrame;

    /// <summary>화면이 덮여 있는 동안 true. 걷히기 시작하면 false.</summary>
    public static bool IsLoading => instance != null && instance.isCovering;

    /// <summary>걷히는 동안까지 포함해 화면에 조금이라도 보이면 true.</summary>
    public static bool IsVisible => instance != null;

    /// <summary>
    /// 로딩 화면을 띄우고 씬을 연다. 이미 로딩 중이면 아무 일도 하지 않는다.
    /// climbStairs가 true면 플레이어가 위층으로 올라가는 장면을 보여 준다.
    /// </summary>
    public static void Load(string sceneName, bool climbStairs = false)
    {
        if (IsLoading)
            return;

        // 앞의 화면이 아직 걷히는 중이면 바로 치운다.
        if (instance != null)
            Destroy(instance.gameObject);

        LoadingScreen prefab = Resources.Load<LoadingScreen>(PrefabPath);

        if (prefab == null)
        {
            Debug.LogError($"[LoadingScreen] Resources/{PrefabPath} 가 없습니다.");
            SceneManager.LoadScene(sceneName);
            return;
        }

        instance = Instantiate(prefab);
        DontDestroyOnLoad(instance.gameObject);
        instance.isCovering = true;
        instance.isClimbing = climbStairs;
        instance.potArt.SetActive(!climbStairs);
        instance.climbArt.SetActive(climbStairs);
        instance.StartCoroutine(instance.LoadRoutine(sceneName));
    }

    private void Awake()
    {
        steamPositions = System.Array.ConvertAll(steams, steam => steam.rectTransform.anchoredPosition);
        climbStart = climber.rectTransform.anchoredPosition;
        group.alpha = 0f;
        SetBar(0f);
        Animate();
    }

    private void OnDestroy()
    {
        if (isCovering)
            Uncover();
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        stageText.text = $"스테이지 {SaveSystem.CurrentStage}";
        tipText.text = settings.PickTip();

        Cover();
        BackgroundSoundPlayer.FadeOut();

        // 덮이는 동안 Enter 키로 뒤의 버튼이 또 눌리지 않게 한다.
        if (EventSystem.current != null)
            EventSystem.current.enabled = false;

        yield return Fade(1f);

        float startTime = Time.realtimeSinceStartup;
        AsyncOperation loading = SceneManager.LoadSceneAsync(sceneName);

        while (loading != null && !loading.isDone)
        {
            UpdateBar(loading.progress * 0.8f, startTime);
            yield return null;
        }

        // 앞 씬의 창이 없어지면서 시간을 다시 흐르게 했을 수 있다.
        Cover();

        // 맵은 씬이 열린 다음 프레임부터 만들어지고, 플레이어가 맨 마지막에 놓인다.
        float waitUntil = Time.realtimeSinceStartup + settings.MaxWaitTime;

        while (FindFirstObjectByType<PlayerController>() == null)
        {
            if (Time.realtimeSinceStartup > waitUntil)
            {
                Debug.LogError("[LoadingScreen] 플레이어가 만들어지지 않아 기다리기를 그만둡니다.");
                break;
            }

            UpdateBar(0.8f, startTime);
            yield return null;
        }

        for (int i = 0; i < WarmUpFrames || shownProgress < 1f; i++)
        {
            UpdateBar(1f, startTime);
            yield return null;
        }

        Uncover();
        yield return Fade(0f);
        Destroy(gameObject);
    }

    private void Update()
    {
        Animate();
    }

    private void Cover()
    {
        Time.timeScale = 0f;
        UIFocus.Open(this);
        Cursor.visible = false;
    }

    private void Uncover()
    {
        isCovering = false;
        Time.timeScale = 1f;
        UIFocus.Close(this);
    }

    private IEnumerator Fade(float target)
    {
        while (group.alpha != target)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, target, SmoothDeltaTime / settings.FadeTime);
            yield return null;
        }
    }

    // 막대는 실제 진행과 최소 시간 중 느린 쪽을 따라가므로 준비가 끝나기 전에 다 차지 않는다.
    private void UpdateBar(float progress, float startTime)
    {
        float minTime = isClimbing ? settings.ClimbTime : settings.MinTime;
        float timeProgress = minTime > 0f ? (Time.realtimeSinceStartup - startTime) / minTime : 1f;

        // 맵을 만드느라 멈춘 뒤에 플레이어가 계단을 뛰어오르지 않게, 올라갈 때는 천천히 따라잡는다.
        float speed = isClimbing && minTime > 0f ? 1.3f / minTime : 2f;

        float target = Mathf.Clamp01(Mathf.Min(progress, timeProgress));
        SetBar(Mathf.MoveTowards(shownProgress, target, SmoothDeltaTime * speed));
    }

    private void SetBar(float progress)
    {
        shownProgress = progress;
        barFill.anchorMax = new Vector2(progress, 1f);

        if (isClimbing)
            Climb(progress);
    }

    // 디딘 발이 미끄러지지 않게 그림이 바뀔 때만 그만큼 옮긴다.
    private void Climb(float progress)
    {
        int framesPerStair = climbSprites.Length / 2;
        int lastFrame = stairCount * framesPerStair;
        int frame = Mathf.FloorToInt(progress * lastFrame);

        climber.sprite = climbSprites[frame % climbSprites.Length];
        climber.rectTransform.anchoredPosition = climbStart + stairSize * ((float)frame / framesPerStair);

        // 마지막 칸에서는 문의 빛 속으로 사라진다.
        climber.color = new Color(1f, 1f, 1f, Mathf.Clamp01((lastFrame - frame) / (float)framesPerStair));

        if (frame / framesPerStair != climbFrame / framesPerStair)
            GameSoundPlayer.Play(GameSound.Footstep);

        climbFrame = frame;
    }

    private void Animate()
    {
        float time = Time.unscaledTime;
        pot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 9f) * potShakeAngle);

        for (int i = 0; i < steams.Length; i++)
        {
            float t = Mathf.Repeat(time / steamTime + (float)i / steams.Length, 1f);

            RectTransform steam = steams[i].rectTransform;
            steam.anchoredPosition = steamPositions[i] +
                new Vector2(Mathf.Sin((t + i) * 5f) * 14f, t * steamHeight);
            steam.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.3f, t);

            Color color = steams[i].color;
            color.a = Mathf.Sin(t * Mathf.PI) * steamAlpha;
            steams[i].color = color;
        }
    }

    // 씬을 여느라 멈춘 시간만큼 움직임을 건너뛰지 않게 한다.
    private static float SmoothDeltaTime => Mathf.Min(Time.unscaledDeltaTime, 0.05f);
}
