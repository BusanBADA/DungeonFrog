using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 스테이지 1에서 처음 할 일의 순서를 정하고, 지금 할 일을 화면 왼쪽 위에 하나씩 보여 준다.
/// 낙서와 일기장을 모두 보면 현자와 대화할 수 있고, 현자의 요구를 들으면 창살과 나머지 상호작용이 풀린다.
/// 낙서와 일기장은 어느 것을 먼저 봐도 된다. 씬을 새로 열면(재도전) 처음부터 다시 한다.
/// 게임이 시작될 때 자동으로 만들어지므로 씬에 직접 넣지 않는다.
/// 문구, 위치, 크기는 Assets/Resources/Prefabs/UI/StageTutorialUI 에서 고친다.
/// </summary>
public class StageTutorial : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/UI/StageTutorialUI";
    private const int TutorialStage = 1;

    private enum Step
    {
        None, // 튜토리얼이 없거나 끝남
        Scrawl,
        Memo,
        Sage,
        Leave, // 잠긴 것은 모두 풀렸고, 던전으로 나가라는 안내만 남음
    }

    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text text;

    [Header("미션 문구")]
    [SerializeField] private string scrawlText = "벽의 낙서 살펴보기";
    [SerializeField] private string memoText = "바닥에 떨어진 일기장 읽기";
    [SerializeField] private string sageText = "현자에게 말을 걸어 원하는 요리 듣기";
    [SerializeField] private string leaveText = "창살을 지나 던전으로 나가기";

    private static StageTutorial instance;

    private Step step;
    private bool isStarted; // 플레이어가 안전 구역에 나타났는지
    private bool scrawlSeen;
    private bool memoSeen;
    private bool sageTalking;
    private bool sageHeard;

    /// <summary>현자의 요구를 들을 때까지 던전으로 나가는 창살을 닫아 둔다.</summary>
    public static bool IsGateLocked => instance != null && instance.IsLocking;

    /// <summary>지금 순서에서 쓸 수 있는 대상인지. 튜토리얼이 아니면 모두 쓸 수 있다.</summary>
    public static bool CanUse(IInteractable target)
    {
        if (instance == null || !instance.IsLocking || target is WallScrawl || target is MemoPile)
            return true;

        return target is Frog && instance.step == Step.Sage;
    }

    private bool IsLocking => step != Step.None && step != Step.Leave;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        StageTutorial prefab = Resources.Load<StageTutorial>(PrefabPath);

        if (prefab == null)
            Debug.LogError($"[StageTutorial] Resources/{PrefabPath} 가 없습니다.");
        else
            DontDestroyOnLoad(Instantiate(prefab).gameObject);
    }

    private void Awake()
    {
        instance = this;
        Restart();
    }

    private void OnEnable()
    {
        WallScrawl.Opened += HandleScrawlOpened;
        MemoUI.Opened += HandleMemoOpened;
        BackgroundSoundPlayer.AreaEntered += HandleAreaEntered;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        WallScrawl.Opened -= HandleScrawlOpened;
        MemoUI.Opened -= HandleMemoOpened;
        BackgroundSoundPlayer.AreaEntered -= HandleAreaEntered;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleScrawlOpened()
    {
        scrawlSeen = true;
    }

    private void HandleMemoOpened()
    {
        memoSeen = true;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            Restart();
    }

    private void HandleAreaEntered(bool isSafe)
    {
        if (!isSafe)
        {
            step = Step.None;
            return;
        }

        if (isStarted)
            return;

        // 방에 낙서나 일기장이 없으면 진행이 막히지 않게 본 것으로 친다.
        isStarted = true;
        scrawlSeen |= FindFirstObjectByType<WallScrawl>() == null;
        memoSeen |= FindFirstObjectByType<MemoPile>() == null;
    }

    private void Restart()
    {
        step = SaveSystem.CurrentStage == TutorialStage ? Step.Scrawl : Step.None;
        isStarted = scrawlSeen = memoSeen = sageTalking = sageHeard = false;
        group.alpha = 0f;
        text.text = GetText(step);
    }

    private void Update()
    {
        if (step == Step.None || !isStarted || LoadingScreen.IsVisible)
        {
            group.alpha = 0f;
            return;
        }

        group.alpha = 1f;

        if (FrogDialogueUI.IsShowing)
            sageTalking = true;

        // 창을 닫고 화면이 다시 보일 때 다음 할 일로 바꾼다.
        if (UIFocus.IsOpen || step == Step.Leave)
            return;

        sageHeard |= sageTalking;
        Step next = FindStep();

        if (next == step)
            return;

        step = next;
        text.text = GetText(step);
        UISoundPlayer.Play(UISoundType.ChecklistTick);
    }

    private Step FindStep()
    {
        if (!scrawlSeen)
            return Step.Scrawl;

        if (!memoSeen)
            return Step.Memo;

        return sageHeard ? Step.Leave : Step.Sage;
    }

    private string GetText(Step value)
    {
        switch (value)
        {
            case Step.Scrawl: return scrawlText;
            case Step.Memo: return memoText;
            case Step.Sage: return sageText;
            case Step.Leave: return leaveText;
            default: return "";
        }
    }
}
