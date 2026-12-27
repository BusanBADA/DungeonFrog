using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 스테이지 3을 통과한 뒤의 엔딩. NextStageCutscene에서 현자가 잠든 화면 위에 이어서 나온다.
/// 급히 나가려는 플레이어를 현자가 혀로 붙잡고, 두루마리를 토해 낸 뒤 내려놓는다.
/// 플레이어가 밖으로 나와 두루마리를 펼치면 엔딩 이름이 날아오고, E키를 누르면 크레딧으로 넘어간다.
/// 문구, 시간, 위치는 Assets/Resources/Prefabs/UI/EndingCutscene 프리팹에서 바꾸고,
/// 그림은 Assets/Sprites/UI의 UI_END_* 파일을 같은 이름과 크기로 덮어쓰면 바뀐다.
/// 위치는 모두 1920×1080 화면에서 왼쪽 아래가 (0, 0)이다. 게임 시간이 멈춰 있어도 진행된다.
/// </summary>
public class EndingCutscene : MonoBehaviour
{
    [Serializable]
    private struct Ending
    {
        [TextArea] public string scrollText;
        public string title;
        public GameSound jingle;
        [Tooltip("프로필에 남기는 엔딩 기록 (기획서 6.1)")]
        public string recordKey;
    }

    private const string PrefabPath = "Prefabs/UI/EndingCutscene";

    [Header("엔딩 문구")]
    [SerializeField] private Ending normalEnding;
    [Tooltip("스테이지 1~3을 모두 감점 없이 통과했을 때")]
    [SerializeField] private Ending perfectEnding;
    [SerializeField, TextArea] private string[] sageLines;

    [Header("현자의 방")]
    [SerializeField] private RectTransform room;
    [Tooltip("배경, 빛, 현자. 현자가 깨기 전에는 뒤의 NextStageCutscene이 보이도록 숨긴다.")]
    [SerializeField] private GameObject roomArt;
    [SerializeField] private Image sage;
    [SerializeField] private Image player;
    [SerializeField] private Image tongue;
    [SerializeField] private Image tongueWrap;
    [SerializeField] private Image scroll;
    [SerializeField] private Image[] slimes;

    [Header("현자 그림 (화면 전체 크기 1920×1080)")]
    [SerializeField] private Sprite peekSprite;
    [SerializeField] private Sprite lickSprite;
    [SerializeField] private Sprite holdSprite;
    [SerializeField] private Sprite[] gagSprites;
    [SerializeField] private Sprite spitSprite;
    [Tooltip("말할 때 번갈아 나오는 그림. 첫 번째는 입을 다문 모습")]
    [SerializeField] private Sprite[] talkSprites;

    [Header("플레이어 그림 (480×480)")]
    [SerializeField] private Sprite[] runSprites;
    [Tooltip("두루마리를 들고 걷는 모습")]
    [SerializeField] private Sprite[] walkSprites;
    [SerializeField] private Sprite[] caughtSprites;
    [SerializeField] private Sprite standSprite;
    [SerializeField] private Sprite scrollSprite;

    [Header("현자의 방 위치")]
    [SerializeField] private Vector2 runStart = new Vector2(-140f, 125f);
    [SerializeField] private Vector2 runEnd = new Vector2(630f, 190f);
    [Tooltip("혀에 감겨 매달려 있을 때 발의 위치")]
    [SerializeField] private Vector2 hangPoint = new Vector2(610f, 330f);
    [SerializeField] private Vector2 dropPoint = new Vector2(610f, 135f);
    [Tooltip("두루마리가 떨어지는 곳")]
    [SerializeField] private Vector2 scrollPoint = new Vector2(830f, 95f);
    [SerializeField] private Vector2 doorPoint = new Vector2(700f, 240f);
    [Tooltip("누워 있을 때와 앉아 있을 때 혀가 나오는 곳")]
    [SerializeField] private Vector2 lyingMouth = new Vector2(1440f, 370f);
    [SerializeField] private Vector2 sittingMouth = new Vector2(1400f, 455f);
    [Tooltip("입을 다물고 우웩거릴 때 혀가 나오는 곳")]
    [SerializeField] private Vector2 closedMouth = new Vector2(1330f, 448f);
    [SerializeField] private Vector2 sageBottom = new Vector2(1400f, 95f);
    [Tooltip("발에서 혀가 감기는 가슴까지의 높이")]
    [SerializeField] private float chestHeight = 135f;

    [Header("대사창")]
    [SerializeField] private GameObject dialogue;
    [SerializeField] private TMP_Text lineText;
    [SerializeField] private GameObject nextHint;
    [SerializeField, Min(0f)] private float letterInterval = 0.05f;

    [Header("바깥")]
    [SerializeField] private RectTransform outside;
    [SerializeField] private Image outsidePlayer;
    [SerializeField] private Vector2 caveExit = new Vector2(190f, 192f);
    [SerializeField] private Vector2 outsideStop = new Vector2(690f, 182f);

    [Header("펼친 두루마리")]
    [SerializeField] private CanvasGroup openScroll;
    [Tooltip("높이가 늘어나며 종이가 드러나는 틀")]
    [SerializeField] private RectTransform paperMask;
    [SerializeField] private RectTransform topRod;
    [SerializeField] private RectTransform bottomRod;
    [SerializeField] private TMP_Text scrollText;

    [Header("엔딩 이름")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("오른쪽 화면 밖에서 이만큼 날아온다.")]
    [SerializeField, Min(0f)] private float titleDistance = 1500f;
    [SerializeField] private CanvasGroup continueHint;

    [Header("화면 덮기")]
    [SerializeField] private Image fade;
    [SerializeField] private string titleSceneName = "MainMenu";

    [Header("시간 (초)")]
    [SerializeField, Min(0.01f)] private float runTime = 1.7f;
    [SerializeField, Min(0.01f)] private float tongueTime = 0.13f;
    [SerializeField, Min(0.01f)] private float pullTime = 0.4f;
    [Tooltip("혀에 감겨 버둥거리는 시간")]
    [SerializeField, Min(0f)] private float hangTime = 1f;
    [Tooltip("토하기 전에 울렁거리는 시간")]
    [SerializeField, Min(0f)] private float gagTime = 1.5f;
    [SerializeField, Min(0.01f)] private float spitTime = 0.75f;
    [SerializeField, Min(0.01f)] private float putDownTime = 0.7f;
    [SerializeField, Min(0.01f)] private float leaveTime = 1.1f;
    [SerializeField, Min(0.01f)] private float fadeTime = 0.6f;
    [SerializeField, Min(0.01f)] private float outsideWalkTime = 3f;
    [SerializeField, Min(0.01f)] private float unrollTime = 0.9f;
    [Tooltip("두루마리의 글이 나온 뒤 엔딩 이름이 날아오기까지")]
    [SerializeField, Min(0f)] private float titleDelay = 1f;
    [SerializeField, Min(0.01f)] private float titleFlyTime = 0.55f;
    [Tooltip("엔딩 이름이 나온 뒤 E키 안내가 뜨기까지")]
    [SerializeField, Min(0f)] private float continueDelay = 3f;

    [Header("발이 미끄러지지 않게 그림 한 바퀴에 나아가는 거리")]
    [SerializeField, Min(1f)] private float runStride = 264f;
    [SerializeField, Min(1f)] private float walkStride = 144f;

    private static EndingCutscene instance;

    private Ending ending;
    private bool isSkipping;
    private bool canSkip;
    private bool isTongueOut;
    private Vector2 mouth;
    private float paperHeight;

    /// <summary>엔딩을 시작한다. isPerfect면 완벽 엔딩, 아니면 일반 엔딩이다. 이미 나오는 중이면 아무 일도 하지 않는다.</summary>
    public static void Play(bool isPerfect)
    {
        if (instance != null)
            return;

        EndingCutscene prefab = Resources.Load<EndingCutscene>(PrefabPath);

        if (prefab == null)
        {
            Debug.LogError($"[EndingCutscene] Resources/{PrefabPath} 가 없습니다.");
            UIFocus.Reset();
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
            return;
        }

        instance = Instantiate(prefab);
        DontDestroyOnLoad(instance.gameObject);
        instance.ending = isPerfect ? instance.perfectEnding : instance.normalEnding;
        PlayerProfile.RecordEnding(instance.ending.recordKey);
        instance.StartCoroutine(instance.PlayRoutine());
    }

    private void Awake()
    {
        paperHeight = paperMask.sizeDelta.y;
        roomArt.SetActive(false);
        dialogue.SetActive(false);
        outside.gameObject.SetActive(false);
        openScroll.gameObject.SetActive(false);
        titleText.gameObject.SetActive(false);
        continueHint.alpha = 0f;
        SetAlpha(fade, 0f);
        ShowTongue(false);
        scroll.gameObject.SetActive(false);

        foreach (Image slime in slimes)
            slime.gameObject.SetActive(false);

        Cursor.visible = false;
    }

    private void Update()
    {
        if (canSkip && WasSkipPressed())
            isSkipping = true;

        if (isTongueOut)
            StretchTongue();
    }

    private IEnumerator PlayRoutine()
    {
        canSkip = true;
        yield return Catch();
        yield return SpitScroll();

        // 건너뛰어도 현자의 말은 읽을 수 있게 여기에서 멈춘다.
        canSkip = false;
        isSkipping = false;
        yield return Speak();

        canSkip = true;
        yield return LeaveRoom();
        yield return WalkOutside();
        canSkip = false;
        isSkipping = false;

        yield return ReadScroll();
        yield return GoToCredits();
    }

    // 빛이 새는 문으로 달려가다가 혀에 붙잡힌다.
    private IEnumerator Catch()
    {
        yield return Move(player, runSprites, runStride, runStart, runEnd, runTime, t =>
        {
            if (t > 0.72f && !roomArt.activeSelf)
            {
                sage.sprite = peekSprite;
                roomArt.SetActive(true);
            }
        });

        sage.sprite = lickSprite;
        mouth = lyingMouth;
        PlaySound(GameSound.SageTongue);
        ShowTongue(true);
        yield return Animate(tongueTime, t => StretchTongue(t));

        player.sprite = caughtSprites[0];
        tongueWrap.gameObject.SetActive(true);
        yield return Animate(0.25f, t => Shake(1f - t));

        // 끌려 올라가는 동안 현자도 일어나 앉는다.
        bool isSitting = false;

        yield return Animate(pullTime, t =>
        {
            Place(player, Vector2.Lerp(runEnd, hangPoint, Smooth(t)));

            if (t > 0.45f && !isSitting)
            {
                isSitting = true;
                sage.sprite = holdSprite;
                mouth = sittingMouth;
                PlaySound(GameSound.Land);
            }

            if (isSitting)
                Squash(Mathf.Sin(t * Mathf.PI) * 0.06f);
        });

        PlaySound(GameSound.SageDisgust);
        yield return Animate(hangTime, t => Struggle(t * hangTime));
    }

    private IEnumerator SpitScroll()
    {
        PlaySound(GameSound.SageGag);
        mouth = closedMouth;

        yield return Animate(gagTime, t =>
        {
            float time = t * gagTime;
            sage.sprite = gagSprites[(int)(time / 0.22f) % gagSprites.Length];
            Squash(Mathf.Sin(time * 14f) * 0.045f * (0.4f + t));
            Struggle(time);
        });

        sage.sprite = spitSprite;
        mouth = sittingMouth;
        PlaySound(GameSound.SageSpit);
        scroll.gameObject.SetActive(true);

        foreach (Image slime in slimes)
            slime.gameObject.SetActive(true);

        yield return Animate(spitTime, t =>
        {
            Squash(Mathf.Sin(t * Mathf.PI) * -0.07f);
            Shake(0.6f * (1f - t));
            Struggle(gagTime + t * spitTime);

            RectTransform rect = scroll.rectTransform;
            rect.anchoredPosition = Arc(sittingMouth, scrollPoint, 210f, t);
            rect.localRotation = Quaternion.Euler(0f, 0f, 720f * (1f - t));
            rect.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, Mathf.Sqrt(t));

            for (int i = 0; i < slimes.Length; i++)
            {
                Vector2 end = scrollPoint + new Vector2((i - (slimes.Length - 1) * 0.5f) * 85f, i % 2 * 24f - 34f);
                slimes[i].rectTransform.anchoredPosition =
                    Arc(sittingMouth, end, 120f + 55f * (i % 3), Mathf.Clamp01(t * (0.85f + 0.08f * i)));
            }
        });

        // 바닥에 철퍼덕 떨어진다. 물방울은 납작하게 퍼지며 마른다.
        PlaySound(GameSound.Land);

        yield return Animate(0.4f, t =>
        {
            float squash = Mathf.Cos(t * Mathf.PI * 2f) * (1f - t) * 0.3f;
            scroll.rectTransform.localScale = new Vector3(1f + squash, 1f - squash, 1f);

            foreach (Image slime in slimes)
            {
                slime.rectTransform.localScale = new Vector3(Mathf.Lerp(1f, 1.9f, t), Mathf.Lerp(1f, 0.25f, t), 1f);
                SetAlpha(slime, 1f - t * t);
            }
        });

        sage.sprite = holdSprite;
        yield return Animate(putDownTime, t => Place(player, Vector2.Lerp(hangPoint, dropPoint, Smooth(t))));

        player.rectTransform.localRotation = Quaternion.identity;
        player.sprite = standSprite;
        tongueWrap.gameObject.SetActive(false);
        yield return Animate(tongueTime * 1.5f, t => StretchTongue(1f - t));

        ShowTongue(false);
        sage.sprite = talkSprites[0];
        yield return Animate(0.4f, null);
    }

    private IEnumerator Speak()
    {
        dialogue.SetActive(true);

        foreach (string line in sageLines)
        {
            nextHint.SetActive(false);
            lineText.text = line;
            lineText.maxVisibleCharacters = 0;
            lineText.ForceMeshUpdate();
            GameSoundPlayer.Play(GameSound.SageSpeak);

            yield return Animate(lineText.textInfo.characterCount * letterInterval, t =>
            {
                lineText.maxVisibleCharacters = Mathf.CeilToInt(t * lineText.textInfo.characterCount);
                sage.sprite = talkSprites[(int)(Time.unscaledTime / 0.14f) % talkSprites.Length];
            });

            lineText.maxVisibleCharacters = int.MaxValue;
            sage.sprite = talkSprites[0];
            nextHint.SetActive(true);
            yield return null;

            while (!WasNextPressed())
                yield return null;

            UISoundPlayer.Play(UISoundType.Click);
            yield return null;
        }

        dialogue.SetActive(false);
    }

    private IEnumerator LeaveRoom()
    {
        yield return Move(player, new[] { standSprite }, walkStride, dropPoint,
            new Vector2(doorPoint.x, dropPoint.y), 0.35f);

        PlaySound(GameSound.Pickup);
        scroll.gameObject.SetActive(false);
        player.sprite = scrollSprite;
        yield return Animate(0.45f, null);

        // 문 쪽으로 멀어지며 빛 속으로 사라진다.
        BackgroundSoundPlayer.FadeOut();

        yield return Move(player, walkSprites, walkStride * 0.35f, player.rectTransform.anchoredPosition, doorPoint,
            leaveTime, t =>
            {
                player.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.8f, t);
                SetAlpha(player, 1f - Mathf.Clamp01((t - 0.55f) / 0.45f));
                SetFade(Color.white, Mathf.Clamp01((t - 0.4f) / 0.6f));
            });
    }

    private IEnumerator WalkOutside()
    {
        room.gameObject.SetActive(false);
        outside.gameObject.SetActive(true);
        Place(outsidePlayer, caveExit);
        outsidePlayer.sprite = walkSprites[0];
        SetAlpha(outsidePlayer, 0f);
        yield return Animate(fadeTime, t => SetFade(Color.white, 1f - t));

        yield return Move(outsidePlayer, walkSprites, walkStride, caveExit, outsideStop, outsideWalkTime,
            t => SetAlpha(outsidePlayer, Mathf.Clamp01(t * 6f)));

        outsidePlayer.sprite = scrollSprite;
        yield return Animate(0.5f, null);
    }

    private IEnumerator ReadScroll()
    {
        scrollText.text = ending.scrollText;
        scrollText.alpha = 0f;
        Unroll(0f);
        openScroll.gameObject.SetActive(true);
        yield return Animate(0.3f, t => openScroll.alpha = t);

        GameSoundPlayer.Play(GameSound.Paper);
        yield return Animate(unrollTime, t => Unroll(1f - (1f - t) * (1f - t) * (1f - t)));
        yield return Animate(0.4f, t => scrollText.alpha = t);
        yield return Animate(titleDelay, null);

        RectTransform title = titleText.rectTransform;
        Vector2 titlePosition = title.anchoredPosition;
        titleText.text = ending.title;
        titleText.gameObject.SetActive(true);
        GameSoundPlayer.Play(GameSound.EndingTitle);

        // 조금 지나쳤다가 제자리로 돌아온다.
        yield return Animate(titleFlyTime, t =>
        {
            float left = t - 1f;
            float eased = 1f + 2.1f * left * left * left + 1.1f * left * left;
            title.anchoredPosition = titlePosition + Vector2.right * (titleDistance * (1f - eased));
        });

        GameSoundPlayer.Play(ending.jingle);
        yield return Animate(continueDelay, null);

        float shownAt = Time.unscaledTime;

        while (!WasContinuePressed())
        {
            float time = Time.unscaledTime - shownAt;
            continueHint.alpha = Mathf.Clamp01(time / 0.4f) * (0.8f + 0.2f * Mathf.Cos(time * 3f));
            yield return null;
        }
    }

    // 화면을 덮은 채 타이틀을 열고, 크레딧 창이 뜬 다음에 걷는다.
    private IEnumerator GoToCredits()
    {
        UISoundPlayer.Play(UISoundType.Click);
        yield return Animate(fadeTime, t => SetFade(Color.black, t));

        if (EventSystem.current != null)
            EventSystem.current.enabled = false;

        UIFocus.Reset();
        Time.timeScale = 1f;
        yield return SceneManager.LoadSceneAsync(titleSceneName);

        // 타이틀이 먼저 UIFocus에 등록된 뒤에 창을 열어야 창을 닫을 때 커서가 잠기지 않는다.
        yield return null;
        Time.timeScale = 1f;

        CreditsUI credits = FindFirstObjectByType<CreditsUI>();

        if (credits != null)
            credits.Open();
        else
            Debug.LogError($"[EndingCutscene] {titleSceneName} 씬에 CreditsUI가 없습니다.");

        openScroll.gameObject.SetActive(false);
        outside.gameObject.SetActive(false);
        titleText.gameObject.SetActive(false);
        continueHint.gameObject.SetActive(false);
        yield return Animate(fadeTime, t => SetFade(Color.black, 1f - t));
        Destroy(gameObject);
    }

    /// <summary>걷거나 달려서 옮긴다. 디딘 발이 미끄러지지 않게 나아간 거리로 그림을 고른다.</summary>
    private IEnumerator Move(Image who, Sprite[] sprites, float stride, Vector2 from, Vector2 to, float time,
        Action<float> step = null)
    {
        float distance = Vector2.Distance(from, to);
        int stepsTaken = 0;

        yield return Animate(time, t =>
        {
            float cycle = distance * t / stride;
            who.sprite = sprites[Mathf.FloorToInt(cycle * sprites.Length) % sprites.Length];
            Place(who, Vector2.Lerp(from, to, t));

            // 한 바퀴에 두 걸음
            if (Mathf.FloorToInt(cycle * 2f) != stepsTaken)
            {
                stepsTaken = Mathf.FloorToInt(cycle * 2f);
                PlaySound(GameSound.Footstep);
            }

            step?.Invoke(t);
        });
    }

    private void Struggle(float time)
    {
        player.sprite = caughtSprites[(int)(time / 0.13f) % caughtSprites.Length];
        Place(player, hangPoint + new Vector2(Mathf.Sin(time * 5f) * 14f, Mathf.Sin(time * 9f) * 9f));
        player.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 6f) * 5f);
    }

    private static void Place(Image who, Vector2 feet)
    {
        who.rectTransform.anchoredPosition = feet;
    }

    private void ShowTongue(bool shown)
    {
        isTongueOut = shown;
        tongue.gameObject.SetActive(shown);
        tongueWrap.gameObject.SetActive(false);
    }

    // 플레이어가 움직이면 혀도 따라간다. length는 플레이어까지 뻗은 정도(0~1)이다.
    private void StretchTongue(float length = 1f)
    {
        Vector2 chest = player.rectTransform.anchoredPosition + Vector2.up * chestHeight;
        Vector2 toChest = chest - mouth;
        RectTransform rect = tongue.rectTransform;
        rect.anchoredPosition = mouth;
        rect.sizeDelta = new Vector2(toChest.magnitude * length, rect.sizeDelta.y);
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toChest.y, toChest.x) * Mathf.Rad2Deg);

        tongueWrap.rectTransform.anchoredPosition = chest;
        tongueWrap.rectTransform.localRotation = player.rectTransform.localRotation;
    }

    private void Squash(float amount)
    {
        RectTransform rect = sage.rectTransform;
        rect.pivot = new Vector2(sageBottom.x / rect.rect.width, sageBottom.y / rect.rect.height);
        rect.anchoredPosition = sageBottom;
        rect.localScale = new Vector3(1f + amount, 1f - amount, 1f);
    }

    private void Shake(float strength)
    {
        room.anchoredPosition = strength > 0f ? UnityEngine.Random.insideUnitCircle * (14f * strength) : Vector2.zero;
    }

    private void Unroll(float t)
    {
        float height = paperHeight * t;
        paperMask.sizeDelta = new Vector2(paperMask.sizeDelta.x, height);
        topRod.anchoredPosition = new Vector2(topRod.anchoredPosition.x, height * 0.5f);
        bottomRod.anchoredPosition = new Vector2(bottomRod.anchoredPosition.x, -height * 0.5f);
    }

    private void SetFade(Color color, float alpha)
    {
        color.a = alpha;
        fade.color = color;
    }

    // 건너뛰는 동안 소리가 한꺼번에 나지 않게 한다.
    private void PlaySound(GameSound sound)
    {
        if (!isSkipping)
            GameSoundPlayer.Play(sound);
    }

    private static Vector2 Arc(Vector2 from, Vector2 to, float height, float t)
    {
        return Vector2.Lerp(from, to, t) + Vector2.up * (4f * height * t * (1f - t));
    }

    private static float Smooth(float t)
    {
        return t * t * (3f - 2f * t);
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

        return WasClicked() || keyboard != null && (keyboard.spaceKey.wasPressedThisFrame ||
            keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame);
    }

    private static bool WasNextPressed()
    {
        Keyboard keyboard = Keyboard.current;

        return WasClicked() || keyboard != null && (keyboard.eKey.wasPressedThisFrame ||
            keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
    }

    private static bool WasContinuePressed()
    {
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    }

    private static bool WasClicked()
    {
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    }

    // step에는 0에서 1까지 진행 정도를 넘긴다. 건너뛰는 중이면 바로 끝 모습으로 간다.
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
