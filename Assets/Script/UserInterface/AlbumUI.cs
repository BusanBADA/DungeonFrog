using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>재료와 음식 두 탭이 있는 도감 (기획서 6.2의 UI_ALBUM). 클릭이나 방향키로 항목을 고른다.</summary>
public class AlbumUI : MenuWindow
{
    [Serializable]
    private struct Slot
    {
        public Button button;
        public Image icon;
        public Image topping;
        public TMP_Text label;
        public GameObject selectedMark;
    }

    [SerializeField] private Button ingredientTab;
    [SerializeField] private Button dishTab;
    [SerializeField] private Slot[] slots;
    [Tooltip("한 줄에 놓인 칸 수. 위아래 방향키에 쓴다.")]
    [SerializeField, Min(1)] private int columns = 5;

    [Header("선택한 항목")]
    [SerializeField] private Image detailIcon;
    [SerializeField] private Image detailTopping;
    [SerializeField] private TMP_Text detailName;
    [SerializeField] private TMP_Text detailText;

    [Header("색")]
    [SerializeField] private Color activeTabColor = Color.white;
    [SerializeField] private Color inactiveTabColor = Color.gray;
    [Tooltip("아직 열리지 않은 항목의 실루엣 색")]
    [SerializeField] private Color silhouetteColor = Color.black;

    private AlbumData data;
    private bool showDishes;
    private int selected;

    private int EntryCount => showDishes ? data.Dishes.Length : data.Ingredients.Length;

    protected override void Awake()
    {
        base.Awake();

        data = AlbumData.Load();
        ingredientTab.onClick.AddListener(() => ShowTab(false));
        dishTab.onClick.AddListener(() => ShowTab(true));

        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].button.onClick.AddListener(() => Select(index));
        }
    }

    protected override void OnOpened()
    {
        UISoundPlayer.Play(UISoundType.AlbumOpen);
        ShowTab(showDishes);
    }

    protected override void Update()
    {
        base.Update();

        if (!IsOpen || Keyboard.current == null)
            return;

        int step =
            Keyboard.current.rightArrowKey.wasPressedThisFrame ? 1 :
            Keyboard.current.leftArrowKey.wasPressedThisFrame ? -1 :
            Keyboard.current.downArrowKey.wasPressedThisFrame ? columns :
            Keyboard.current.upArrowKey.wasPressedThisFrame ? -columns : 0;

        int next = selected + step;

        if (step == 0 || next < 0 || next >= EntryCount)
            return;

        UISoundPlayer.Play(UISoundType.Focus);
        Select(next);
    }

    private void ShowTab(bool dishes)
    {
        showDishes = dishes;
        ingredientTab.targetGraphic.color = dishes ? inactiveTabColor : activeTabColor;
        dishTab.targetGraphic.color = dishes ? activeTabColor : inactiveTabColor;

        for (int i = 0; i < slots.Length; i++)
        {
            bool used = i < EntryCount;
            slots[i].button.gameObject.SetActive(used);

            if (!used)
                continue;

            GetEntry(i, out string name, out bool unlocked);
            slots[i].label.text = unlocked ? name : "";
            ShowIcons(i, unlocked, slots[i].icon, slots[i].topping);
        }

        Select(0);
    }

    private void Select(int index)
    {
        selected = index;

        for (int i = 0; i < slots.Length; i++)
            slots[i].selectedMark.SetActive(i == index);

        GetEntry(index, out string name, out bool unlocked);
        detailName.text = unlocked ? name : "";
        ShowIcons(index, unlocked, detailIcon, detailTopping);

        if (!unlocked)
            detailText.text = "";
        else if (showDishes)
            detailText.text = DescribeDish(data.Dishes[index]);
        else
            detailText.text = DescribeIngredient(data.Ingredients[index]);
    }

    private void GetEntry(int index, out string name, out bool unlocked)
    {
        if (showDishes)
        {
            AlbumData.Dish dish = data.Dishes[index];
            name = ItemNames.Get(dish.item);
            unlocked = AlbumData.IsUnlocked(dish.key);
        }
        else
        {
            AlbumData.Ingredient ingredient = data.Ingredients[index];
            name = ingredient.displayName;
            unlocked = ingredient.unlockedFromStart || AlbumData.IsUnlocked(ingredient.key);
        }
    }

    // 열리지 않은 항목은 같은 그림을 어두운 단색으로 칠해 실루엣만 보여준다.
    private void ShowIcons(int index, bool unlocked, Image icon, Image topping)
    {
        Color color = unlocked ? Color.white : silhouetteColor;

        ShowIcon(icon, showDishes ? data.Dishes[index].icon : data.Ingredients[index].icon, color);
        ShowIcon(topping, showDishes ? data.Dishes[index].topping : null, color);
    }

    // 그림이 아직 없는 항목은 빈칸으로 둔다.
    private static void ShowIcon(Image image, Sprite sprite, Color color)
    {
        image.enabled = sprite != null;
        image.sprite = sprite;
        image.color = color;
    }

    private static string DescribeIngredient(AlbumData.Ingredient ingredient)
    {
        string text = $"종류: {ingredient.category}\n맛: {ingredient.taste}\n획득처: {ingredient.source}";

        return string.IsNullOrEmpty(ingredient.effect) ? text : $"{text}\n먹으면: {ingredient.effect}";
    }

    private static string DescribeDish(AlbumData.Dish dish)
    {
        if (dish.main == ItemType.None)
            return "필요한 재료\n서로 다른 재료를 섞어 조리";

        int count = SaveSystem.CurrentStage;
        string spice = count == 1 ? "향신료 1개 (없어도 됨)" : "향신료 1개";
        return $"필요한 재료\n{ItemNames.Get(dish.main)} {count}개\n{ItemNames.Get(dish.sub)} {count}개\n{spice}";
    }
}
