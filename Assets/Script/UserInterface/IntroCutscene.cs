using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 새 게임(빈 세이브 파일)을 시작할 때 나오는 인트로.
/// 낡은 예술 영화처럼 컷 1~3을 보여 주다가, 컷 4에서 레터박스와 필름 효과를 한 프레임에 모두 걷는다.
/// 그 뒤 타이틀과 시작 버튼이 나오고, 버튼을 누르면 Play에 넘긴 일(스테이지 1 진입)을 한다.
/// 컷 그림, 글, 시간은 Assets/Resources/Prefabs/UI/IntroCutscene 프리팹에서 바꾼다.
/// 그림은 Assets/Sprites/UI의 UI_INTRO_CUT_1~4를 같은 이름으로 덮어써도 바뀐다. 비율이 달라도 늘어나지 않는다.
/// </summary>
public class IntroCutscene : MonoBehaviour
{
    [Serializable]
    private struct Cut
    {
        public Texture image;
        [Tooltip("화면이 나오는 시간(초)")]
        [Min(0f)] public float time;
        [Tooltip("이어지는 암흑 화면의 글")]
        [TextArea] public string text;
        [Tooltip("암흑 화면이 나오는 시간(초)")]
        [Min(0f)] public float textTime;
    }

    private const string PrefabPath = "Prefabs/UI/IntroCutscene";

    private static readonly int FrameRectId = Shader.PropertyToID("_FrameRect");
    private static readonly int FilmTimeId = Shader.PropertyToID("_FilmTime");
    private static readonly int TearId = Shader.PropertyToID("_Tear");

    [Header("컷 1~3: 낡은 영화")]
    [SerializeField] private Cut[] filmCuts;

    [Header("컷 4: 반전")]
    [SerializeField] private Texture finalImage;
    [SerializeField, Min(0f)] private float finalTime = 1.8f;

    [Header("타이틀")]
    [SerializeField] private string title = "GOURMET IN TOAD";
    [Tooltip("타이틀이 나온 뒤 시작 버튼과 포인터가 나올 때까지(초)")]
    [SerializeField, Min(0f)] private float buttonDelay = 1f;

    [Header("필름 효과 (세피아, 노이즈, 비네팅의 세기는 UI_INTRO_FILM 재질)")]
    [SerializeField, Min(1f)] private float filmAspect = 2.39f;
    [Tooltip("컷 하나가 나오는 동안 커지는 배율")]
    [SerializeField, Min(1f)] private float zoom = 1.05f;
    [Tooltip("좌우로 흔들리는 폭 (화면 너비에 대한 비율)")]
    [SerializeField, Range(0f, 0.05f)] private float jitter = 0.005f;
    [Tooltip("크게 튀고 지지직거리는 순간의 폭")]
    [SerializeField, Range(0f, 0.05f)] private float glitch = 0.018f;
    [Tooltip("흔들림이 바뀌는 간격의 최소와 최대(초)")]
    [SerializeField] private Vector2 jitterInterval = new Vector2(0.04f, 0.16f);

    [Header("지지직 소리 (소리 파일은 GameSoundSettings)")]
    [Tooltip("화면이 크게 튀지 않을 때의 지지직 소리 크기. 튀는 순간에는 1이 된다.")]
    [SerializeField, Range(0f, 1f)] private float quietStatic = 0.4f;

    [Header("글이 둥 하고 나오는 모습")]
    [SerializeField, Min(0.01f)] private float popTime = 0.16f;
    [SerializeField, Min(1f)] private float popScale = 1.45f;

    [Header("연결")]
    [SerializeField] private RectTransform screen;
    [SerializeField] private RawImage picture;
    [SerializeField] private Material filmMaterial;
    [SerializeField] private TMP_Text lineText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Button startButton;

    private static IntroCutscene instance;

    private Action finished;
    private EventSystem eventSystem;
    private Material film;
    private AudioSource staticSound;
    private bool isFilm;
    private bool isCursorShown;
    private float cutProgress;
    private float shift;
    private float tear;
    private float nextJitterTime;

    /// <summary>인트로를 보여 주고, 시작 버튼을 누르면 onFinished를 한 번 부른다. 화면은 씬이 바뀔 때 함께 없어진다.</summary>
    public static void Play(Action onFinished)
    {
        if (instance != null)
            return;

        IntroCutscene prefab = Resources.Load<IntroCutscene>(PrefabPath);

        if (prefab == null)
        {
            Debug.LogError($"[IntroCutscene] Resources/{PrefabPath} 가 없습니다.");
            onFinished();
            return;
        }

        instance = Instantiate(prefab);
        instance.finished = onFinished;
        instance.StartCoroutine(instance.PlayRoutine());
    }

    private void Awake()
    {
        film = new Material(filmMaterial);
        picture.gameObject.SetActive(false);
        lineText.gameObject.SetActive(false);
        titleText.gameObject.SetActive(false);
        startButton.gameObject.SetActive(false);
        startButton.onClick.AddListener(Finish);

        // 덮여 있는 메뉴가 키보드로 눌리지 않게 버튼이 나올 때까지 입력을 끈다.
        eventSystem = EventSystem.current;

        if (eventSystem != null)
        {
            eventSystem.SetSelectedGameObject(null);
            eventSystem.enabled = false;
        }

        UIFocus.Open(this);
        Cursor.visible = false;
        BackgroundSoundPlayer.FadeOut();
        CreateStaticSound();
    }

    private void CreateStaticSound()
    {
        GameSoundSettings settings = GameSoundSettings.Load();

        if (settings == null)
            return;

        staticSound = gameObject.AddComponent<AudioSource>();
        staticSound.playOnAwake = false;
        staticSound.loop = true;
        staticSound.spatialBlend = 0f;
        staticSound.clip = settings.IntroStatic;
        staticSound.outputAudioMixerGroup = settings.ObjectsOutput;

        // 컷 1과 함께 바로 나오도록 미리 읽는다.
        if (staticSound.clip != null)
            staticSound.clip.LoadAudioData();
    }

    private void OnDestroy()
    {
        UIFocus.Close(this);
        Destroy(film);
    }

    private void Update()
    {
        // 다른 창으로 갔다 와도 포인터가 다시 나타나지 않게 한다.
        if (!isCursorShown && Cursor.visible)
            Cursor.visible = false;
    }

    // 화면 크기가 바뀌어도 맞도록 그리기 직전에 매번 맞춘다.
    private void LateUpdate()
    {
        if (picture.gameObject.activeSelf)
            Frame();
    }

    private IEnumerator PlayRoutine()
    {
        // 화면을 만드느라 멈칫한 시간이 컷 1에 들어가지 않게 한다.
        yield return null;
        yield return null;

        foreach (Cut cut in filmCuts)
        {
            ShowPicture(cut.image, true);
            yield return Wait(cut.time);

            picture.gameObject.SetActive(false);

            if (staticSound != null)
                staticSound.Stop();

            lineText.text = cut.text;
            yield return ShowText(lineText, cut.textTime, GameSound.IntroBoom);
            lineText.gameObject.SetActive(false);
        }

        ShowPicture(finalImage, false);
        yield return Wait(finalTime);

        picture.gameObject.SetActive(false);
        titleText.text = title;
        yield return ShowText(titleText, buttonDelay, GameSound.IntroTitle);
        ShowButton();
    }

    private void ShowPicture(Texture image, bool useFilm)
    {
        isFilm = useFilm;
        cutProgress = 0f;
        nextJitterTime = 0f;
        picture.texture = image;
        picture.material = useFilm ? film : null;
        picture.gameObject.SetActive(true);
        Frame();

        if (useFilm && staticSound != null)
            staticSound.Play();
    }

    private void ShowButton()
    {
        startButton.gameObject.SetActive(true);

        if (eventSystem != null)
        {
            eventSystem.enabled = true;
            eventSystem.SetSelectedGameObject(null);
        }

        isCursorShown = true;
        UIFocus.SetCursorLocked(false);
    }

    private void Finish()
    {
        Action action = finished;
        finished = null;

        // 로딩 화면이 덮는 동안 다시 눌리지 않게 한다.
        startButton.interactable = false;
        action?.Invoke();
    }

    /// <summary>필름일 때는 2.39:1 틀에, 컷 4는 화면 전체에 그림을 늘리지 않고 꽉 채운다.</summary>
    private void Frame()
    {
        Vector2 size = screen.rect.size;

        if (picture.texture == null || size.x <= 0f || size.y <= 0f)
            return;

        if (isFilm)
        {
            float height = Mathf.Min(size.y, size.x / filmAspect);
            size = new Vector2(height * filmAspect, height);
        }

        picture.rectTransform.sizeDelta = size;

        float frameAspect = size.x / size.y;
        float imageAspect = (float)picture.texture.width / picture.texture.height;

        Vector2 shown = imageAspect > frameAspect
            ? new Vector2(frameAspect / imageAspect, 1f)
            : new Vector2(1f, imageAspect / frameAspect);

        Vector2 center = new Vector2(0.5f, 0.5f);

        if (isFilm)
        {
            UpdateJitter();

            // 흔들려도 그림 바깥이 보이지 않게 그만큼 처음부터 다가가 있는다.
            float margin = 1f + 2f * (jitter + 2f * glitch);
            shown /= margin * Mathf.Lerp(1f, zoom, cutProgress);
            center.x += shift * shown.x;
        }

        Rect rect = new Rect(center - shown * 0.5f, shown);
        picture.uvRect = rect;

        if (!isFilm)
            return;

        film.SetVector(FrameRectId, new Vector4(rect.x, rect.y, rect.width, rect.height));
        film.SetFloat(FilmTimeId, Time.unscaledTime);
        film.SetFloat(TearId, tear);
    }

    private void UpdateJitter()
    {
        if (Time.unscaledTime < nextJitterTime)
            return;

        nextJitterTime = Time.unscaledTime + UnityEngine.Random.Range(jitterInterval.x, jitterInterval.y);
        bool isGlitch = UnityEngine.Random.value < 0.22f;
        float width = isGlitch ? glitch : jitter;
        shift = UnityEngine.Random.Range(-width, width);
        tear = isGlitch ? glitch : 0f;

        // 화면이 튀는 바로 그 순간에 지지직 소리도 커진다.
        if (staticSound != null)
            staticSound.volume = isGlitch ? 1f : quietStatic;
    }

    private IEnumerator Wait(float length)
    {
        for (float time = 0f; time < length; time += DeltaTime)
        {
            cutProgress = time / length;
            yield return null;
        }
    }

    // 크게 나타나 빠르게 제자리로 내려앉는다. length에는 나타나는 시간도 들어 있다.
    private IEnumerator ShowText(TMP_Text text, float length, GameSound sound)
    {
        text.gameObject.SetActive(true);
        GameSoundPlayer.Play(sound);

        for (float time = 0f; time < length; time += DeltaTime)
        {
            Pop(text, Mathf.Clamp01(time / popTime));
            yield return null;
        }

        Pop(text, 1f);
    }

    private void Pop(TMP_Text text, float t)
    {
        float left = 1f - t;
        text.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, popScale, left * left);
        text.alpha = Mathf.Clamp01(t * 2f);
    }

    // 잠깐 멈췄다 돌아와도 컷을 통째로 건너뛰지 않게 한다.
    private static float DeltaTime => Mathf.Min(Time.unscaledDeltaTime, 0.1f);
}
