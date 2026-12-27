using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// 화면 왼쪽 맨 아래에 항상 떠 있는 미션 창 (기획서 2.2의 UI_CHECKLIST).
/// 문구는 MissionTexts에 있고, 끝낸 일은 지금 게임 상태를 보고 표시한다.
/// </summary>
public class MissionUI : MonoBehaviour
{
    private const float CheckInterval = 0.2f;

    [SerializeField] private MissionTexts texts;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;

    [Header("색")]
    [SerializeField] private Color currentColor = Color.white;
    [SerializeField] private Color doneColor = Color.gray;

    private readonly Dictionary<ItemType, int> counts = new Dictionary<ItemType, int>();
    private readonly StringBuilder builder = new StringBuilder();

    private FrogDialogueUI dialogue;
    private PlayerInventory inventory;
    private Storage storage;
    private Cauldron cauldron;
    private Frog frog;
    private JudgeSettings judge;
    private CanvasGroup group;

    private bool hasTalked;
    private bool hasServed;
    private int totalItems;
    private int doneSteps = -1;
    private bool foundCurrent;
    private float nextCheckTime;

    private void Awake()
    {
        judge = JudgeSettings.Load();
        group = gameObject.AddComponent<CanvasGroup>();
    }

    private void LateUpdate()
    {
        group.alpha = FrogDialogueUI.IsShowing ? 0f : 1f; // 큰 대화창과 겹친다.
    }

    private void OnDestroy()
    {
        if (cauldron != null)
            cauldron.OnDishServed -= HandleDishServed;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheckTime)
            return;

        nextCheckTime = Time.unscaledTime + CheckInterval;

        FindTargets();
        CountItems();
        Refresh();
    }

    // 플레이어와 방은 씬이 열린 뒤에 만들어지므로 찾을 때까지 계속 찾는다.
    private void FindTargets()
    {
        if (dialogue == null)
            dialogue = FindFirstObjectByType<FrogDialogueUI>();

        if (inventory == null)
            inventory = FindFirstObjectByType<PlayerInventory>();

        if (storage == null)
            storage = FindFirstObjectByType<Storage>();

        if (frog == null)
            frog = FindFirstObjectByType<Frog>();

        if (cauldron == null)
        {
            cauldron = FindFirstObjectByType<Cauldron>();

            if (cauldron != null)
                cauldron.OnDishServed += HandleDishServed;
        }
    }

    private void HandleDishServed(ItemType dish)
    {
        hasServed = true;
    }

    /// <summary>인벤토리, 보관대, 가마솥의 재료를 모두 센다.</summary>
    private void CountItems()
    {
        counts.Clear();

        if (inventory != null)
        {
            for (int i = 0; i < PlayerInventory.MaxSlots; i++)
                Count(inventory.GetItemAt(i));
        }

        if (storage != null)
        {
            foreach (StorageSlot slot in storage.Slots)
                Count(slot.Item);
        }

        if (cauldron != null)
        {
            foreach (ItemType item in cauldron.Contents)
                Count(item);
        }

        int total = 0;

        foreach (int count in counts.Values)
            total += count;

        // 요리를 바친 뒤 재료를 새로 얻으면 다음 요리를 시작한 것으로 본다.
        if (total > totalItems)
            hasServed = false;

        totalItems = total;
    }

    private void Count(ItemType item)
    {
        if (item == ItemType.None)
            return;

        counts.TryGetValue(item, out int count);
        counts[item] = count + 1;
    }

    private void Refresh()
    {
        if (dialogue != null && dialogue.IsDialogueOpen)
            hasTalked = true;

        int stage = SaveSystem.CurrentStage;
        int neededMain = frog != null ? frog.RequestedMainCount : stage;
        int neededSub = frog != null ? frog.RequestedSubCount : stage;

        int neededSpice = judge != null ? judge.GetMinSpiceGrade(stage) : 0;

        bool isCooked = hasServed || cauldron != null && cauldron.Dish != ItemType.None;
        bool isFilled = isCooked || cauldron != null &&
            (cauldron.IsCooking || CountInCauldron(true) >= neededMain && CountInCauldron(false) >= neededSub &&
                SpiceItems.FindGrade(cauldron.Contents) >= neededSpice);

        // 요리에 쓴 재료도 모은 것으로 센다.
        int mainCount = isFilled ? neededMain : Mathf.Min(neededMain, GetHighestCount(true));
        int subCount = isFilled ? neededSub : Mathf.Min(neededSub, GetHighestCount(false));

        bool hasSpice = FindSpiceGrade(isCooked) >= Mathf.Max(1, neededSpice);

        builder.Clear();
        builder.AppendFormat(texts.request, neededMain, neededSub).Append('\n');

        int done = 0;
        foundCurrent = false;

        done += AddStep(texts.talk, hasTalked);
        done += AddStep(string.Format(texts.mainIngredient, mainCount, neededMain), mainCount >= neededMain);
        done += AddStep(string.Format(texts.subIngredient, subCount, neededSub), subCount >= neededSub);
        done += AddSpiceStep(neededSpice, hasSpice);
        done += AddStep(texts.fillCauldron, isFilled);
        done += AddStep(texts.cook, isCooked);
        done += AddStep(texts.serve, hasServed);

        if (hasServed)
            builder.Append('\n').Append(texts.served);

        titleText.text = string.Format(texts.title, stage);
        bodyText.text = builder.ToString();

        if (doneSteps >= 0 && done > doneSteps)
            UISoundPlayer.Play(UISoundType.ChecklistTick);

        doneSteps = done;
    }

    /// <summary>할 일 한 줄. 아직 끝내지 않은 첫 줄은 지금 할 일로 강조한다. 끝냈으면 1을 돌려준다.</summary>
    private int AddStep(string text, bool isDone)
    {
        if (isDone)
        {
            AddLine("● ", text, doneColor);
            return 1;
        }

        AddLine(foundCurrent ? "○ " : "→ ", text, foundCurrent ? (Color?)null : currentColor);
        foundCurrent = true;
        return 0;
    }

    /// <summary>향신료 찾기 한 줄. 통과에 필요 없는 스테이지에서는 지금 할 일로 강조하지 않는다.</summary>
    private int AddSpiceStep(int neededGrade, bool isDone)
    {
        int count = isDone ? 1 : 0;

        if (neededGrade > 0)
        {
            string lowest = ItemNames.Get(SpiceItems.FromGrade(neededGrade));
            return AddStep(string.Format(texts.requiredSpice, count, 1, lowest), isDone);
        }

        AddLine(isDone ? "● " : "○ ", string.Format(texts.spice, count, 1), isDone ? doneColor : (Color?)null);
        return count;
    }

    /// <summary>가지고 있거나 지금 만드는 요리에 넣은 향신료 중 가장 높은 등급. 없으면 0.</summary>
    private int FindSpiceGrade(bool isCooked)
    {
        int grade = SpiceItems.FindGrade(counts.Keys);

        return cauldron != null && (isCooked || cauldron.IsCooking)
            ? Mathf.Max(grade, SpiceItems.FindGrade(cauldron.DishIngredients))
            : grade;
    }

    private void AddLine(string mark, string text, Color? color)
    {
        builder.Append('\n');

        if (color.HasValue)
            builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(color.Value)).Append('>');

        builder.Append(mark).Append(text);

        if (color.HasValue)
            builder.Append("</color>");
    }

    /// <summary>메인 또는 서브 중 가장 많이 모은 재료의 수. 같은 재료를 필요 수량만큼 모아야 하기 때문이다.</summary>
    private int GetHighestCount(bool isMain)
    {
        int highest = 0;

        foreach (KeyValuePair<ItemType, int> pair in counts)
        {
            if (IsCategory(pair.Key, isMain))
                highest = Mathf.Max(highest, pair.Value);
        }

        return highest;
    }

    private int CountInCauldron(bool isMain)
    {
        int count = 0;

        foreach (ItemType item in cauldron.Contents)
        {
            if (IsCategory(item, isMain))
                count++;
        }

        return count;
    }

    private static bool IsCategory(ItemType item, bool isMain)
    {
        return isMain
            ? CookingRecipeDatabase.IsMainIngredient(item)
            : CookingRecipeDatabase.IsSubIngredient(item);
    }
}
