using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면의 세로 메뉴 (기획서 1.6의 UI_TITLE). Play 버튼은 FileSelectUI가 받는다.
/// </summary>
public class MainMenu : MonoBehaviour
{
    private const float QuitSoundDelay = 0.2f;

    [SerializeField] private Button optionsButton;
    [SerializeField] private Button codexButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private CreditsUI credits;
    [Tooltip("설정과 도감 창이 들어갈 캔버스")]
    [SerializeField] private Transform windowRoot;

    private void Awake()
    {
        InGameMenuUI.CreateWindows(windowRoot, out OptionsUI options, out AlbumUI album);

        optionsButton.onClick.AddListener(() => Open(options));
        codexButton.onClick.AddListener(() => Open(album));
        creditsButton.onClick.AddListener(() => Open(credits));
        quitButton.onClick.AddListener(() => StartCoroutine(QuitAfterSound()));
    }

    private void Start()
    {
        // 타이틀도 커서를 쓰는 창으로 등록해야, 위에 연 창을 닫을 때 커서가 잠기지 않는다.
        UIFocus.Open(this);
    }

    private static void Open(MenuWindow window)
    {
        // 창을 닫은 뒤 누른 버튼이 계속 선택된 색으로 남지 않게 한다.
        EventSystem.current.SetSelectedGameObject(null);
        window.Open();
    }

    private IEnumerator QuitAfterSound()
    {
        yield return new WaitForSecondsRealtime(QuitSoundDelay);

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
