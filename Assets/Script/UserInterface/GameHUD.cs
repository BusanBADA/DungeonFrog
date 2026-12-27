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

    public static void ShowMessage(string message)
    {
        if (instance == null)
            return;

        instance.messageText.text = message;
        instance.hideMessageTime = Time.time + instance.messageDuration;
    }
}
