using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 우측 상단의 설정, 도감 버튼과 좌측 하단의 미션 창이 있는 화면.
/// GameHUD가 있는 씬이 열리면 자동으로 만들어지므로 씬에 직접 넣지 않는다.
/// 위치와 크기는 Assets/Resources/Prefabs/UI/InGameMenuUI 프리팹에서 바꾼다.
/// 마우스가 잠겨 있을 때는 왼쪽 Alt를 누르고 있는 동안 커서가 나타난다 (기획서 2.2).
/// </summary>
public class InGameMenuUI : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/UI/InGameMenuUI";

    [SerializeField] private Button settingsButton;
    [SerializeField] private Button albumButton;
    [SerializeField] private OptionsUI options;
    [SerializeField] private AlbumUI album;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        Create();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Create();
    }

    private static void Create()
    {
        if (FindFirstObjectByType<GameHUD>() == null || FindFirstObjectByType<InGameMenuUI>() != null)
            return;

        InGameMenuUI prefab = Resources.Load<InGameMenuUI>(PrefabPath);

        if (prefab == null)
            Debug.LogError($"[InGameMenuUI] Resources/{PrefabPath} 가 없습니다.");
        else
            Instantiate(prefab);
    }

    /// <summary>타이틀에서도 같은 설정, 도감 창을 쓰도록 프리팹에서 두 창만 떼어 만든다.</summary>
    public static void CreateWindows(Transform parent, out OptionsUI options, out AlbumUI album)
    {
        InGameMenuUI prefab = Resources.Load<InGameMenuUI>(PrefabPath);
        options = Instantiate(prefab.options, parent);
        album = Instantiate(prefab.album, parent);
    }

    private void Awake()
    {
        settingsButton.onClick.AddListener(options.Open);
        albumButton.onClick.AddListener(album.Open);
    }

    private void Update()
    {
        UIFocus.SetCursorHeld(Keyboard.current != null && Keyboard.current.leftAltKey.isPressed);
    }
}
