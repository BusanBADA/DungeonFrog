using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 안전 구역이나 던전에 들어가면 화면 중앙에 잠깐 떴다가 서서히 사라지는 문구.
/// 스테이지가 시작될 때는 그 위에 몇 스테이지인지도 함께 띄운다.
/// 게임이 시작될 때 자동으로 만들어지므로 씬에 직접 넣지 않는다.
/// 지역은 배경음악과 같은 기준(BackgroundSoundPlayer)으로 나누고, 문구와 시간은 AreaTitleSettings에 있다.
/// </summary>
public class AreaTitleUI : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/UI/AreaTitleUI";

    [SerializeField] private AreaTitleSettings settings;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text text;
    [SerializeField] private TMP_Text stageText;

    private bool? shownArea;   // 마지막으로 문구를 띄운 지역
    private bool? currentArea; // 플레이어가 지금 있는 지역
    private float elapsed = float.MaxValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        AreaTitleUI prefab = Resources.Load<AreaTitleUI>(PrefabPath);

        if (prefab == null)
            Debug.LogError($"[AreaTitleUI] Resources/{PrefabPath} 가 없습니다.");
        else
            DontDestroyOnLoad(Instantiate(prefab).gameObject);
    }

    private void Awake()
    {
        group.alpha = 0f;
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

    private void HandleAreaEntered(bool isSafe)
    {
        currentArea = isSafe;
    }

    // 다음 스테이지나 재도전에서는 처음부터 다시 띄운다.
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;

        shownArea = null;
        currentArea = null;
        elapsed = float.MaxValue;
        group.alpha = 0f;
    }

    // 같은 프레임에 창이 열려도 겹쳐 보이지 않게 다른 Update가 끝난 뒤에 처리한다.
    private void LateUpdate()
    {
        // 로딩 화면이나 창이 열려 있으면 숨기고, 닫히면 남은 시간만큼 이어서 보여 준다.
        if (LoadingScreen.IsVisible || UIFocus.IsOpen)
        {
            group.alpha = 0f;
            return;
        }

        if (elapsed < settings.TotalTime)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            group.alpha = settings.GetAlpha(elapsed);
            return;
        }

        // 문 앞에서 왔다 갔다 해도 겹치거나 깜빡이지 않게, 앞 문구가 다 사라진 뒤에
        // 마지막으로 띄운 곳과 다른 지역에 있을 때만 새로 띄운다.
        if (currentArea == shownArea || !currentArea.HasValue)
            return;

        // 씬이 열린 뒤 처음 뜨는 문구일 때만 스테이지 번호를 붙인다.
        stageText.enabled = !shownArea.HasValue;
        stageText.text = settings.GetStageText(SaveSystem.CurrentStage);
        stageText.color = settings.StageColor;

        shownArea = currentArea;
        text.text = settings.GetText(currentArea.Value);
        text.color = settings.GetColor(currentArea.Value);
        elapsed = 0f;
    }
}
