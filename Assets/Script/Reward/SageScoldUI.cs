using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 요리를 먹은 뒤의 대사창: 현자가 한참 말없이 있다가, 해설이 나오고, 한마디 한다. 떨어졌으면 화를 낸다.
/// 대사를 넘길 때마다 화면이 현자의 얼굴로 다가가, 한마디를 할 때는 얼굴이 꽉 찬다.
/// 문구와 침묵하는 횟수는 Assets/Resources/UI/SageJudgeLines 에서 고친다.
/// 클릭, E, Space, Enter로 한 장씩 넘긴다. 글자가 다 나오기 전에는 넘어가지 않아 연타해도 건너뛰지 않는다.
/// </summary>
public class SageScoldUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text lineText;
    [Tooltip("넘길 수 있을 때만 보이는 안내")]
    [SerializeField] private GameObject nextHint;
    [SerializeField] private SageEatView eatView;

    [Header("속도 (초)")]
    [Tooltip("침묵할 때 점이 하나씩 찍히는 간격")]
    [SerializeField, Min(0f)] private float dotInterval = 0.18f;
    [Tooltip("해설과 한마디의 글자가 나오는 간격")]
    [SerializeField, Min(0f)] private float letterInterval = 0.05f;

    [Header("소리에 맞춰 넘기지 못하는 시간 (초)")]
    [Tooltip("드럼롤이 나오는 해설. 이 시간이 지나야 한마디로 넘어갈 수 있다.")]
    [SerializeField, Min(0f)] private float drumrollTime = 2.4f;
    [Tooltip("트럼펫이 나오는 칭찬. 결과창의 통과 소리와 겹치지 않게 한다.")]
    [SerializeField, Min(0f)] private float praiseTime = 1.6f;

    [Header("얼굴로 다가가는 시간 (초)")]
    [Tooltip("침묵을 한 장 넘길 때마다. 마지막 장은 드럼롤이 나오는 동안 천천히 다가간다.")]
    [SerializeField, Min(0f)] private float closeStepTime = 0.5f;
    [Tooltip("한마디가 나오는 순간 얼굴로 확 다가가는 시간")]
    [SerializeField, Min(0f)] private float closeVerdictTime = 0.2f;
    [Tooltip("한마디가 끝나고 처음 화면으로 돌아가는 시간")]
    [SerializeField, Min(0f)] private float closeEndTime = 0.6f;

    [Header("색")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color narrationColor = Color.gray;
    [SerializeField] private Color angryColor = Color.red;

    /// <summary>
    /// 마지막 대사를 넘길 때까지 기다린다. 게임 시간이 멈춰 있어도 진행된다.
    /// 침묵이 끝나면 드럼롤이 나오다가 한마디와 함께 멎고, 칭찬이면 트럼펫이 울린다.
    /// </summary>
    public IEnumerator Play(Frog frog, SageJudgeLines lines, string verdict, GameSound voice, bool isAngry, bool isPraise)
    {
        gameObject.SetActive(true);

        for (int i = 0; i < lines.SilenceCount; i++)
        {
            yield return ShowLine(true, lines.Silence, normalColor, dotInterval);

            bool isLast = i == lines.SilenceCount - 1;
            eatView.CloseIn((i + 1f) / (lines.SilenceCount + 1f), isLast ? drumrollTime : closeStepTime);
        }

        BackgroundSoundPlayer.PlayJudgeRoll();
        yield return ShowLine(false, $"<i>{lines.SilenceEnd}</i>", narrationColor, letterInterval, drumrollTime);
        BackgroundSoundPlayer.StopJudgeRoll();
        eatView.CloseIn(1f, closeVerdictTime);

        GameSoundPlayer.Play(voice);

        if (isPraise)
            GameSoundPlayer.Play(GameSound.SagePraise);

        if (isAngry)
            eatView.Rage(frog);

        yield return ShowLine(true, verdict, isAngry ? angryColor : normalColor, letterInterval,
            isPraise ? praiseTime : 0f);

        gameObject.SetActive(false);

        // 떨어졌으면 음악 없이 얼굴이 꽉 찬 채로 잡아먹는 장면(SageEatView.EatPlayer)이 이어진다.
        if (isAngry)
            yield break;

        BackgroundSoundPlayer.ResumeRoomMusic();
        eatView.CloseIn(0f, closeEndTime);
    }

    // 해설은 이름 없이 보여 주어 현자의 말과 구분한다. 글자가 다 나와도 minTime이 지나야 넘길 수 있다.
    private IEnumerator ShowLine(bool isSage, string text, Color color, float interval, float minTime = 0f)
    {
        nameText.gameObject.SetActive(isSage);
        nextHint.SetActive(false);
        lineText.color = color;
        lineText.text = text;
        lineText.maxVisibleCharacters = 0;
        lineText.ForceMeshUpdate();

        int count = lineText.textInfo.characterCount;

        for (float time = 0f; time < Mathf.Max(count * interval, minTime); time += Time.unscaledDeltaTime)
        {
            lineText.maxVisibleCharacters = interval > 0f ? Mathf.FloorToInt(time / interval) + 1 : int.MaxValue;
            yield return null;
        }

        lineText.maxVisibleCharacters = int.MaxValue;
        nextHint.SetActive(true);
        yield return null;

        while (!IsNextPressed())
            yield return null;

        UISoundPlayer.Play(UISoundType.Click);
        yield return null;
    }

    private static bool IsNextPressed()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;

        Keyboard keyboard = Keyboard.current;

        return keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame ||
            keyboard.enterKey.wasPressedThisFrame);
    }
}
