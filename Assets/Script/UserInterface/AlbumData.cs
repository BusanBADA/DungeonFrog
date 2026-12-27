using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 도감에 나오는 재료 목록과, 전용 그림이 없는 음식의 임시 그림 (기획서 6.2).
/// 이름이 정해진 음식은 DishRecipes에 있다. 내용은 Assets/Resources/UI/AlbumData 에서 고친다.
/// 그림은 Assets/Sprites/FOOD 의 파일을 같은 이름으로 바꾸면 적용된다.
/// 해금 기록은 PlayerProfile에 저장되며 세이브 파일 3개가 함께 쓴다.
/// </summary>
public class AlbumData : ScriptableObject
{
    private const string ResourcePath = "UI/AlbumData";

    [Serializable]
    public class Ingredient
    {
        [Tooltip("저장에 쓰는 도감 키. 바꾸면 이미 해금한 기록과 이어지지 않는다.")]
        public string key;
        [Tooltip("게임에서 쓰는 재료")]
        public ItemType item;
        public string displayName;
        public string category;
        public string taste;
        public string source;
        public string effect;
        public bool unlockedFromStart;
        public Sprite icon;
    }

    [Serializable]
    public class Dish
    {
        [Tooltip("저장에 쓰는 도감 키. 바꾸면 이미 해금한 기록과 이어지지 않는다.")]
        public string key;
        public ItemType item;
        [Tooltip("잡탕처럼 정해진 재료가 없으면 None")]
        public ItemType main;
        public ItemType sub;
        [Tooltip("그릇까지 그린 요리 그림. 메인 토핑이 있으면 이 위에 겹친다.")]
        public Sprite icon;
        [Tooltip("그릇 위에 겹치는 메인 재료 그림. 요리 한 장에 다 그렸으면 비워 둔다.")]
        public Sprite topping;
    }

    [SerializeField] private Ingredient[] ingredients;
    [SerializeField] private Dish[] dishes;

    public Ingredient[] Ingredients => ingredients;
    public Dish[] Dishes => dishes;

    public static AlbumData Load()
    {
        AlbumData data = Resources.Load<AlbumData>(ResourcePath);

        if (data == null)
            Debug.LogError($"[AlbumData] Resources/{ResourcePath} 가 없습니다.");

        return data;
    }

    public static bool IsUnlocked(string key)
    {
        return PlayerProfile.Data.album.Contains(key);
    }

    /// <summary>요리의 도감 항목. 없으면 null.</summary>
    public static Dish FindDish(ItemType item)
    {
        AlbumData data = Load();
        return data != null ? Array.Find(data.dishes, entry => entry.item == item) : null;
    }

    /// <summary>재료의 아이콘. 없으면 null.</summary>
    public static Sprite FindIngredientIcon(ItemType item)
    {
        AlbumData data = Load();
        return data != null ? Array.Find(data.ingredients, entry => entry.item == item)?.icon : null;
    }

    /// <summary>재료를 처음 보았을 때 부른다. 이미 해금했으면 아무 일도 하지 않는다.</summary>
    public static void UnlockIngredient(ItemType item)
    {
        AlbumData data = Load();
        Unlock(data != null ? Array.Find(data.ingredients, entry => entry.item == item)?.key : null);
    }

    /// <summary>음식을 처음 만들었을 때 부른다. 이미 해금했으면 아무 일도 하지 않는다.</summary>
    public static void UnlockDish(ItemType item, IReadOnlyList<ItemType> ingredients)
    {
        Unlock(DishRecipes.Find(item, ingredients)?.Key ?? FindDish(item)?.key);
    }

    private static void Unlock(string key)
    {
        if (key == null || IsUnlocked(key))
            return;

        PlayerProfile.Data.album.Add(key);
        PlayerProfile.Save();
    }
}
