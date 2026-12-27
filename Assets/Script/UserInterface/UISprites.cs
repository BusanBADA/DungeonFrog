using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dungeon 씬에 있는 화면(인벤토리, 대화창, 요리 창)이 쓰는 그림 목록. 씬을 고치지 않게 실행할 때 입힌다.
/// 그림은 Assets/Sprites/UI의 UI_* 파일을 같은 이름으로 덮어쓰면 바뀐다. 연결은 Assets/Resources/UI/UISprites 에서 고친다.
/// </summary>
public class UISprites : ScriptableObject
{
    private const string ResourcePath = "UI/UISprites";

    [Header("인벤토리: 고른 칸이 1번부터 5번까지인 다섯 줄")]
    public Sprite[] inventoryRows;

    [Header("현자 대화창")]
    public Sprite dialogPanel;
    public Sprite dialogName;

    [Header("요리 시작 확인 (문구와 글자가 그림에 들어 있음)")]
    public Sprite confirmPanel;
    public Sprite confirmYes;
    public Sprite confirmNo;

    [Header("요리 완성 카드")]
    public Sprite dishCard;

    [Header("가운데에 크게 띄우는 창의 어두운 뒷배경 (ScreenDim, 설정, 도감)")]
    [Tooltip("A(투명도)를 올리면 더 어두워진다.")]
    public Color screenDim = new Color(0f, 0f, 0f, 0.6f);
    [Tooltip("서서히 어두워지는 시간(초)")]
    [Min(0f)] public float screenDimTime = 0.2f;

    private static UISprites loaded;

    public static UISprites Load()
    {
        if (loaded == null)
            loaded = Resources.Load<UISprites>(ResourcePath);

        if (loaded == null)
            Debug.LogError($"[UISprites] Resources/{ResourcePath} 가 없습니다.");

        return loaded;
    }

    /// <summary>그림을 원래 색으로 입힌다. 테두리가 지정된 그림은 모서리를 지키며 늘어난다.</summary>
    public static void Apply(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.color = Color.white;
        image.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
    }
}
