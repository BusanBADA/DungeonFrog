/// <summary>
/// 재료와 요리의 표시 이름(기획서 4.1, 4.2). ItemType의 A/B/C가 무엇인지는 여기에서 정한다.
/// 메인 A 양배추, B 생선, C 고기 / 서브 A 버섯, B 조개, C 고추
/// </summary>
public static class ItemNames
{
    public static string Get(ItemType item)
    {
        switch (item)
        {
            case ItemType.MainIngredient_A: return "양배추";
            case ItemType.MainIngredient_B: return "생선";
            case ItemType.MainIngredient_C: return "고기";

            case ItemType.SubIngredient_A: return "버섯";
            case ItemType.SubIngredient_B: return "조개";
            case ItemType.SubIngredient_C: return "고추";

            case ItemType.Dish_AA: return "달달한 버섯 양배추 크림스튜";
            case ItemType.Dish_AB: return "짭짤한 조개 파스타";
            case ItemType.Dish_AC: return "매콤한 고추 양배추 덮밥";

            case ItemType.Dish_BA: return "달달한 버섯 생선 크림스튜";
            case ItemType.Dish_BB: return "짭짤한 조개 생선 파스타";
            case ItemType.Dish_BC: return "매콤한 고추 생선 덮밥";

            case ItemType.Dish_CA: return "달달한 버섯 고기 크림스튜";
            case ItemType.Dish_CB: return "짭짤한 조개 고기 파스타";
            case ItemType.Dish_CC: return "매콤한 고추 고기 덮밥";

            case ItemType.Dish_Mixed: return "잡탕";

            default: return item.ToString();
        }
    }
}
