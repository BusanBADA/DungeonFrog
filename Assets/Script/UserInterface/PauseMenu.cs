using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Esc로 게임을 멈추는 화면. 음량, 감도는 우측 상단 설정 버튼으로 여는 OptionsUI에 있다.</summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private string titleSceneName = "MainMenu";

    [Header("일시정지")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button titleButton;

    [Header("메인메뉴로 나가기 확인")]
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    private bool isPaused;

    private void Awake()
    {
        resumeButton.onClick.AddListener(Resume);
        titleButton.onClick.AddListener(() => ShowConfirm(true));
        yesButton.onClick.AddListener(GoToTitle);
        noButton.onClick.AddListener(() => ShowConfirm(false));

        panel.SetActive(false);
        confirmPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (isPaused)
            SetPaused(false);
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (!isPaused)
        {
            // 대화나 요리 창이 열려 있으면 Esc는 그 창을 닫는 데만 쓴다.
            if (!UIFocus.BlocksInput)
                Pause();
        }
        else if (!UIFocus.IsTop(this))
        {
            // 위에 열린 설정이나 도감이 Esc를 쓴다.
        }
        else if (confirmPanel.activeSelf)
        {
            ShowConfirm(false);
        }
        else
        {
            Resume();
        }
    }

    private void Pause()
    {
        SetPaused(true);
        ShowConfirm(false);
        UIFocus.Open(this);
    }

    private void Resume()
    {
        SetPaused(false);
        panel.SetActive(false);
        confirmPanel.SetActive(false);
        UIFocus.Close(this);
    }

    private void ShowConfirm(bool show)
    {
        panel.SetActive(!show);
        confirmPanel.SetActive(show);
    }

    private void SetPaused(bool paused)
    {
        isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
    }

    private void GoToTitle()
    {
        SetPaused(false);
        UIFocus.Reset();
        SceneManager.LoadScene(titleSceneName);
    }
}
