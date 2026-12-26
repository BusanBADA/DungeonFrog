
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;

    [Header("Attack Settings")]
    [SerializeField] private float attackDamage = 25f;
    [SerializeField] private float attackRange = 100f;
    [SerializeField] private float attackCooldown = 0.25f;

    [Header("Debug")]
    [SerializeField] private bool showDebugRay = true;

    private float nextAttackTime;

    private void Update()
    {
        if (Mouse.current == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryAttack();
        }
    }

    private void TryAttack()
    {
        if (Time.time < nextAttackTime)
            return;

        nextAttackTime =
            Time.time + attackCooldown;

        Vector3 origin =
            playerCamera.transform.position;

        Vector3 direction =
            playerCamera.transform.forward;

        if (showDebugRay)
        {
            Debug.DrawRay(
                origin,
                direction * attackRange,
                Color.red,
                1f
            );
        }

        if (Physics.Raycast(
            origin,
            direction,
            out RaycastHit hit,
            attackRange,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            EnemyBase enemy =
                hit.collider.GetComponentInParent<EnemyBase>();

            if (enemy != null)
            {
                enemy.TakeDamage(attackDamage);

                Debug.Log(
                    $"[PlayerCombat] {enemy.name} АјАн! " +
                    $"Damage: {attackDamage}"
                );
            }
        }
    }
}
