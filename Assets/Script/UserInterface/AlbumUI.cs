using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>재료와 음식 두 탭이 있는 도감 (기획서 6.2의 UI_ALBUM). 클릭이나 방향키로 항목을 고른다.
/// 항목이 칸보다 많으면 쪽을 나누고, 마우스 휠이나 방향키로 넘긴다.</summary>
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

    private class Entry
    {
        public string name;
        public string text;
        public bool unlocked;
        public Sprite icon;
        public Sprite topping;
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
    private List<Entry> entries;
    private bool showDishes;
    private int selected;
    private TMP_Text pageText;

    private int Page => selected / slots.Length;
    private int PageCount => (entries.Count - 1) / slots.Length + 1;

    protected override void Awake()
    {
        base.Awake();

        data = AlbumData.Load();
        pageText = CreatePageText();
        ingredientTab.onClick.AddListener(() => ShowTab(false));
        dishTab.onClick.AddListener(() => ShowTab(true));

        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].button.onClick.AddListener(() => Select(Page * slots.Length + index));
        }
    }

    // 쪽 번호 자리. 프리팹을 고치지 않게 실행할 때 음식 탭 오른쪽에 만든다.
    private TMP_Text CreatePageText()
    {
        RectTransform tab = (RectTransform)dishTab.transform;
        TMP_Text text = Instantiate(slots[0].label, tab.parent);
        text.name = "PageText";
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.Left;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = tab.anchorMin;
        rect.anchorMax = tab.anchorMax;
        rect.pivot = new Vector2(0f, tab.pivot.y);
        rect.sizeDelta = new Vector2(320f, tab.sizeDelta.y);
        rect.anchoredPosition = tab.anchoredPosition + new Vector2(tab.sizeDelta.x * (1f - tab.pivot.x) + 24f, 0f);
        return text;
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
        float scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;

        if (step == 0 && scroll != 0f)
            next = (Page + (scroll < 0f ? 1 : -1)) * slots.Length;
        else if (step == 0)
            return;

        if (next < 0 || next >= entries.Count)
            return;

        UISoundPlayer.Play(UISoundType.Focus);
        Select(next);
    }

    private void ShowTab(bool dishes)
    {
        showDishes = dishes;
        entries = dishes ? GetDishes() : data.Ingredients.Select(GetIngredient).ToList();
        ingredientTab.targetGraphic.color = dishes ? inactiveTabColor : activeTabColor;
        dishTab.targetGraphic.color = dishes ? activeTabColor : inactiveTabColor;

        Select(0);
    }

    private void Select(int index)
    {
        selected = index;
        ShowPage();

        Entry entry = entries[index];
        detailName.text = entry.unlocked ? entry.name : "";
        detailText.text = entry.unlocked ? entry.text : "";
        ShowIcons(entry, detailIcon, detailTopping);
    }

    private void ShowPage()
    {
        int first = Page * slots.Length;

        for (int i = 0; i < slots.Length; i++)
        {
            bool used = first + i < entries.Count;
            slots[i].button.gameObject.SetActive(used);

            if (!used)
                continue;

            Entry entry = entries[first + i];
            slots[i].label.text = entry.unlocked ? entry.name : "";
            slots[i].selectedMark.SetActive(first + i == selected);
            ShowIcons(entry, slots[i].icon, slots[i].topping);
        }

        pageText.text = PageCount > 1 ? $"{Page + 1} / {PageCount}  (휠로 넘기기)" : "";
    }

    private static Entry GetIngredient(AlbumData.Ingredient ingredient)
    {
        return new Entry
        {
            name = ingredient.displayName,
            text = DescribeIngredient(ingredient),
            unlocked = ingredient.unlockedFromStart || AlbumData.IsUnlocked(ingredient.key),
            icon = ingredient.icon,
        };
    }

    /// <summary>
    /// 그림이 있는 조합법을 먼저 보여 준다. 재료의 종류가 같은 조합법에 그림이 하나도 없으면
    /// 그 종류의 임시 그림을 대신 넣는다. 잡탕은 맨 뒤에 나온다.
    /// </summary>
    private List<Entry> GetDishes()
    {
        DishRecipes.Recipe[] recipes = DishRecipes.Load().Recipes.Where(recipe => recipe.image != null).ToArray();

        List<Entry> dishes = recipes.Select(recipe => new Entry
        {
            name = recipe.displayName,
            text = DescribeRecipe(recipe),
            unlocked = AlbumData.IsUnlocked(recipe.Key),
            icon = recipe.image,
        }).ToList();

        foreach (AlbumData.Dish dish in data.Dishes)
        {
            if (recipes.Any(recipe => recipe.Dish == dish.item))
                continue;

            dishes.Add(new Entry
            {
                name = ItemNames.Get(dish.item),
                text = DescribeDish(dish),
                unlocked = AlbumData.IsUnlocked(dish.key),
                icon = dish.icon,
                topping = dish.topping,
            });
        }

        return dishes;
    }

    // 열리지 않은 항목은 같은 그림을 어두운 단색으로 칠해 실루엣만 보여준다.
    private void ShowIcons(Entry entry, Image icon, Image topping)
    {
        Color color = entry.unlocked ? Color.white : silhouetteColor;

        ShowIcon(icon, entry.icon, color);
        ShowIcon(topping, entry.topping, color);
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

    private static string DescribeRecipe(DishRecipes.Recipe recipe)
    {
        string note = string.IsNullOrEmpty(recipe.note) ? "" : $"{recipe.note}\n";
        int spiceGrade = JudgeSettings.Load().GetMinSpiceGrade(recipe.Stage);
        string spice = spiceGrade == 0
            ? "향신료 1개 (없어도 됨)"
            : $"{ItemNames.Get(SpiceItems.FromGrade(spiceGrade))} 이상 1개";

        return $"{note}필요한 재료\n{ItemNames.Get(recipe.main)} {recipe.mainCount}개\n" +
            $"{ItemNames.Get(recipe.sub)} {recipe.subCount}개\n{spice}";
    }

    private static string DescribeDish(AlbumData.Dish dish)
    {
        if (dish.main == ItemType.None)
            return "필요한 재료\n서로 다른 재료를 섞어 조리";

        return $"필요한 재료\n{ItemNames.Get(dish.main)}\n{ItemNames.Get(dish.sub)}";
    }
}
