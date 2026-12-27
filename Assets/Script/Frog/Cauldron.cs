using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보관대에서 옮긴 재료로 요리한다. 넣은 재료는 다시 꺼낼 수 없다.
/// 완성된 요리는 인벤토리가 아니라 가마솥의 요리 칸 1개에 들어가며, 손에 들고 현자에게 가져가 바친다.
/// </summary>
public class Cauldron : MonoBehaviour, IInteractable
{
    [Tooltip("조리 시간(초). 기획서는 3~5초")]
    [SerializeField, Min(0f)] private float cookingTime = 4f;

    [Tooltip("가마솥을 조준하고 F를 눌렀을 때 재료를 가져올 보관대")]
    [SerializeField] private Storage storage;

    private readonly List<ItemType> contents = new List<ItemType>();

    // 완성된 요리에 들어간 재료. 심사에서 종류와 수를 셀 때 쓴다.
    private readonly List<ItemType> dishIngredients = new List<ItemType>();

    private AudioSource boilSource;
    private CauldronEffects effects;

    public IReadOnlyList<ItemType> Contents => contents;

    /// <summary>완성된 요리. 없으면 None.</summary>
    public ItemType Dish { get; private set; } = ItemType.None;

    /// <summary>완성된 요리를 플레이어가 손에 들고 있는지. 요리는 바칠 때까지 Dish에 남아 있다.</summary>
    public bool IsDishHeld { get; private set; }

    /// <summary>지금 요리에 넣은 재료. 조리를 시작할 때 정해지고 다음 조리까지 남는다.</summary>
    public IReadOnlyList<ItemType> DishIngredients => dishIngredients;

    public Storage Storage => storage;

    public bool IsCooking { get; private set; }

    /// <summary>조리 진행도(0~1)</summary>
    public float Progress { get; private set; }

    /// <summary>현자에게 요리를 바쳤을 때. JudgeUI가 심사를 시작한다.</summary>
    public event Action<ItemType> OnDishServed;

    private void Awake()
    {
        effects = GetComponent<CauldronEffects>();
    }

    private void Start()
    {
        contents.AddRange(StageRetry.TakeCauldronItems());
    }

    public string GetPrompt()
    {
        if (IsCooking)
            return null;

        if (IsDishHeld)
            return "E - 요리 내려놓기";

        if (Dish != ItemType.None)
            return "E - 완성된 요리 보기";

        string prompt = contents.Count == 0
            ? "E - 요리하기"
            : $"E - 요리하기 ({Describe(contents)})";

        if (storage != null && storage.Selected != null)
            prompt += $"\nF - {ItemNames.Get(storage.Selected.Item)} 넣기";

        return prompt;
    }

    public void Interact(PlayerFrogInteractor player)
    {
        if (IsDishHeld)
        {
            IsDishHeld = false;
            GameSoundPlayer.PlayAt(GameSound.Serve, transform.position);
            return;
        }

        if (player.CookingUI != null)
            player.CookingUI.Open(this);
    }

    /// <summary>재료를 넣을 수 없는 이유. 넣을 수 있으면 null. 향신료는 요리마다 1개만 넣는다.</summary>
    public string GetRefusal(ItemType item)
    {
        bool isSpice = SpiceItems.IsSpice(item);

        if (IsCooking || !isSpice &&
            !CookingRecipeDatabase.IsMainIngredient(item) &&
            !CookingRecipeDatabase.IsSubIngredient(item))
            return "지금은 가마솥에 넣을 수 없습니다.";

        return isSpice && contents.Exists(SpiceItems.IsSpice) ? "향신료는 1개만 넣을 수 있습니다." : null;
    }

    /// <summary>재료를 넣는다. visual을 주면 그 모양이 가마솥으로 날아 들어간 뒤 소리가 난다.</summary>
    public bool AddIngredient(ItemType item, GameObject visual = null)
    {
        if (GetRefusal(item) != null)
            return false;

        contents.Add(item);

        if (effects != null && visual != null)
            effects.ThrowIn(visual, PlayAddSound);
        else
            PlayAddSound();

        return true;
    }

    private void PlayAddSound()
    {
        GameSoundPlayer.PlayAt(GameSound.CookAdd, transform.position);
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
        dishIngredients.Clear();
        dishIngredients.AddRange(contents);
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
        AlbumData.UnlockDish(dish, dishIngredients);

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

    /// <summary>완성된 요리를 손에 든다. 그림은 HeldDishView가 보여 준다.</summary>
    public bool TakeDish()
    {
        if (Dish == ItemType.None || IsDishHeld)
            return false;

        IsDishHeld = true;
        GameSoundPlayer.Play(GameSound.StorageTake);
        return true;
    }

    /// <summary>손에 든 요리를 현자에게 바친다.</summary>
    public bool ServeDish()
    {
        if (!IsDishHeld)
            return false;

        ItemType served = Dish;
        Dish = ItemType.None;
        IsDishHeld = false;

        GameSoundPlayer.Play(GameSound.Serve);

        Debug.Log($"[Cauldron] 현자에게 바친 요리: {DishRecipes.GetName(served, dishIngredients)}");
        OnDishServed?.Invoke(served);
        return true;
    }

    /// <summary>"고기 2, 버섯 1"처럼 재료와 수를 적는다.</summary>
    public static string Describe(IReadOnlyList<ItemType> items)
    {
        List<ItemType> kinds = new List<ItemType>();
        List<int> counts = new List<int>();

        foreach (ItemType item in items)
        {
            int index = kinds.IndexOf(item);

            if (index >= 0)
            {
                counts[index]++;
                continue;
            }

            kinds.Add(item);
            counts.Add(1);
        }

        List<string> parts = new List<string>();

        for (int i = 0; i < kinds.Count; i++)
            parts.Add($"{ItemNames.Get(kinds[i])} {counts[i]}");

        return string.Join(", ", parts);
    }
}
