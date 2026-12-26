
using UnityEngine;

public class Cauldron : MonoBehaviour
{
    [Header("Cooking Settings")]
    [SerializeField] private WorldItem dishPrefab;

    [Header("Dish Spawn")]
    [SerializeField] private Transform dishSpawnPoint;

    public bool TryCook(
        PlayerInventory inventory,
        ItemType mainIngredient,
        ItemType subIngredient)
    {
        if (inventory == null)
        {
            Debug.LogWarning("[Cauldron] Inventory가 없습니다.");
            return false;
        }

        if (!CookingRecipeDatabase.IsMainIngredient(mainIngredient))
        {
            Debug.LogWarning("[Cauldron] 올바른 주재료가 아닙니다.");
            return false;
        }

        if (!CookingRecipeDatabase.IsSubIngredient(subIngredient))
        {
            Debug.LogWarning("[Cauldron] 올바른 부재료가 아닙니다.");
            return false;
        }

        if (!CookingRecipeDatabase.TryGetDish(
            mainIngredient,
            subIngredient,
            out ItemType dish))
        {
            Debug.LogWarning("[Cauldron] 요리법을 찾을 수 없습니다.");
            return false;
        }

        if (!inventory.HasItem(mainIngredient) ||
            !inventory.HasItem(subIngredient))
        {
            Debug.Log("[Cauldron] 재료가 부족합니다.");
            return false;
        }

        if (dishPrefab == null || dishSpawnPoint == null)
        {
            Debug.LogError(
                "[Cauldron] Dish Prefab 또는 Spawn Point가 없습니다."
            );
            return false;
        }

        // 요리 결과물 생성
        WorldItem worldDish = Instantiate(
            dishPrefab,
            dishSpawnPoint.position,
            Quaternion.identity
        );

        worldDish.Initialize(dish, 1, 0.5f);

        // 재료 소비
        inventory.RemoveItem(mainIngredient, 1);
        inventory.RemoveItem(subIngredient, 1);

        Debug.Log(
            $"[Cauldron] 요리 완성! {mainIngredient} + " +
            $"{subIngredient} = {dish}"
        );

        return true;
    }
}
