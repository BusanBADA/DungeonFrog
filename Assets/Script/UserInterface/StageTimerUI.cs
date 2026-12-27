using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 화면 중앙 상단의 남은 시간. 던전에 있을 때만 줄고, 0이 되면 게임 오버가 된다 (기획서 2.4).
/// 안전 구역에서는 멈추고 다시 들어가면 이어진다. 씬을 새로 열면(재도전, 다음 스테이지) 처음 시간으로 돌아간다.
/// 게임이 시작될 때 자동으로 만들어지므로 씬에 직접 넣지 않는다. 시간은 StageTimerSettings에 있다.
/// </summary>
public class StageTimerUI : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/UI/StageTimerUI";

    [SerializeField] private StageTimerSettings settings;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text text;

    private bool? isSafe; // 플레이어가 아직 없으면 null
    private float remaining;
    private int shownSeconds = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        StageTimerUI prefab = Resources.Load<StageTimerUI>(PrefabPath);

        if (prefab == null)
            Debug.LogError($"[StageTimerUI] Resources/{PrefabPath} 가 없습니다.");
        else
            DontDestroyOnLoad(Instantiate(prefab).gameObject);
    }

    private void Awake()
    {
        ResetTime();
    }

    private void OnEnable()
    {
        BackgroundSoundPlayer.AreaEntered += HandleAreaEntered;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        BackgroundSoundPlayer.AreaEntered -= HandleAreaEntered;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleAreaEntered(bool safe)
    {
        isSafe = safe;
        group.alpha = 1f;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            ResetTime();
    }

    private void ResetTime()
    {
        isSafe = null;
        group.alpha = 0f;
        remaining = settings.GetLimit(SaveSystem.CurrentStage);
        Show();
    }

    private void Update()
    {
        // 메뉴, 심사, 로딩 화면이 열려 있으면 멈춘다.
        if (isSafe != false || remaining <= 0f || UIFocus.IsOpen)
            return;

        float before = remaining;
        remaining = Mathf.Max(0f, remaining - Time.deltaTime);
        Show();

        if (settings.CrossesWarning(before, remaining))
            UISoundPlayer.Play(UISoundType.TimerWarn);

        if (remaining <= 0f)
            FindFirstObjectByType<GameOverUI>().Open();
    }

    private void Show()
    {
        // 0:00은 시간이 정말 끝났을 때만 보이게 올림한다.
        int seconds = Mathf.CeilToInt(remaining);

        if (seconds == shownSeconds)
            return;

        shownSeconds = seconds;
        text.text = $"{seconds / 60}:{seconds % 60:00}";
        text.color = settings.GetColor(remaining);
    }
}
