using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;

    [Header("Weapon")]
    [Tooltip("처음에 들고 있는 무기")]
    [SerializeField] private Weapon weapon;

    [Header("Debug")]
    [SerializeField] private bool showDebugRay = true;

    private PlayerStamina stamina;
    private PlayerFrogInteractor interactor;
    private float nextAttackTime;

    public Weapon CurrentWeapon => weapon;

    private void Awake()
    {
        stamina = GetComponent<PlayerStamina>();
        interactor = GetComponent<PlayerFrogInteractor>();
    }

    private void Update()
    {
        if (Mouse.current == null || UIFocus.BlocksInput)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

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
        if (weapon == null || Time.time < nextAttackTime)
            return false;

        if (stamina != null && !stamina.TryUse(weapon.StaminaCost))
            return false;

        nextAttackTime = Time.time + weapon.Cooldown;
        GameSoundPlayer.Play(GameSound.Attack);

        Ray aim = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (showDebugRay)
            Debug.DrawRay(aim.origin, aim.direction * weapon.Range, Color.red, 1f);

        EnemyBase enemy = weapon.FindTarget(aim);

        if (enemy != null)
        {
            GameSoundPlayer.PlayAt(GameSound.Hit, enemy.transform.position);
            enemy.TakeDamage(weapon.Damage);
        }

        return true;
    }
}
