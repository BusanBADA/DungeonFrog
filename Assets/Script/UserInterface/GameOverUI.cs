using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 실패했을 때의 임시 게임 오버 화면 (기획서 1.6의 UI_GAME_OVER).
/// 화면이 어두워지고 현자가 삼키는 소리가 난 뒤 "다시"와 "메인메뉴로"가 나온다.
/// 제한시간이나 심사 실패가 생기면 같은 Open을 부르면 된다.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    [SerializeField] private string titleSceneName = "MainMenu";
    [SerializeField] private CanvasGroup panel;
    [Tooltip("화면이 다 어두워진 뒤에 나타나는 글자와 버튼")]
    [SerializeField] private GameObject content;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button titleButton;

    [SerializeField, Min(0.01f)] private float fadeTime = 0.6f;
    [Tooltip("어두워진 뒤 글자와 버튼이 나올 때까지의 시간(초)")]
    [SerializeField, Min(0f)] private float contentDelay = 1.5f;

    private PlayerHealth health;
    private bool isEaten;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        retryButton.onClick.AddListener(Retry);
        titleButton.onClick.AddListener(GoToTitle);
        panel.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (health != null)
            return;

        health = FindFirstObjectByType<PlayerHealth>();

        if (health != null)
            health.OnDied += Open;
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnDied -= Open;

        if (IsOpen)
            Time.timeScale = 1f;
    }

    /// <summary>심사에서 떨어져 잡아먹히는 장면을 이미 봤을 때. 삼키는 소리를 다시 내지 않고 바로 이어진다.</summary>
    public void OpenAfterEaten()
    {
        isEaten = true;
        Open();
    }

    public void Open()
    {
        if (IsOpen)
            return;

        IsOpen = true;
        Time.timeScale = 0f;
        UIFocus.Open(this);

        PlayerProfile.RecordEnding("ALB_END_EATEN");
        StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        panel.alpha = 0f;
        content.SetActive(false);
        panel.gameObject.SetActive(true);
        BackgroundSoundPlayer.FadeOut();

        for (float elapsed = 0f; elapsed < fadeTime; elapsed += Time.unscaledDeltaTime)
        {
            panel.alpha = elapsed / fadeTime;
            yield return null;
        }

        panel.alpha = 1f;

        if (!isEaten)
        {
            GameSoundPlayer.Play(GameSound.SageEat);
            yield return new WaitForSecondsRealtime(contentDelay);
        }

        GameSoundPlayer.Play(GameSound.FailJingle);
        content.SetActive(true);
    }

    private void Retry()
    {
        StageRetry.KeepCookingItems();
        UIFocus.Reset();
        LoadingScreen.Load(SceneManager.GetActiveScene().name);
    }

    private void GoToTitle()
    {
        Time.timeScale = 1f;
        UIFocus.Reset();
        SceneManager.LoadScene(titleSceneName);
    }
}
