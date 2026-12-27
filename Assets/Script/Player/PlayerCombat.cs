using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;

    [Header("Weapon")]
    [Tooltip("처음에 들고 있는 무기")]
    [SerializeField] private Weapon weapon;

    [Header("뼈 소지팡이 (현자의 보상)")]
    [Tooltip("마법이 날아간 자리에 빛이 보이는 시간(초)")]
    [SerializeField, Min(0f)] private float magicBeamTime = 0.15f;
    [SerializeField] private Color magicBeamColor = new Color(0.26f, 0.85f, 0.78f);

    [Header("Debug")]
    [SerializeField] private bool showDebugRay = true;

    private PlayerStamina stamina;
    private PlayerFrogInteractor interactor;
    private HeldDishView heldDish;
    private PlayerEating eating;
    private PlayerStatusEffects effects;
    private Weapon staff;
    private float nextAttackTime;

    public Weapon CurrentWeapon => weapon;

    private void Awake()
    {
        stamina = GetComponent<PlayerStamina>();
        interactor = GetComponent<PlayerFrogInteractor>();
        heldDish = GetComponent<HeldDishView>();
        eating = GetComponent<PlayerEating>();
        effects = GetComponent<PlayerStatusEffects>();
        staff = Resources.Load<Weapon>("Weapons/BoneStaff");
    }

    private void Update()
    {
        if (Mouse.current == null || UIFocus.BlocksInput)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        // 채집하는 동안에는 빈손이다.
        if (interactor != null && interactor.IsGathering)
            return;

        if (eating != null && eating.IsEating)
            return;

        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            TryMagicAttack();

        // 보관대를 조준할 때 좌클릭은 재료 꺼내기로 쓴다.
        if (interactor != null && interactor.IsAimingStorage)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
            TryAttack();
    }

    /// <summary>무기를 바꾼다. 원거리 무기를 넘기면 그대로 원거리 공격이 된다.</summary>
    public void Equip(Weapon newWeapon)
    {
        if (newWeapon != null)
            weapon = newWeapon;
    }

    /// <summary>공격을 실행했으면 true. 쿨다운 중이거나 스태미나가 모자라면 false.</summary>
    public bool TryAttack()
    {
        return Attack(weapon, PlayerRewards.Get(PlayerRewards.SwordPendant));
    }

    /// <summary>뼈 소지팡이의 마법을 한 번 쓴다. 맞히지 못해도 횟수가 줄고, 다 쓰면 지팡이가 사라진다.</summary>
    public bool TryMagicAttack()
    {
        if (PlayerRewards.Get(PlayerRewards.BoneStaff) < 1f || !Attack(staff, 0f))
            return false;

        PlayerRewards.Add(PlayerRewards.BoneStaff, -1f);
        SaveSystem.SaveCurrent();
        StartCoroutine(ShowMagicBeam());
        return true;
    }

    private bool Attack(Weapon used, float bonusDamage)
    {
        if (used == null || Time.time < nextAttackTime || (effects != null && effects.IsStunned))
            return false;

        if (heldDish != null && heldDish.IsHolding)
        {
            GameHUD.ShowMessage("요리를 들고 있어 공격할 수 없습니다. 가마솥에 내려놓을 수 있습니다.");
            return false;
        }

        if (stamina != null && !stamina.TryUse(used.StaminaCost))
            return false;

        nextAttackTime = Time.time + used.Cooldown;
        GameSoundPlayer.Play(GameSound.Attack);

        Ray aim = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (showDebugRay)
            Debug.DrawRay(aim.origin, aim.direction * used.Range, Color.red, 1f);

        EnemyBase enemy = used.FindTarget(aim);

        if (enemy != null)
        {
            GameSoundPlayer.PlayAt(GameSound.Hit, enemy.transform.position);
            float healthBefore = enemy.CurrentHealth;
            enemy.TakeDamage(used.Damage + bonusDamage);
            EnemyHealthUI.Show(enemy, healthBefore, transform);
        }

        return true;
    }

    // 전용 이펙트가 생기기 전까지 쓰는 임시 빛줄기
    private IEnumerator ShowMagicBeam()
    {
        Transform eye = playerCamera.transform;
        Vector3 end = Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, staff.Range,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? hit.point
            : eye.position + eye.forward * staff.Range;

        LineRenderer beam = new GameObject("MagicBeam").AddComponent<LineRenderer>();
        Material material = new Material(Shader.Find("Sprites/Default"));
        beam.sharedMaterial = material;
        beam.startColor = beam.endColor = magicBeamColor;
        beam.startWidth = 0.02f;
        beam.endWidth = 0.08f;
        beam.SetPosition(0, eye.TransformPoint(new Vector3(0.25f, -0.2f, 0.5f)));
        beam.SetPosition(1, end);

        yield return new WaitForSeconds(magicBeamTime);

        Destroy(beam.gameObject);
        Destroy(material);
    }
}
