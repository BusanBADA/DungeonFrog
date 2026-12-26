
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
