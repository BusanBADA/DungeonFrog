using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>가마솥 화면: 요리 시작 확인, 조리 중 막대, 완성 카드와 바치기 버튼.</summary>
public class CauldronCookingUI : MonoBehaviour
{
    [Header("요리 시작 확인")]
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("조리 중")]
    [SerializeField] private GameObject progressPanel;
    [Tooltip("왼쪽을 기준으로 가로로 늘어나는 막대")]
    [SerializeField] private RectTransform progressFill;

    [Header("요리 완성")]
    [SerializeField] private GameObject dishPanel;
    [SerializeField] private TMP_Text dishNameText;
    [SerializeField] private Button serveButton;
    [SerializeField] private Button laterButton;

    private Cauldron cauldron;

    public bool IsOpen => cauldron != null;

    private void Awake()
    {
        yesButton.onClick.AddListener(StartCooking);
        noButton.onClick.AddListener(Close);
        serveButton.onClick.AddListener(Serve);
        laterButton.onClick.AddListener(Close);

        ShowOnly(null);
    }

    private void OnDestroy()
    {
        UIFocus.Close(this);
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        if (progressPanel.activeSelf)
        {
            progressFill.localScale = new Vector3(cauldron.Progress, 1f, 1f);

            if (!cauldron.IsCooking)
                ShowDish();

            return;
        }

        if (UIFocus.IsTop(this) && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    public void Open(Cauldron target)
    {
        if (target.IsCooking)
            return;

        if (target.Dish == ItemType.None)
        {
            string reason = target.GetBlockedReason();

            if (reason != null)
            {
                GameHUD.ShowMessage(reason);
                UISoundPlayer.Play(UISoundType.Deny);
                return;
            }
        }

        cauldron = target;
        UIFocus.Open(this);

        if (target.Dish != ItemType.None)
            ShowDish();
        else
            ShowOnly(confirmPanel);
    }

    public void Close()
    {
        cauldron = null;
        ShowOnly(null);
        UIFocus.Close(this);
    }

    private void StartCooking()
    {
        if (!cauldron.StartCooking())
        {
            Close();
            return;
        }

        progressFill.localScale = new Vector3(0f, 1f, 1f);
        ShowOnly(progressPanel);
    }

    private void ShowDish()
    {
        dishNameText.text = ItemNames.Get(cauldron.Dish);
        ShowOnly(dishPanel);
    }

    private void Serve()
    {
        cauldron.ServeDish();
        Close();

        // 심사는 아직 없으므로 받았다는 대사만 보여준다.
        GameHUD.ShowMessage("어디 한번 먹어볼까..");
    }

    private void ShowOnly(GameObject panel)
    {
        confirmPanel.SetActive(panel == confirmPanel);
        progressPanel.SetActive(panel == progressPanel);
        dishPanel.SetActive(panel == dishPanel);
    }
}
