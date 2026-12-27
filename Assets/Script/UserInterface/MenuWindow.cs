using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>열려 있는 동안 게임 시간이 멈추고 Esc로 닫히는 창. 설정과 도감이 함께 쓴다.</summary>
public abstract class MenuWindow : MonoBehaviour
{
    [Tooltip("화면 전체를 덮는 어두운 뒷배경. 안에 창이 들어 있다. 색은 UISprites의 screenDim을 쓴다.")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button closeButton;

    private float previousTimeScale;

    public bool IsOpen { get; private set; }

    protected virtual void Awake()
    {
        closeButton.onClick.AddListener(Close);
        panel.SetActive(false);

        UISprites settings = UISprites.Load();

        if (settings != null)
            panel.GetComponent<Image>().color = settings.screenDim;
    }

    protected virtual void Update()
    {
        if (IsOpen && UIFocus.IsTop(this) && Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    private void OnDestroy()
    {
        if (IsOpen)
            Close();
    }

    public void Open()
    {
        if (IsOpen)
            return;

        IsOpen = true;

        // 일시정지 중에 열었으면 닫아도 계속 멈춰 있어야 하므로 원래 값을 기억한다.
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        UIFocus.Open(this);
        panel.SetActive(true);
        OnOpened();
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        Time.timeScale = previousTimeScale;
        panel.SetActive(false);
        UIFocus.Close(this);
        OnClosed();
    }

    protected virtual void OnOpened() { }

    protected virtual void OnClosed() { }
}
