using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>맞았을 때 화면에 남는 깨진 자국의 종류.</summary>
public enum HurtMark
{
    None,
    Scratch, // 늑대: 손톱에 긁혀 깨진 자국
    Rock,    // 던진 공: 둥글게 파이며 깨진 자국
    Fist     // 걷는 나무: 주먹에 맞아 사방으로 금이 간 자국
}

/// <summary>
/// 맞은 순간 붉어졌다가 서서히 돌아오는 화면과, 잠깐 남는 깨진 자국 (기획서 2.2).
/// HP, 인벤토리 같은 다른 화면보다 뒤에 그린다. 게임이 시작될 때 자동으로 만들어지므로 씬에 직접 넣지 않는다.
/// 그림, 크기, 시간, 색은 HurtScreenUI 프리팹에서 고친다. 언제 나오는지는 PlayerHurtEffects가 정한다.
/// </summary>
public class HurtScreenUI : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/UI/HurtScreenUI";

    // 새 자국이 기존 자국과 덜 겹치도록 골라 보는 위치의 수
    private const int PlaceTries = 8;

    [Header("붉은 화면")]
    [Tooltip("화면 가장자리")]
    [SerializeField] private Image edge;
    [Tooltip("화면 전체에 옅게 덮는 색")]
    [SerializeField] private Image tint;
    [SerializeField] private Color hurtColor = new Color(0.85f, 0.05f, 0.03f);
    [SerializeField, Range(0f, 1f)] private float edgeAlpha = 0.6f;
    [SerializeField, Range(0f, 1f)] private float tintAlpha = 0.14f;
    [Tooltip("붉어졌다가 완전히 돌아올 때까지의 시간(초)")]
    [SerializeField, Min(0.05f)] private float flashTime = 0.8f;

    [Header("깨진 자국")]
    [SerializeField] private RectTransform markArea;
    [SerializeField] private Sprite scratch;
    [SerializeField] private Sprite rock;
    [SerializeField] private Sprite fist;
    [Tooltip("1920x1080 화면 기준의 크기")]
    [SerializeField, Min(1f)] private float markSize = 480f;
    [SerializeField, Range(0f, 1f)] private float markAlpha = 0.95f;
    [Tooltip("선명하게 보이는 시간(초)")]
    [SerializeField, Min(0f)] private float markHold = 1f;
    [Tooltip("그 뒤 서서히 사라지는 시간(초)")]
    [SerializeField, Min(0.05f)] private float markFade = 3f;
    [SerializeField, Min(1)] private int maxMarks = 5;
    [Tooltip("자국의 중심이 놓일 수 있는 곳. 화면 왼쪽 아래가 0, 오른쪽 위가 1이다. 가운데의 조준점은 비워 둔다.")]
    [SerializeField] private Rect[] markZones =
    {
        new Rect(0.15f, 0.36f, 0.17f, 0.3f),
        new Rect(0.68f, 0.36f, 0.17f, 0.3f)
    };

    private class Mark
    {
        public Image image;
        public Vector2 place;
        public float age;
    }

    private static HurtScreenUI instance;

    private readonly List<Mark> marks = new List<Mark>(); // 오래된 자국이 앞
    private float flashLeft;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        HurtScreenUI prefab = Resources.Load<HurtScreenUI>(PrefabPath);

        if (prefab == null)
            Debug.LogError($"[HurtScreenUI] Resources/{PrefabPath} 가 없습니다.");
        else
            DontDestroyOnLoad(Instantiate(prefab).gameObject);
    }

    private void Awake()
    {
        instance = this;
        ShowFlash(0f);
    }

    public static void Flash()
    {
        if (instance == null)
            return;

        instance.flashLeft = instance.flashTime;
        instance.ShowFlash(1f);
    }

    public static void AddMark(HurtMark kind)
    {
        if (instance != null && kind != HurtMark.None)
            instance.Add(kind);
    }

    /// <summary>붉은 화면과 자국을 바로 모두 지운다.</summary>
    public static void Clear()
    {
        if (instance == null)
            return;

        foreach (Mark mark in instance.marks)
            Destroy(mark.image.gameObject);

        instance.marks.Clear();
        instance.flashLeft = 0f;
        instance.ShowFlash(0f);
    }

    private void Add(HurtMark kind)
    {
        if (marks.Count >= maxMarks)
            RemoveOldest();

        Image image = new GameObject(kind.ToString(), typeof(RectTransform)).AddComponent<Image>();
        image.gameObject.layer = gameObject.layer;
        image.raycastTarget = false;
        image.sprite = GetSprite(kind);
        image.color = new Color(1f, 1f, 1f, markAlpha);

        Vector2 place = FindPlace();
        RectTransform rect = image.rectTransform;
        rect.SetParent(markArea, false);
        rect.anchorMin = rect.anchorMax = place;
        rect.sizeDelta = Vector2.one * (markSize * UnityEngine.Random.Range(0.9f, 1.1f));

        // 같은 그림이 되풀이되는 느낌을 줄인다. 할큄과 주먹은 방향을 알아볼 수 있게 조금만 돌린다.
        float maxAngle = kind == HurtMark.Rock ? 180f : 18f;
        rect.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-maxAngle, maxAngle));

        if (kind == HurtMark.Scratch && UnityEngine.Random.value < 0.5f)
            rect.localScale = new Vector3(-1f, 1f, 1f);

        marks.Add(new Mark { image = image, place = place });
    }

    private Sprite GetSprite(HurtMark kind)
    {
        switch (kind)
        {
            case HurtMark.Scratch: return scratch;
            case HurtMark.Rock: return rock;
            case HurtMark.Fist: return fist;
            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    private Vector2 FindPlace()
    {
        Vector2 best = Vector2.zero;
        float bestDistance = -1f;

        for (int i = 0; i < PlaceTries; i++)
        {
            Rect zone = markZones[UnityEngine.Random.Range(0, markZones.Length)];
            Vector2 place = new Vector2(
                UnityEngine.Random.Range(zone.xMin, zone.xMax),
                UnityEngine.Random.Range(zone.yMin, zone.yMax));

            float distance = float.PositiveInfinity;

            foreach (Mark mark in marks)
                distance = Mathf.Min(distance, Vector2.Distance(mark.place, place));

            if (distance <= bestDistance)
                continue;

            best = place;
            bestDistance = distance;
        }

        return best;
    }

    private void RemoveOldest()
    {
        Destroy(marks[0].image.gameObject);
        marks.RemoveAt(0);
    }

    // 일시정지하면 deltaTime이 0이라 함께 멈춘다.
    private void Update()
    {
        if (flashLeft > 0f)
        {
            flashLeft = Mathf.Max(0f, flashLeft - Time.deltaTime);
            ShowFlash(flashLeft / flashTime);
        }

        foreach (Mark mark in marks)
        {
            mark.age += Time.deltaTime;

            float faded = Mathf.Clamp01((mark.age - markHold) / markFade);
            mark.image.color = new Color(1f, 1f, 1f, markAlpha * (1f - faded));
        }

        while (marks.Count > 0 && marks[0].age >= markHold + markFade)
            RemoveOldest();
    }

    private void ShowFlash(float strength)
    {
        strength = Mathf.SmoothStep(0f, 1f, strength);

        SetFlash(edge, edgeAlpha * strength);
        SetFlash(tint, tintAlpha * strength);
    }

    private void SetFlash(Image image, float alpha)
    {
        image.enabled = alpha > 0f;
        image.color = new Color(hurtColor.r, hurtColor.g, hurtColor.b, alpha);
    }
}
