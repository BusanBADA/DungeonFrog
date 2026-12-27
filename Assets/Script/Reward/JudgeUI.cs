using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 요리를 바친 뒤의 화면 (기획서 1.6의 10~12): 시식, 점수, 보상 3개 중 하나 고르기, 다음 스테이지로 가기.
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

    [SerializeField] private JudgeSettings settings;
    [SerializeField] private string titleSceneName = "MainMenu";
    [SerializeField] private GameObject panel;

    [Header("시식")]
    [SerializeField] private GameObject tastePanel;
    [SerializeField, Min(0f)] private float tasteTime = 2.5f;

    [Header("점수")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button resultButton;
    [SerializeField] private TMP_Text resultButtonText;
    [SerializeField] private Color passColor = Color.green;
    [SerializeField] private Color failColor = Color.red;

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

        // 향신료는 아직 게임에 없으므로 등급은 항상 0이다.
        JudgeResult result = settings.Judge(frog.RequestedDish, frog.RequestedMainCount, frog.RequestedSubCount,
            dish, cauldron.DishIngredients, SaveSystem.CurrentStage, 0, health != null && health.HasBeenHurt);

        ShowOnly(tastePanel);
        GameSoundPlayer.Play(GameSound.SageTaste);
        yield return new WaitForSecondsRealtime(tasteTime);

        passed = result.passed;
        ShowResult(result, frog, dish);
    }

    private void ShowResult(JudgeResult result, Frog frog, ItemType dish)
    {
        resultTitle.text = result.isMixed ? "잡탕 - 실격" : result.passed ? "통과!" : "실패";
        resultTitle.color = result.passed ? passColor : failColor;

        string dishes =
            $"현자의 주문: {frog.RequestedDishName}" +
            $" (메인 {frog.RequestedMainCount}, 서브 {frog.RequestedSubCount})\n" +
            $"바친 요리: {DishRecipes.GetName(dish, cauldron.DishIngredients)} ({Cauldron.Describe(cauldron.DishIngredients)})\n\n";

        string scores = result.isMixed
            ? ""
            : $"재료 종류  {result.kindScore} / 40\n" +
              $"재료 수  {result.countScore} / 35\n" +
              $"향신료 등급  {result.spiceScore} / 15\n" +
              $"특정 조건  {result.conditionScore} / 10\n\n" +
              $"합계  {result.total}점";

        string comment = GetComment(result);

        if (comment != null)
            scores += (scores.Length > 0 ? "\n\n" : "") + comment;

        resultText.text = dishes + scores;
        resultButtonText.text = !result.passed ? "확인" : IsLastStage ? "메인메뉴로" : "보상 고르기";
        ShowOnly(resultPanel);

        GameSoundPlayer.Play(GetReaction(result));

        if (!result.passed)
            return;

        GameSoundPlayer.Play(GameSound.StageClear);

        if (IsLastStage)
            PlayerProfile.RecordEnding("ALB_END_CLEAR");
    }

    private static bool IsLastStage => SaveSystem.CurrentStage >= SaveSystem.StageCount;

    /// <summary>
    /// 점수 아래에 나오는 말. 주문한 재료를 넣었지만 수가 어긋났으면 통과했어도 현자가 탓한다.
    /// 메인과 서브가 모두 어긋났으면 한 줄씩 나온다.
    /// </summary>
    private string GetComment(JudgeResult result)
    {
        if (result.isMixed)
            return "메인과 서브는 각각 한 종류만 넣어보세요.";

        if (!result.isTasteRight)
            return "현자가 주문한 요리가 아닙니다.";

        if (!result.isSpiceEnough)
            return result.spiceGrade == 1 ? lines.PickLowSpiceLine() : "더 좋은 향신료가 필요합니다.";

        string mainLine = lines.PickCountLine(result.main, result.mainDifference);
        string subLine = lines.PickCountLine(result.sub, result.subDifference);

        return mainLine != null && subLine != null ? $"{mainLine}\n{subLine}" : mainLine ?? subLine;
    }

    // 점수에 따른 현자의 목소리 (기획서 4.4, 5.2)
    private static GameSound GetReaction(JudgeResult result)
    {
        if (result.isMixed)
            return GameSound.SageMixed;

        if (result.passed)
            return result.total >= 90 ? GameSound.SageDelight : GameSound.SageApprove;

        if (result.total >= 60)
            return GameSound.SageNeutral;

        return result.total >= 40 ? GameSound.SageDisgust : GameSound.SageAngry;
    }

    private void LeaveResult()
    {
        if (!passed)
        {
            FindFirstObjectByType<GameOverUI>().Open();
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

        nextButton.gameObject.SetActive(true);
        GameSoundPlayer.Play(GameSound.RewardPick);
    }

    // 씬을 새로 열어 HP, 스태미나, 몬스터를 처음 상태로 돌리고 인벤토리, 보관대, 가마솥을 비운다 (기획서 2.2).
    private void GoToNextStage()
    {
        // 보상 화면은 로딩 화면에 덮인 뒤 씬과 함께 없어진다.
        IsOpen = false;
        UIFocus.Reset();
        LoadingScreen.Load(SceneManager.GetActiveScene().name);
    }

    // 실패하면 GameOverUI가 이어서 시간을 멈춰 두므로 여기에서 시간을 다시 흐르게 하지 않는다.
    private void Close()
    {
        IsOpen = false;
        panel.SetActive(false);
        UIFocus.Close(this);
    }

    private void ShowOnly(GameObject target)
    {
        tastePanel.SetActive(target == tastePanel);
        resultPanel.SetActive(target == resultPanel);
        rewardPanel.SetActive(target == rewardPanel);
    }
}
