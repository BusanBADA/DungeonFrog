using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// "다음 스테이지로"를 누르면 나오는 2D 애니메이션 (기획서 1.6의 12).
/// 현자가 밥을 먹고 만족한 뒤 옆으로 드러누워 자고, 몸에 가려져 있던 위층 계단이 드러난다.
/// 끝나면 LoadingScreen이 이어서 플레이어가 그 계단을 올라가는 장면을 보여 준다.
/// 마지막 스테이지 뒤에는 계단 대신 빛이 새어 나오는 문이 드러나고, EndingCutscene이 이어진다.
/// 그림은 Assets/Sprites/UI의 UI_NEXT_* 파일을 같은 이름과 크기로 덮어쓰면 바뀌고,
/// 시간은 Assets/Resources/Prefabs/UI/NextStageCutscene 프리팹에서 바꾼다.
/// 게임 시간이 멈춰 있어도 진행된다.
/// </summary>
public class NextStageCutscene : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/UI/NextStageCutscene";

    [SerializeField] private CanvasGroup group;
    [Tooltip("배경과 현자를 담은 1920×1080 화면. 끝날 때 계단 쪽으로 커진다.")]
    [SerializeField] private RectTransform stage;
    [SerializeField] private Image sage;

    [Header("현자 그림 (모두 화면 전체 크기 1920×1080)")]
    [SerializeField] private Sprite biteSprite;
    [Tooltip("씹는 동안 번갈아 나오는 그림")]
    [SerializeField] private Sprite[] chewSprites;
    [SerializeField] private Sprite happySprite;
    [SerializeField] private Sprite sleepySprite;
    [SerializeField] private Sprite sleepSprite;

    [Header("마지막 스테이지 뒤 (엔딩)")]
    [Tooltip("계단 대신 빛나는 문이 있는 배경")]
    [SerializeField] private Sprite endingBackground;
    [Tooltip("문에서 새어 나오는 빛. 현자가 드러누우면 나타난다.")]
    [SerializeField] private Image endingRays;

    [Header("현자의 위치 (1920×1080 화면에서 왼쪽 아래가 0, 0)")]
    [Tooltip("앉아 있을 때 바닥에 닿는 가운데")]
    [SerializeField] private Vector2 sitPoint = new Vector2(700f, 95f);
    [Tooltip("넘어질 때 축이 되는 바닥의 점")]
    [SerializeField] private Vector2 fallPoint = new Vector2(1030f, 95f);
    [Tooltip("누웠을 때 바닥에 닿는 가운데")]
    [SerializeField] private Vector2 sleepPoint = new Vector2(1380f, 95f);

    [Header("효과")]
    [SerializeField] private Image[] zzz;
    [SerializeField] private Image[] dusts;
    [SerializeField] private Vector2 zzzMove = new Vector2(150f, 260f);
    [SerializeField, Min(0.1f)] private float zzzTime = 2.4f;

    [Header("시간 (초)")]
    [SerializeField, Min(0.01f)] private float fadeTime = 0.35f;
    [SerializeField, Min(0f)] private float biteTime = 0.55f;
    [Tooltip("씹는 순간들. 쩝쩝 소리에 맞춘다.")]
    [SerializeField] private float[] chewTimes = { 0.05f, 0.45f, 0.86f, 1.26f, 1.67f, 2.07f, 2.6f };
    [Tooltip("몇 번째로 씹을 때 한 숟가락을 더 먹는지 (0부터). 음수면 한 숟가락만 먹는다.")]
    [SerializeField] private int secondBite = 3;
    [SerializeField, Min(0f)] private float eatTime = 3f;
    [SerializeField, Min(0f)] private float happyTime = 1.3f;
    [SerializeField, Min(0f)] private float sleepyTime = 1.1f;
    [SerializeField, Min(0.01f)] private float fallTime = 0.55f;
    [Tooltip("드러누운 뒤 계단을 보여 주는 시간")]
    [SerializeField, Min(0f)] private float sleepTime = 2.2f;
    [SerializeField, Min(0.01f)] private float zoomTime = 1f;

    [Header("움직임")]
    [SerializeField, Range(0f, 0.3f)] private float chewSquash = 0.035f;
    [SerializeField, Range(0f, 90f)] private float fallAngle = 62f;
    [SerializeField, Range(0f, 0.3f)] private float landSquash = 0.14f;
    [SerializeField, Range(0f, 0.1f)] private float breath = 0.018f;
    [SerializeField, Min(1f)] private float zoomScale = 2.1f;
    [Tooltip("다가갈 계단의 위치 (1920×1080 화면에서 왼쪽 아래가 0, 0)")]
    [SerializeField] private Vector2 stairsPoint = new Vector2(700f, 400f);

    [Header("건너뛰기")]
    [Tooltip("버튼을 누른 클릭으로 바로 넘어가지 않게 처음에 막는 시간(초)")]
    [SerializeField, Min(0f)] private float skipDelay = 0.6f;

    private static NextStageCutscene instance;

    private Action finished;
    private Vector2[] zzzPositions;
    private Vector2[] dustPositions;
    private float sleepStartTime = -1f;
    private float startTime;
    private bool isEnding;
    private bool isSkipping;

    /// <summary>
    /// 애니메이션을 보여 주고, 끝나거나 건너뛰면 onFinished를 한 번 부른다.
    /// 화면은 씬이 바뀔 때 함께 없어진다. 이미 나오는 중이면 아무 일도 하지 않는다.
    /// isEnding이면 빛나는 문이 드러나고, 건너뛰어도 현자가 잠든 모습까지 간 뒤에 끝난다.
    /// </summary>
    public static void Play(Action onFinished, bool isEnding = false)
    {
        if (instance != null)
            return;

        NextStageCutscene prefab = Resources.Load<NextStageCutscene>(PrefabPath);

        if (prefab == null)
        {
            Debug.LogError($"[NextStageCutscene] Resources/{PrefabPath} 가 없습니다.");
            onFinished();
            return;
        }

        instance = Instantiate(prefab);
        instance.finished = onFinished;
        instance.isEnding = isEnding;

        if (isEnding)
            instance.stage.GetComponent<Image>().sprite = instance.endingBackground;

        instance.StartCoroutine(instance.PlayRoutine());
    }

    private void Awake()
    {
        startTime = Time.unscaledTime;
        group.alpha = 0f;
        zzzPositions = Array.ConvertAll(zzz, image => image.rectTransform.anchoredPosition);
        dustPositions = Array.ConvertAll(dusts, image => image.rectTransform.anchoredPosition);
        SetAlpha(zzz, 0f);
        SetAlpha(dusts, 0f);
        SetAlpha(endingRays, 0f);
        Show(biteSprite, sitPoint);
        Cursor.visible = false;
    }

    private void Update()
    {
        Breathe();

        if (finished != null && Time.unscaledTime - startTime > skipDelay && WasSkipPressed())
        {
            if (isEnding)
                isSkipping = true;
            else
                Finish();
        }
    }

    private IEnumerator PlayRoutine()
    {
        yield return Animate(fadeTime, t => group.alpha = t);

        yield return Animate(biteTime, t => Squash(-Mathf.Sin(t * Mathf.PI) * chewSquash));
        yield return Chew();

        Show(happySprite, sitPoint);

        if (!isSkipping)
            GameSoundPlayer.Play(GameSound.SageDelight);

        yield return Animate(happyTime, t => Squash(Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * 0.05f));

        // 꾸벅꾸벅 졸다가 점점 크게 기울어 넘어진다.
        Show(sleepySprite, sitPoint);
        yield return Animate(sleepyTime, t => Tilt(Mathf.Sin(t * Mathf.PI * 3f) * 3.5f * t));

        Show(sleepySprite, fallPoint);
        yield return Animate(fallTime, t => Tilt(t * t * fallAngle));

        Show(sleepSprite, sleepPoint);
        GameSoundPlayer.Play(GameSound.Land, 0.6f);
        GameSoundPlayer.Play(GameSound.StageStairs);
        yield return Animate(0.45f, Land);

        SetAlpha(dusts, 0f);
        sleepStartTime = Time.unscaledTime;
        GameSoundPlayer.Play(GameSound.SageSnore);
        yield return Animate(sleepTime, null);

        // 잠든 화면을 그대로 남겨 두고, 그 위에서 엔딩이 이어진다.
        if (isEnding)
        {
            Finish();
            yield break;
        }

        // 다 다가가기 전에 로딩 화면이 덮기 시작해 그대로 이어진다.
        Vector2 center = stage.rect.size * 0.5f;
        bool isLoading = false;

        yield return Animate(zoomTime, t =>
        {
            float scale = Mathf.Lerp(1f, zoomScale, t * t * (3f - 2f * t));
            stage.localScale = new Vector3(scale, scale, 1f);
            stage.anchoredPosition = (center - stairsPoint) * (scale - 1f);

            if (!isLoading && t > 0.6f)
            {
                isLoading = true;
                Finish();
            }
        });

        Finish();
    }

    private void Finish()
    {
        Action action = finished;
        finished = null;
        action?.Invoke();
    }

    private IEnumerator Chew()
    {
        GameSoundPlayer.Play(GameSound.SageMunch);
        int shown = -1;

        yield return Animate(eatTime, t =>
        {
            float time = t * eatTime;
            int chew = -1;

            while (chew + 1 < chewTimes.Length && chewTimes[chew + 1] <= time)
                chew++;

            if (chew < 0)
                return;

            if (chew != shown)
            {
                shown = chew;
                Show(chew == secondBite ? biteSprite : chewSprites[chew % chewSprites.Length], sitPoint);
            }

            float passed = Mathf.Clamp01((time - chewTimes[chew]) / 0.3f);
            Squash(Mathf.Sin(passed * Mathf.PI) * chewSquash);
        });
    }

    // 바닥에 떨어지며 눌렸다가 돌아오고, 양옆으로 먼지가 퍼진다.
    private void Land(float t)
    {
        Squash(Mathf.Cos(t * Mathf.PI * 2.5f) * (1f - t) * landSquash);
        stage.anchoredPosition = t < 1f ? Random.insideUnitCircle * (14f * (1f - t)) : Vector2.zero;

        if (isEnding)
            SetAlpha(endingRays, t);

        for (int i = 0; i < dusts.Length; i++)
        {
            float side = dustPositions[i].x < sleepPoint.x ? -1f : 1f;
            RectTransform dust = dusts[i].rectTransform;
            dust.anchoredPosition = dustPositions[i] + new Vector2(side * 170f, 50f) * Mathf.Sqrt(t);
            dust.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.7f, t);
            SetAlpha(dusts[i], (1f - t) * 0.6f);
        }
    }

    private void Breathe()
    {
        if (sleepStartTime < 0f)
            return;

        float time = Time.unscaledTime - sleepStartTime;
        Squash(-Mathf.Sin(time * 2.6f) * breath);

        for (int i = 0; i < zzz.Length; i++)
        {
            float t = time / zzzTime - (float)i / zzz.Length;

            if (t < 0f)
                continue;

            t = Mathf.Repeat(t, 1f);
            RectTransform letter = zzz[i].rectTransform;
            letter.anchoredPosition = zzzPositions[i] +
                new Vector2(zzzMove.x * t + Mathf.Sin(t * 9f) * 16f, zzzMove.y * t);
            letter.localScale = Vector3.one * Mathf.Lerp(0.35f, 1.1f, t);
            SetAlpha(zzz[i], Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 1.6f));
        }
    }

    /// <summary>그림을 바꾸고, 눌리고 기울어지는 기준점을 화면의 point로 옮긴다. 그림의 자리는 그대로다.</summary>
    private void Show(Sprite sprite, Vector2 point)
    {
        RectTransform rect = sage.rectTransform;
        sage.sprite = sprite;
        rect.pivot = new Vector2(point.x / rect.rect.width, point.y / rect.rect.height);
        rect.anchoredPosition = point;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private void Squash(float amount)
    {
        sage.rectTransform.localScale = new Vector3(1f + amount, 1f - amount, 1f);
    }

    private void Tilt(float angle)
    {
        sage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }

    private static void SetAlpha(Image[] images, float alpha)
    {
        foreach (Image image in images)
            SetAlpha(image, alpha);
    }

    private static void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    private static bool WasSkipPressed()
    {
        Keyboard keyboard = Keyboard.current;

        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame ||
            keyboard != null && (keyboard.spaceKey.wasPressedThisFrame ||
                keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame);
    }

    // step에는 0에서 1까지 진행 정도를 넘긴다. 화면이 멈칫해도 건너뛰지 않는다.
    private IEnumerator Animate(float length, Action<float> step)
    {
        for (float time = 0f; time < length && !isSkipping; time += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            step?.Invoke(time / length);
            yield return null;
        }

        step?.Invoke(1f);
    }
}
