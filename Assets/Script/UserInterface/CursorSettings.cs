using UnityEngine;

/// <summary>
/// 마우스 포인터 그림. 게임이 시작될 때 자동으로 적용되어 모든 씬에서 쓰인다.
/// 그림은 Assets/Resources/UI/CursorSettings 에서 바꾼다.
/// </summary>
public class CursorSettings : ScriptableObject
{
    private const string ResourcePath = "UI/CursorSettings";

    [SerializeField] private Texture2D texture;
    [Tooltip("누르는 지점. 그림의 왼쪽 위에서부터 센 픽셀 위치")]
    [SerializeField] private Vector2 hotspot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        CursorSettings settings = Resources.Load<CursorSettings>(ResourcePath);

        if (settings == null || settings.texture == null)
        {
            Debug.LogError($"[CursorSettings] Resources/{ResourcePath} 또는 포인터 그림이 없습니다.");
            return;
        }

        Cursor.SetCursor(settings.texture, settings.hotspot, CursorMode.Auto);
    }
}
