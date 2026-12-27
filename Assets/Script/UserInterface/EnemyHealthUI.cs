using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 마지막으로 때린 적의 이름과 체력 막대 (기획서 2.2). 인벤토리 바로 위 가운데에 뜬다.
/// 적이 죽거나 멀어지면 사라진다. 게임이 시작될 때 자동으로 만들어지므로 씬에 직접 넣지 않는다.
/// 크기와 색은 EnemyHealthUI 프리팹에서, 그림은 Assets/Sprites/UI/UI_ENEMY_HP 에서 바꾼다.
/// </summary>
public class EnemyHealthUI : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/UI/EnemyHealthUI";

    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform bar;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Image fill;
    [Tooltip("방금 깎인 만큼 잠깐 남는 회색 부분")]
    [SerializeField] private RectTransform lost;

    [Tooltip("인벤토리 위 안내 글자와의 간격")]
    [SerializeField, Min(0f)] private float gap = 8f;
    [Tooltip("깎인 부분이 줄기 시작할 때까지의 시간(초)")]
    [SerializeField, Min(0f)] private float lostDelay = 0.3f;
    [Tooltip("깎인 부분이 1초에 줄어드는 비율")]
    [SerializeField, Min(0.1f)] private float lostSpeed = 1.5f;
    [Tooltip("죽은 뒤 빈 막대가 남아 있는 시간(초)")]
    [SerializeField, Min(0f)] private float deathHold = 0.6f;
    [Tooltip("적과 이만큼 멀어지면 전투가 끝난 것으로 보고 숨긴다.")]
    [SerializeField, Min(1f)] private float hideDistance = 15f;

    private static EnemyHealthUI instance;

    public static bool IsShowing => instance != null && instance.group.alpha > 0f;

    /// <summary>이름 글자의 위쪽 끝 (화면 좌표)</summary>
    public static float Top =>
        instance.nameText.transform.TransformPoint(instance.nameText.rectTransform.rect.max).y;

    private EnemyBase enemy;
    private Transform attacker;
    private float lostRatio;
    private float lostStartTime;
    private float deathTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        EnemyHealthUI prefab = Resources.Load<EnemyHealthUI>(PrefabPath);

        if (prefab == null)
            Debug.LogError($"[EnemyHealthUI] Resources/{PrefabPath} 가 없습니다.");
        else
            DontDestroyOnLoad(Instantiate(prefab).gameObject);
    }

    private void Awake()
    {
        instance = this;
        group.alpha = 0f;
    }

    /// <summary>적을 때린 직후에 부른다. healthBefore는 맞기 전의 체력이다.</summary>
    public static void Show(EnemyBase target, float healthBefore, Transform attacker)
    {
        if (instance != null)
            instance.ShowHit(target, healthBefore / target.MaxHealth, attacker);
    }

    private void ShowHit(EnemyBase target, float ratioBefore, Transform from)
    {
        // 같은 적을 이어서 때리면 아직 줄지 않은 부분부터 이어서 줄어든다.
        bool continues = group.alpha > 0f && target == enemy;
        lostRatio = continues ? Mathf.Max(lostRatio, ratioBefore) : ratioBefore;
        lostStartTime = Time.time + lostDelay;

        enemy = target;
        attacker = from;
        nameText.text = target.DisplayName;
        fill.fillAmount = Mathf.Clamp01(target.CurrentHealth / target.MaxHealth);
        deathTime = target.IsDead ? Time.time : float.PositiveInfinity;
        group.alpha = 1f;
    }

    private void LateUpdate()
    {
        if (group.alpha <= 0f)
            return;

        if (ShouldHide())
        {
            group.alpha = 0f;
            enemy = null;
            return;
        }

        if (Time.time >= lostStartTime)
            lostRatio = Mathf.MoveTowards(lostRatio, fill.fillAmount, lostSpeed * Time.deltaTime);

        lost.anchorMax = new Vector2(lostRatio, 1f);
        bar.position = new Vector3(bar.position.x, InventoryUI.PromptTop + gap * bar.lossyScale.y, bar.position.z);
    }

    private bool ShouldHide()
    {
        // 죽은 적은 바로 사라지므로 시간으로만 확인한다.
        if (!float.IsPositiveInfinity(deathTime))
            return Time.time >= deathTime + deathHold;

        return enemy == null || attacker == null ||
            Vector3.Distance(enemy.transform.position, attacker.position) > hideDistance;
    }
}
