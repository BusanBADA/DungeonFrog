public enum ItemType
{
    None,

    // 주재료
    MainIngredient_A,
    MainIngredient_B,
    MainIngredient_C,

    // 부재료
    SubIngredient_A,
    SubIngredient_B,
    SubIngredient_C,

    // 요리 결과물
    Dish_AA,
    Dish_AB,
    Dish_AC,

    Dish_BA,
    Dish_BB,
    Dish_BC,

    Dish_CA,
    Dish_CB,
    Dish_CC,

    // 한 범주에 서로 다른 재료를 섞은 요리
    Dish_Mixed,

    // 향신료 (하급, 중급, 고급). 저장된 번호가 밀리지 않게 새 항목은 맨 뒤에 붙인다.
    Spice_1,
    Spice_2,
    Spice_3
}