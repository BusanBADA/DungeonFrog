using System;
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
    [Tooltip("날아가는 마법 구슬의 색")]
    [SerializeField] private Color magicColor = new Color(0.62f, 0.25f, 1f);
    [Tooltip("마법 구슬이 나오는 자리(m). 눈에서 본 위치로 x는 오른쪽, y는 위, z는 앞")]
    [SerializeField] private Vector3 magicOrigin = new Vector3(0.25f, -0.2f, 0.5f);

    [Header("Debug")]
    [SerializeField] private bool showDebugRay = true;

    private PlayerStamina stamina;
    private PlayerFrogInteractor interactor;
    private HeldDishView heldDish;
    private PlayerEating eating;
    private PlayerStatusEffects effects;
    private RangedWeapon staff;
    private float nextAttackTime;

    public Weapon CurrentWeapon => weapon;

    /// <summary>손에 든 무기로 공격할 때마다 불린다. 손을 휘두르는 데 쓴다.</summary>
    public event Action OnAttacked;

    private void Awake()
    {
        stamina = GetComponent<PlayerStamina>();
        interactor = GetComponent<PlayerFrogInteractor>();
        heldDish = GetComponent<HeldDishView>();
        eating = GetComponent<PlayerEating>();
        effects = GetComponent<PlayerStatusEffects>();
        staff = Resources.Load<RangedWeapon>("Weapons/BoneStaff");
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
        if (!TryStartAttack(weapon, GameSound.Attack))
            return false;

        Ray aim = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (showDebugRay)
            Debug.DrawRay(aim.origin, aim.direction * weapon.Range, Color.red, 1f);

        EnemyBase enemy = weapon.FindTarget(aim);

        if (enemy != null)
            Damage(enemy, GetDamage(weapon));

        OnAttacked?.Invoke();
        return true;
    }

    /// <summary>
    /// 뼈 소지팡이의 마법 구슬을 한 번 쏜다. 피해는 구슬이 적에게 닿을 때 들어간다.
    /// 맞히지 못해도 횟수가 줄고, 다 쓰면 지팡이가 사라진다.
    /// </summary>
    public bool TryMagicAttack()
    {
        if (PlayerRewards.Get(PlayerRewards.BoneStaff) < 1f || !TryStartAttack(staff, GameSound.StaffAttack))
            return false;

        PlayerRewards.Add(PlayerRewards.BoneStaff, -1f);
        SaveSystem.SaveCurrent();

        float damage = GetDamage(staff);
        Transform eye = playerCamera.transform;
        MagicProjectile.Launch(eye, eye.TransformPoint(magicOrigin), staff, magicColor, enemy => Damage(enemy, damage));
        return true;
    }

    /// <summary>공격할 수 있으면 스태미나를 쓰고 쿨다운을 시작한다.</summary>
    private bool TryStartAttack(Weapon used, GameSound sound)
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
        GameSoundPlayer.Play(sound);
        return true;
    }

    // 칼 펜던트의 공격력은 검과 지팡이에 똑같이 더한다.
    private static float GetDamage(Weapon used)
    {
        return used.Damage + PlayerRewards.Get(PlayerRewards.SwordPendant);
    }

    private void Damage(EnemyBase enemy, float damage)
    {
        GameSoundPlayer.PlayAt(GameSound.Hit, enemy.transform.position);
        float healthBefore = enemy.CurrentHealth;
        enemy.TakeDamage(damage);
        EnemyHealthUI.Show(enemy, healthBefore, transform);
    }
}
