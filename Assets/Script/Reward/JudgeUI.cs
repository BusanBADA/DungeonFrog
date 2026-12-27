using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 요리를 바친 뒤의 화면 (기획서 1.6의 10~12): 시식, 점수, 보상 3개 중 하나 고르기, 다음 스테이지로 가기.
/// 떨어지면 점수 대신 잡아먹히는 장면이 나오고, 결과창에는 실패했다는 것만 나온다.
/// 심사 기준은 JudgeSettings, 보상 목록은 RewardTable에 있다. 열려 있는 동안 게임 시간이 멈춘다.
/// </summary>
public class JudgeUI : MonoBehaviour
{
    [Serializable]
    private struct Card
    {
        public Button button;
        public CanvasGroup group;
        public Image icon;
        public TMP_Text nameText;
        public TMP_Text description;
        public GameObject selectedMark;
    }

    private const float FindInterval = 0.2f;
    private const float ResultButtonDelay = 0.4f;

    [SerializeField] private JudgeSettings settings;
    [SerializeField] private string titleSceneName = "MainMenu";
    [SerializeField] private GameObject panel;

    [Header("시식")]
    [SerializeField] private GameObject tastePanel;
    [SerializeField] private SageEatView eatView;
    [SerializeField] private SageScoldUI scoldUI;

    [Header("점수")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button resultButton;
    [SerializeField] private TMP_Text resultButtonText;
    [SerializeField] private Color passColor = Color.green;
    [SerializeField] private Color failColor = Color.red;
    [Tooltip("실패했을 때의 설명. 정답이나 틀린 이유를 짐작할 내용은 쓰지 않는다.")]
    [SerializeField] private string failMessage = "현자가 당신을 꿀꺽 삼켜 버렸습니다.";

    [Header("보상")]
    [SerializeField] private GameObject rewardPanel;
    [SerializeField] private TMP_Text rewardMessage;
    [SerializeField] private Card[] cards;
    [SerializeField] private Button nextButton;
    [Tooltip("설명에서 수치를 강조하는 색")]
    [SerializeField] private Color amountColor = Color.cyan;

    private Cauldron cauldron;
    private RewardTable table;
    private SageJudgeLines lines;
    private RewardTable.Reward[] offered;
    private float[] amounts;
    private bool hasPicked;
    private bool passed;
    private float nextFindTime;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        table = RewardTable.Load();
        lines = SageJudgeLines.Load();
        resultButton.onClick.AddListener(LeaveResult);
        nextButton.onClick.AddListener(GoToNextStage);

        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].button.onClick.AddListener(() => Pick(index));
        }

        panel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (cauldron != null)
            cauldron.OnDishServed -= Open;

        if (IsOpen)
            Time.timeScale = 1f;
    }

    // 방은 씬이 열린 뒤에 만들어지므로 가마솥을 찾을 때까지 계속 찾는다.
    private void Update()
    {
        if (cauldron != null || Time.unscaledTime < nextFindTime)
            return;

        nextFindTime = Time.unscaledTime + FindInterval;
        cauldron = FindFirstObjectByType<Cauldron>();

        if (cauldron != null)
            cauldron.OnDishServed += Open;
    }

    private void Open(ItemType dish)
    {
        if (IsOpen)
            return;

        IsOpen = true;
        Time.timeScale = 0f;
        UIFocus.Open(this);
        panel.SetActive(true);
        StartCoroutine(JudgeRoutine(dish));
    }

    private IEnumerator JudgeRoutine(ItemType dish)
    {
        Frog frog = FindFirstObjectByType<Frog>();
        PlayerHealth health = FindFirstObjectByType<PlayerHealth>();

        JudgeResult result = settings.Judge(frog.RequestedDish, frog.RequestedMainCount, frog.RequestedSubCount,
            dish, cauldron.DishIngredients, SaveSystem.CurrentStage,
            SpiceItems.FindGrade(cauldron.DishIngredients), health != null && health.HasBeenHurt);

        ShowOnly(tastePanel);
        GameSoundPlayer.Play(GameSound.SageTaste);
        yield return eatView.Play(frog, dish, cauldron.DishIngredients);
        passed = result.passed;

        // 통과했는지는 결과창에서 알게 되도록, 침묵과 한마디는 항상 나온다.
        ShowOnly(null);
        yield return scoldUI.Play(frog, lines, lines.PickVerdict(result), GetVoice(result), !passed,
            result.IsPerfect);

        if (!passed)
            yield return eatView.EatPlayer();

        eatView.Dim();
        ShowResult(result, frog, dish);

        // 대사를 넘기던 클릭이 결과창의 버튼까지 누르지 않게 잠깐 막는다.
        resultButton.enabled = false;
        yield return new WaitForSecondsRealtime(ResultButtonDelay);
        resultButton.enabled = true;
    }

    private void ShowResult(JudgeResult result, Frog frog, ItemType dish)
    {
        resultTitle.text = result.passed ? "통과!" : "실패";
        resultTitle.color = result.passed ? passColor : failColor;

        // 바친 요리의 이름은 재료 수만 틀렸을 때 정답과 같고, 점수는 틀린 이유를 짐작하게 하므로 보여 주지 않는다.
        if (!result.passed)
        {
            resultText.text = failMessage;
            resultButtonText.text = "확인";
            ShowOnly(resultPanel);
            return;
        }

        // 주문한 요리와 재료, 항목별 점수는 정답을 알려 주므로 완벽하게 맞췄을 때만 보여 준다.
        string dishes = result.IsPerfect
            ? $"현자의 주문: {frog.RequestedDishName}\n" +
              $"조합법: {DescribeRecipe(frog)}\n" +
              $"넣은 재료: {Cauldron.Describe(cauldron.DishIngredients)}\n\n"
            : $"바친 요리: {DishRecipes.GetName(dish, cauldron.DishIngredients)}\n\n";

        string scores = !result.IsPerfect
            ? $"합계  {result.total}점"
            : $"재료 종류  {result.kindScore} / {settings.MaxKindScore}\n" +
              $"재료 수  {result.countScore} / {settings.MaxCountScore}\n" +
              $"특정 조건  {result.conditionScore} / {settings.MaxConditionScore}\n\n" +
              $"합계  {result.total}점";

        resultText.text = dishes + scores + DescribeSpice(result);
        resultButtonText.text = IsLastStage ? "메인메뉴로" : "보상 고르기";
        ShowOnly(resultPanel);
        GameSoundPlayer.Play(GameSound.StageClear);

        if (IsLastStage)
            PlayerProfile.RecordEnding("ALB_END_CLEAR");
    }

    /// <summary>향신료가 통과 조건인 스테이지에서 넣은 향신료와 조건을 알려 준다. 조건이 없으면 빈 글자.</summary>
    private string DescribeSpice(JudgeResult result)
    {
        int needed = settings.GetMinSpiceGrade(SaveSystem.CurrentStage);

        if (needed == 0)
            return "";

        string used = result.spiceGrade > 0 ? ItemNames.Get(SpiceItems.FromGrade(result.spiceGrade)) : "향신료 없음";
        string color = ColorUtility.ToHtmlStringRGB(result.isSpiceEnough ? passColor : failColor);
        return $"\n<color=#{color}>{used}</color> ({ItemNames.Get(SpiceItems.FromGrade(needed))} 이상이어야 통과)";
    }

    private static string DescribeRecipe(Frog frog)
    {
        CookingRecipeDatabase.TryGetIngredients(frog.RequestedDish, out ItemType main, out ItemType sub);
        return $"{ItemNames.Get(main)} {frog.RequestedMainCount}, {ItemNames.Get(sub)} {frog.RequestedSubCount}";
    }

    private static bool IsLastStage => SaveSystem.CurrentStage >= SaveSystem.StageCount;

    // 떨어지면 점수와 관계없이 화를 내고, 통과했어도 완벽하지 않으면 투덜댄다. 잡탕은 전용 목소리를 쓴다 (기획서 5.5).
    private static GameSound GetVoice(JudgeResult result)
    {
        if (result.isMixed)
            return GameSound.SageMixed;

        if (!result.passed)
            return GameSound.SageAngry;

        return result.IsPerfect ? GameSound.SageDelight : GameSound.SageDisgust;
    }

    private void LeaveResult()
    {
        if (!passed)
        {
            FindFirstObjectByType<GameOverUI>().OpenAfterEaten();
            Close();
        }
        else if (IsLastStage)
        {
            Close();
            Time.timeScale = 1f;
            UIFocus.Reset();
            SceneManager.LoadScene(titleSceneName);
        }
        else
        {
            ShowRewards();
        }
    }

    private void ShowRewards()
    {
        offered = table.PickRandom(cards.Length);
        amounts = Array.ConvertAll(offered, reward => reward.Roll());
        string color = ColorUtility.ToHtmlStringRGB(amountColor);

        for (int i = 0; i < cards.Length; i++)
        {
            bool used = i < offered.Length;
            cards[i].button.gameObject.SetActive(used);

            if (!used)
                continue;

            string amount = $"<color=#{color}>{offered[i].Format(amounts[i])}</color>";

            cards[i].icon.sprite = offered[i].icon;
            cards[i].nameText.text = offered[i].displayName;
            cards[i].description.text = string.Format(offered[i].description, amount);
            cards[i].selectedMark.SetActive(false);
            cards[i].group.alpha = 1f;
            cards[i].button.interactable = true;
        }

        hasPicked = false;
        rewardMessage.text = "하나를 고르세요.";
        nextButton.gameObject.SetActive(false);
        ShowOnly(rewardPanel);
        GameSoundPlayer.Play(GameSound.RewardAppear);
    }

    private void Pick(int index)
    {
        if (hasPicked)
            return;

        hasPicked = true;
        PlayerRewards.Add(offered[index].id, amounts[index]);

        // 보상과 다음 스테이지를 한 번에 저장해 중간에 꺼도 보상을 두 번 받지 않게 한다.
        SaveSystem.AdvanceStage();
        bool failedToSave = SaveSystem.Current != null && !SaveSystem.SaveCurrent();

        for (int i = 0; i < offered.Length; i++)
        {
            cards[i].button.interactable = false;
            cards[i].selectedMark.SetActive(i == index);
            cards[i].group.alpha = i == index ? 1f : 0.35f;
        }

        rewardMessage.text = failedToSave
            ? "저장하지 못했습니다. 게임을 끄면 이번 보상이 사라집니다."
            : $"{offered[index].displayName}: 바로 적용되었습니다.";

        nextButton.interactable = true;
        nextButton.gameObject.SetActive(true);
        GameSoundPlayer.Play(GameSound.RewardPick);
    }

    // 씬을 새로 열어 HP, 스태미나, 몬스터를 처음 상태로 돌리고 인벤토리, 보관대, 가마솥을 비운다 (기획서 2.2).
    private void GoToNextStage()
    {
        nextButton.interactable = false;

        // 보상 화면은 애니메이션과 로딩 화면에 덮인 뒤 씬과 함께 없어진다.
        NextStageCutscene.Play(() =>
        {
            IsOpen = false;
            UIFocus.Reset();
            LoadingScreen.Load(SceneManager.GetActiveScene().name, true);
        });
    }

    // 실패하면 GameOverUI가 이어서 시간을 멈춰 두므로 여기에서 시간을 다시 흐르게 하지 않는다.
    // 창을 닫은 뒤에는 항상 씬을 새로 여므로, 그때까지 현자를 올려다보는 화면을 뒤에 남겨 둔다.
    private void Close()
    {
        IsOpen = false;
        ShowOnly(null);
        UIFocus.Close(this);
    }

    private void ShowOnly(GameObject target)
    {
        tastePanel.SetActive(target == tastePanel);
        resultPanel.SetActive(target == resultPanel);
        rewardPanel.SetActive(target == rewardPanel);
    }
}
