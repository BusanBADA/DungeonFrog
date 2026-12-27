using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 요리를 먹은 뒤의 대사창: 현자가 한참 말없이 있다가, 해설이 나오고, 한마디 한다. 떨어졌으면 화를 낸다.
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

    [Header("색")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color narrationColor = Color.gray;
    [SerializeField] private Color angryColor = Color.red;

    /// <summary>마지막 대사를 넘길 때까지 기다린다. 게임 시간이 멈춰 있어도 진행된다.</summary>
    public IEnumerator Play(Frog frog, SageJudgeLines lines, string verdict, GameSound voice, bool isAngry)
    {
        gameObject.SetActive(true);

        for (int i = 0; i < lines.SilenceCount; i++)
            yield return ShowLine(true, lines.Silence, normalColor, dotInterval);

        yield return ShowLine(false, $"<i>{lines.SilenceEnd}</i>", narrationColor, letterInterval);

        GameSoundPlayer.Play(voice);

        if (isAngry)
            eatView.Rage(frog);

        yield return ShowLine(true, verdict, isAngry ? angryColor : normalColor, letterInterval);

        gameObject.SetActive(false);
    }

    // 해설은 이름 없이 보여 주어 현자의 말과 구분한다.
    private IEnumerator ShowLine(bool isSage, string text, Color color, float interval)
    {
        nameText.gameObject.SetActive(isSage);
        nextHint.SetActive(false);
        lineText.color = color;
        lineText.text = text;
        lineText.maxVisibleCharacters = 0;
        lineText.ForceMeshUpdate();

        int count = lineText.textInfo.characterCount;

        for (float time = 0f; time < count * interval; time += Time.unscaledDeltaTime)
        {
            lineText.maxVisibleCharacters = Mathf.FloorToInt(time / interval) + 1;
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
