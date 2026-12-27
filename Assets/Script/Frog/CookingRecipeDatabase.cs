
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
    /// 메인과 서브가 각각 1개 이상인 재료로 만들어지는 요리. 같은 재료를 여러 개 넣는 것은 괜찮고,
    /// 메인이나 서브 중 하나라도 서로 다른 재료를 섞으면 잡탕이 된다.
    /// </summary>
    public static ItemType Cook(IEnumerable<ItemType> ingredients)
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

        return TryGetDish(main, sub, out ItemType dish) ? dish : ItemType.None;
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
