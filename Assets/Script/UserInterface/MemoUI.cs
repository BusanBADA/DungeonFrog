using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 주운 메모를 한 장씩 크게 보여 주는 창. 양옆 화살표나 좌우 방향키로 넘기고, X 버튼이나 Esc로 닫는다.
/// 글은 Assets/Resources/UI/MemoTexts, 위치와 크기는 Assets/Resources/Prefabs/UI/MemoUI 에서 고친다.
/// </summary>
public class MemoUI : MenuWindow
{
    private const string PrefabPath = "Prefabs/UI/MemoUI";

    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text dateText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text pageText;

    /// <summary>메모 창을 열 때마다 부른다.</summary>
    public static event Action Opened;

    /// <summary>마지막 장이 화면에 나올 때마다 부른다.</summary>
    public static event Action LastPageShown;

    /// <summary>메모 창을 닫을 때마다 부른다.</summary>
    public static event Action Closed;

    private static MemoUI instance;

    private MemoTexts texts;
    private int page;

    /// <summary>메모 창을 첫 장부터 연다. 창은 처음 열 때 만들어지므로 씬에 직접 넣지 않는다.</summary>
    public static void Show()
    {
        if (instance == null)
        {
            MemoUI prefab = Resources.Load<MemoUI>(PrefabPath);

            if (prefab == null)
            {
                Debug.LogError($"[MemoUI] Resources/{PrefabPath} 가 없습니다.");
                return;
            }

            instance = Instantiate(prefab);
        }

        instance.Open();
    }

    protected override void Awake()
    {
        base.Awake();

        texts = MemoTexts.Load();
        titleText.text = texts.Title;
        previousButton.onClick.AddListener(() => Turn(-1));
        nextButton.onClick.AddListener(() => Turn(1));
    }

    protected override void OnOpened()
    {
        UISoundPlayer.Play(UISoundType.AlbumOpen);
        ShowPage(0);
        Opened?.Invoke();
    }

    protected override void OnClosed()
    {
        Closed?.Invoke();
    }

    protected override void Update()
    {
        base.Update();

        if (!IsOpen || !UIFocus.IsTop(this) || Keyboard.current == null)
            return;

        if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
            Turn(1);
        else if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
            Turn(-1);
    }

    // 넘기는 소리와 겹치지 않게 화살표에는 버튼 클릭음을 따로 붙이지 않는다.
    private void Turn(int step)
    {
        int next = page + step;

        if (next < 0 || next >= texts.Count)
            return;

        UISoundPlayer.Play(UISoundType.AlbumOpen);
        ShowPage(next);
    }

    // 한글은 낱말 중간에서도 줄이 바뀌므로, 띄어쓰기에서만 바뀌게 낱말마다 묶는다.
    private static string KeepWords(string text)
    {
        return Regex.Replace(text, @"\S+", "<nobr>$0</nobr>");
    }

    private void ShowPage(int index)
    {
        page = index;
        dateText.text = texts.GetPage(page).date;
        bodyText.text = KeepWords(texts.GetPage(page).text);
        pageText.text = $"{page + 1} / {texts.Count}";

        // 첫 장과 마지막 장에서는 더 넘길 수 없는 쪽 화살표가 흐려지고 눌리지 않는다.
        previousButton.interactable = page > 0;
        nextButton.interactable = page < texts.Count - 1;

        if (page == texts.Count - 1)
            LastPageShown?.Invoke();
    }
}
