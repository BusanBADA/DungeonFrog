using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 이름이 정해진 요리의 조합법 목록. 내용은 Assets/Resources/UI/DishRecipes 에서 고친다.
/// 주문, 심사 화면, 도감, 요리 완성 창이 모두 이 목록의 이름과 그림을 쓴다.
/// 현자는 그림이 있는 조합법만 주문한다. Assets/Sprites/FOOD 에 정해진 이름의 그림 파일을 넣으면
/// DishImageSync가 연결하므로 따로 할 일이 없다. 예: 양배추 3 + 버섯 2는 DISH_VEGETABLE_MUSHROOM_3_2_SPR.png
/// </summary>
public class DishRecipes : ScriptableObject
{
    private const string ResourcePath = "UI/DishRecipes";
    private const string AlbumPrefix = "ALB_";

    [Serializable]
    public class Recipe
    {
        public string displayName;
        [Tooltip("도감에서 이름과 함께 보여 줄 설명. 없으면 비워 둔다.")]
        public string note;
        public ItemType main;
        [Range(1, 3)] public int mainCount;
        public ItemType sub;
        [Range(1, 3)] public int subCount;
        [Tooltip("비어 있으면 현자가 주문하지 않는다.")]
        public Sprite image;

        /// <summary>현자가 이 요리를 주문하는 스테이지. 메인과 서브 중 많은 쪽의 수로 정한다.</summary>
        public int Stage => Mathf.Max(mainCount, subCount);

        /// <summary>수량을 빼고 재료의 종류만으로 정해지는 요리.</summary>
        public ItemType Dish => CookingRecipeDatabase.TryGetDish(main, sub, out ItemType dish) ? dish : ItemType.None;

        /// <summary>저장에 쓰는 도감 키. 예: ALB_DISH_VEGETABLE_MUSHROOM_3_2</summary>
        public string Key => $"{AlbumData.FindDish(Dish).key}_{mainCount}_{subCount}";

        /// <summary>그림 파일의 이름(확장자 제외). 예: DISH_VEGETABLE_MUSHROOM_3_2_SPR</summary>
        public string ImageName => Key.Substring(AlbumPrefix.Length) + "_SPR";
    }

    [SerializeField] private Recipe[] recipes;

    public Recipe[] Recipes => recipes;

    public static DishRecipes Load()
    {
        DishRecipes list = Resources.Load<DishRecipes>(ResourcePath);

        if (list == null)
            Debug.LogError($"[DishRecipes] Resources/{ResourcePath} 가 없습니다.");

        return list;
    }

    /// <summary>
    /// 이번 스테이지에 현자가 주문할 요리. 그림이 있는 것 중에서 같은 확률로 뽑는다.
    /// 이번 스테이지의 요리가 없으면 그 아래 스테이지의 요리를 쓰고, 그것도 없으면 null.
    /// </summary>
    public Recipe PickOrder(int stage)
    {
        for (; stage > 0; stage--)
        {
            Recipe[] orderable = Array.FindAll(recipes, recipe => recipe.image != null && recipe.Stage == stage);

            if (orderable.Length > 0)
                return orderable[UnityEngine.Random.Range(0, orderable.Length)];

            Debug.LogWarning($"[DishRecipes] 스테이지 {stage}에 주문할 수 있는 요리가 없습니다.");
        }

        return null;
    }

    /// <summary>만든 요리와 종류, 개수가 모두 같은 조합법. 없으면 null.</summary>
    public static Recipe Find(ItemType dish, IReadOnlyList<ItemType> ingredients)
    {
        if (!CookingRecipeDatabase.TryGetIngredients(dish, out ItemType main, out ItemType sub))
            return null;

        int mainCount = ingredients.Count(item => item == main);
        int subCount = ingredients.Count(item => item == sub);

        return Array.Find(Load().recipes, recipe => recipe.main == main && recipe.sub == sub &&
            recipe.mainCount == mainCount && recipe.subCount == subCount);
    }

    /// <summary>
    /// 만든 요리의 이름. 목록에 없는 조합은 모두 잡탕이다 (CookingRecipeDatabase.Cook).
    /// 향신료를 넣었으면 뒤에 등급을 (하), (중), (상)으로 붙인다. 잡탕에는 붙이지 않는다.
    /// </summary>
    public static string GetName(ItemType dish, IReadOnlyList<ItemType> ingredients)
    {
        Recipe recipe = Find(dish, ingredients);
        string name = recipe != null ? recipe.displayName : ItemNames.Get(dish);
        return dish == ItemType.Dish_Mixed ? name : name + SpiceItems.GetDishSuffix(ingredients);
    }

    /// <summary>
    /// 만든 요리의 그림. 요리 그림을 화면에 보여 주는 곳은 모두 이 함수를 쓴다.
    /// 아직 전용 그림이 없는 요리와 잡탕은 도감의 그릇 그림과 그 위에 겹칠 토핑을 돌려준다.
    /// </summary>
    public static Sprite GetPicture(ItemType dish, IReadOnlyList<ItemType> ingredients, out Sprite topping)
    {
        Recipe recipe = Find(dish, ingredients);
        topping = null;

        if (recipe != null && recipe.image != null)
            return recipe.image;

        AlbumData.Dish entry = AlbumData.FindDish(dish);

        if (entry == null)
            return null;

        topping = entry.topping;
        return entry.icon;
    }

    /// <summary>만든 요리의 그림을 넣는다. 토핑은 그릇 위에 겹치고, 없는 그림은 숨긴다.</summary>
    public static void ShowPicture(ItemType dish, IReadOnlyList<ItemType> ingredients, Image plate, Image topping)
    {
        SetSprite(plate, GetPicture(dish, ingredients, out Sprite toppingSprite));
        SetSprite(topping, toppingSprite);
    }

    private static void SetSprite(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.enabled = sprite != null;
    }
}
