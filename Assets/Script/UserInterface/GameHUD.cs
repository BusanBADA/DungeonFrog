using TMPro;
using UnityEngine;

/// <summary>잠깐 떴다 사라지는 안내 문구. HP와 스태미나 막대는 PlayerStatusUI에 있다.</summary>
public class GameHUD : MonoBehaviour
{
    [Tooltip("예전 스태미나 막대. PlayerStatusUI로 바뀌어 게임이 시작되면 숨긴다. 씬에서 지워도 된다.")]
    [SerializeField] private RectTransform staminaFill;
    [SerializeField] private TMP_Text messageText;
    [SerializeField, Min(0.1f)] private float messageDuration = 2f;

    private static GameHUD instance;

    private float hideMessageTime;

    public static bool IsShowingMessage => instance != null && instance.messageText.text.Length > 0;

    private void Awake()
    {
        instance = this;
        messageText.text = "";

        if (staminaFill != null)
            staminaFill.parent.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (messageText.text.Length > 0 && Time.time >= hideMessageTime)
            messageText.text = "";
    }

    /// <summary>떠 있는 문구 글자의 위쪽 끝 (월드 좌표)</summary>
    public static float MessageTop =>
        instance.messageText.transform.TransformPoint(instance.messageText.textBounds.max).y;

    /// <summary>문구의 가운데를 옮긴다. 인벤토리 크기에 맞춰 InventoryUI가 부른다.</summary>
    public static void PlaceMessage(Vector3 center)
    {
        if (instance != null)
            instance.messageText.rectTransform.position = center;
    }

    public static void ShowMessage(string message)
    {
        if (instance == null)
            return;

        instance.messageText.text = message;
        instance.hideMessageTime = Time.time + instance.messageDuration;
    }
}
