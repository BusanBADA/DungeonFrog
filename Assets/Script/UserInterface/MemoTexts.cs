using System;
using UnityEngine;

/// <summary>
/// 스테이지 1 시작 지점 옆에 떨어진 메모의 글. Assets/Resources/UI/MemoTexts 에서 장마다 고친다.
/// 글이 길면 글자가 저절로 작아져 종이 안에 들어간다.
/// </summary>
public class MemoTexts : ScriptableObject
{
    private const string ResourcePath = "UI/MemoTexts";

    [Serializable]
    public struct Page
    {
        public string date;
        [TextArea(8, 20)] public string text;
    }

    [Tooltip("모든 장의 맨 위에 나오는 제목")]
    [SerializeField] private string title;
    [Tooltip("한 항목이 종이 한 장이다. 위에서부터 1장, 2장 순서로 나온다.")]
    [SerializeField] private Page[] pages = new Page[5];

    public string Title => title;
    public int Count => pages.Length;

    public Page GetPage(int index) => pages[index];

    public static MemoTexts Load()
    {
        MemoTexts texts = Resources.Load<MemoTexts>(ResourcePath);

        if (texts == null)
            Debug.LogError($"[MemoTexts] Resources/{ResourcePath} 가 없습니다.");

        return texts;
    }
}
