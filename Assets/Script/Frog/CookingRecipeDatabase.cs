
using System.Collections.Generic;

public static class CookingRecipeDatabase
{
    private static readonly Dictionary<(ItemType, ItemType), ItemType> recipes =
        new Dictionary<(ItemType, ItemType), ItemType>
        {
            { (ItemType.MainIngredient_A, ItemType.SubIngredient_A), ItemType.Dish_AA },
            { (ItemType.MainIngredient_A, ItemType.SubIngredient_B), ItemType.Dish_AB },
            { (ItemType.MainIngredient_A, ItemType.SubIngredient_C), ItemType.Dish_AC },

            { (ItemType.MainIngredient_B, ItemType.SubIngredient_A), ItemType.Dish_BA },
            { (ItemType.MainIngredient_B, ItemType.SubIngredient_B), ItemType.Dish_BB },
            { (ItemType.MainIngredient_B, ItemType.SubIngredient_C), ItemType.Dish_BC },

            { (ItemType.MainIngredient_C, ItemType.SubIngredient_A), ItemType.Dish_CA },
            { (ItemType.MainIngredient_C, ItemType.SubIngredient_B), ItemType.Dish_CB },
            { (ItemType.MainIngredient_C, ItemType.SubIngredient_C), ItemType.Dish_CC }
        };

    public static bool TryGetDish(
        ItemType mainIngredient,
        ItemType subIngredient,
        out ItemType dish)
    {
        return recipes.TryGetValue(
            (mainIngredient, subIngredient),
            out dish
        );
    }

    /// <summary>요리에 들어가는 메인과 서브. 잡탕처럼 정해진 재료가 없으면 false.</summary>
    public static bool TryGetIngredients(
        ItemType dish,
        out ItemType mainIngredient,
        out ItemType subIngredient)
    {
        foreach (KeyValuePair<(ItemType, ItemType), ItemType> recipe in recipes)
        {
            if (recipe.Value != dish)
                continue;

            (mainIngredient, subIngredient) = recipe.Key;
            return true;
        }

        mainIngredient = ItemType.None;
        subIngredient = ItemType.None;
        return false;
    }

    /// <summary>
    /// 메인과 서브가 각각 1개 이상인 재료로 만들어지는 요리. 종류와 개수가 조합법 목록(DishRecipes)에
    /// 있는 것과 정확히 같아야 그 요리가 되고, 나머지는 모두 잡탕이 된다. 향신료는 따지지 않는다.
    /// </summary>
    public static ItemType Cook(IReadOnlyList<ItemType> ingredients)
    {
        ItemType main = ItemType.None;
        ItemType sub = ItemType.None;

        foreach (ItemType item in ingredients)
        {
            if (IsMainIngredient(item))
            {
                if (main != ItemType.None && main != item)
                    return ItemType.Dish_Mixed;

                main = item;
            }
            else if (IsSubIngredient(item))
            {
                if (sub != ItemType.None && sub != item)
                    return ItemType.Dish_Mixed;

                sub = item;
            }
        }

        if (!TryGetDish(main, sub, out ItemType dish))
            return ItemType.None;

        return DishRecipes.Find(dish, ingredients) != null ? dish : ItemType.Dish_Mixed;
    }

    public static bool IsMainIngredient(ItemType item)
    {
        return item == ItemType.MainIngredient_A ||
               item == ItemType.MainIngredient_B ||
               item == ItemType.MainIngredient_C;
    }

    public static bool IsSubIngredient(ItemType item)
    {
        return item == ItemType.SubIngredient_A ||
               item == ItemType.SubIngredient_B ||
               item == ItemType.SubIngredient_C;
    }
}
