using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보관대에서 옮긴 재료로 요리한다. 넣은 재료는 다시 꺼낼 수 없다.
/// 완성된 요리는 인벤토리가 아니라 가마솥의 요리 칸 1개에 들어간다.
/// </summary>
public class Cauldron : MonoBehaviour, IInteractable
{
    [Tooltip("조리 시간(초). 기획서는 3~5초")]
    [SerializeField, Min(0f)] private float cookingTime = 4f;

    [Tooltip("가마솥을 조준하고 F를 눌렀을 때 재료를 가져올 보관대")]
    [SerializeField] private Storage storage;

    private readonly List<ItemType> contents = new List<ItemType>();

    private AudioSource boilSource;

    public IReadOnlyList<ItemType> Contents => contents;

    /// <summary>완성된 요리. 없으면 None.</summary>
    public ItemType Dish { get; private set; } = ItemType.None;

    public Storage Storage => storage;

    public bool IsCooking { get; private set; }

    /// <summary>조리 진행도(0~1)</summary>
    public float Progress { get; private set; }

    /// <summary>현자에게 요리를 바쳤을 때. 심사 기능이 생기면 여기에 연결한다.</summary>
    public event Action<ItemType> OnDishServed;

    private void Start()
    {
        contents.AddRange(StageRetry.TakeCauldronItems());
    }

    public string GetPrompt()
    {
        if (IsCooking)
            return null;

        if (Dish != ItemType.None)
            return "E - 완성된 요리 보기";

        string prompt = contents.Count == 0
            ? "E - 요리하기"
            : $"E - 요리하기 ({DescribeContents()})";

        if (storage != null && storage.Selected != null)
            prompt += $"\nF - {ItemNames.Get(storage.Selected.Item)} 넣기";

        return prompt;
    }

    public void Interact(PlayerFrogInteractor player)
    {
        if (player.CookingUI != null)
            player.CookingUI.Open(this);
    }

    public bool AddIngredient(ItemType item)
    {
        if (IsCooking ||
            !CookingRecipeDatabase.IsMainIngredient(item) &&
            !CookingRecipeDatabase.IsSubIngredient(item))
            return false;

        contents.Add(item);
        GameSoundPlayer.PlayAt(GameSound.CookAdd, transform.position);
        return true;
    }

    /// <summary>지금 조리할 수 없는 이유. 조리할 수 있으면 null.</summary>
    public string GetBlockedReason()
    {
        if (contents.Count == 0)
            return "재료가 없군. 나중에 다시 시도하거라";

        bool hasMain = contents.Exists(CookingRecipeDatabase.IsMainIngredient);
        bool hasSub = contents.Exists(CookingRecipeDatabase.IsSubIngredient);

        if (!hasMain)
            return "가마솥에 메인 재료가 없습니다.";

        return hasSub ? null : "가마솥에 서브 재료가 없습니다.";
    }

    public bool StartCooking()
    {
        if (IsCooking || Dish != ItemType.None || GetBlockedReason() != null)
            return false;

        ItemType dish = CookingRecipeDatabase.Cook(contents);
        contents.Clear();

        StartCoroutine(CookRoutine(dish));
        return true;
    }

    private IEnumerator CookRoutine(ItemType dish)
    {
        IsCooking = true;
        GameSoundPlayer.PlayAt(GameSound.Cook, transform.position);
        PlayBoilLoop();

        for (float elapsed = 0f; elapsed < cookingTime; elapsed += Time.deltaTime)
        {
            Progress = elapsed / cookingTime;
            yield return null;
        }

        Progress = 1f;
        Dish = dish;
        IsCooking = false;
        AlbumData.UnlockDish(dish);

        if (boilSource != null)
            boilSource.Stop();

        GameSoundPlayer.PlayAt(GameSound.CookDone, transform.position);
    }

    /// <summary>조리하는 동안 끓는 소리를 반복한다.</summary>
    private void PlayBoilLoop()
    {
        if (boilSource == null)
        {
            GameSoundSettings settings = GameSoundSettings.Load();

            if (settings == null)
                return;

            boilSource = gameObject.AddComponent<AudioSource>();
            GameSoundPlayer.SetUpWorldSource(boilSource);
            boilSource.loop = true;
            boilSource.clip = settings.CookBoil;
            boilSource.outputAudioMixerGroup = settings.ObjectsOutput;
        }

        boilSource.Play();
    }

    /// <summary>완성된 요리를 현자에게 바친다.</summary>
    public bool ServeDish()
    {
        if (Dish == ItemType.None)
            return false;

        ItemType served = Dish;
        Dish = ItemType.None;

        GameSoundPlayer.PlayAt(GameSound.Serve, transform.position);

        Debug.Log($"[Cauldron] 현자에게 바친 요리: {ItemNames.Get(served)}");
        OnDishServed?.Invoke(served);
        return true;
    }

    private string DescribeContents()
    {
        List<string> parts = new List<string>();

        foreach (ItemType item in contents)
        {
            string part = ItemNames.Get(item);

            if (parts.Exists(existing => existing.StartsWith(part + " ")))
                continue;

            parts.Add($"{part} {contents.FindAll(other => other == item).Count}");
        }

        return string.Join(", ", parts);
    }
}
