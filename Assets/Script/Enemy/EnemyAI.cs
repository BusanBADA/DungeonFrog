
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private EnemyBase enemyBase;
    [SerializeField] private Transform throwPoint;
    [SerializeField] private GameObject rockPrefab;

    [Header("Detection")]
    [SerializeField] private float detectionRange = 15f;
    [SerializeField] private float meleeRange = 2.2f;
    [SerializeField] private float throwRange = 8f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float rotationSpeed = 10f;

    [Header("Attack")]
    [SerializeField] private float meleeDamage = 15f;
    [SerializeField] private float throwDamage = 10f;
    [SerializeField] private float attackCooldown = 2f;
    [SerializeField] private float attackLockDuration = 1.2f;
    [SerializeField] private float throwDelay = 0.55f;
    [SerializeField] private float meleeDelay = 0.45f;
    [SerializeField] private float meleeHitRadius = 1.2f;
    [SerializeField] private float meleeHitForwardOffset = 1f;

    [Header("Animation")]
    [SerializeField] private string runState = "Run";
    [SerializeField] private string meleeState = "";
    [SerializeField] private string throwState = "";
    [SerializeField] private float animationSpeedThreshold = 0.1f;

    [Header("Hit Sound")]
    [SerializeField] private GameSound meleeHurtSound = GameSound.HurtFist;
    [SerializeField] private GameSound throwHurtSound = GameSound.HurtFist;

    private NavMeshAgent agent;
    private PlayerHealth target;

    private float nextAttackTime;
    private bool isAttacking;
    private bool attackHit;
    private bool isRunPlaying;

    private Coroutine attackCoroutine;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (enemyBase == null)
            enemyBase = GetComponent<EnemyBase>();

        agent.speed = moveSpeed;
        agent.updatePosition = true;
        agent.updateRotation = true;

        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.enabled = true;
        }
        else
        {
            Debug.LogError("[EnemyAI] Animator를 찾을 수 없습니다.", this);
        }
    }

    private void Update()
    {
        if (enemyBase != null && enemyBase.IsDead)
        {
            StopMoving();
            return;
        }

        if (target == null || target.IsDead)
            FindTarget();

        if (target == null)
        {
            StopMoving();
            return;
        }

        float distance = Vector3.Distance(
            transform.position,
            target.transform.position
        );

        if (distance > detectionRange)
        {
            StopMoving();
            return;
        }

        FaceTarget();

        if (isAttacking)
            return;

        if (Time.time < nextAttackTime)
        {
            if (distance > meleeRange)
                ChaseTarget();
            else
                StopMoving();

            return;
        }

        if (distance <= meleeRange)
            StartAttack(false);
        else if (distance <= throwRange)
            StartAttack(true);
        else
            ChaseTarget();
    }

    private void FindTarget()
    {
        PlayerHealth[] players =
            FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);

        float nearestDistance = detectionRange;

        foreach (PlayerHealth player in players)
        {
            if (player == null || player.IsDead)
                continue;

            float distance = Vector3.Distance(
                transform.position,
                player.transform.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                target = player;
            }
        }
    }

    private void ChaseTarget()
    {
        if (!agent.isOnNavMesh)
            return;

        agent.isStopped = false;
        agent.SetDestination(target.transform.position);

        UpdateMovementAnimation();
    }

    private void UpdateMovementAnimation()
    {
        if (animator == null || isAttacking)
            return;

        bool moving = agent.velocity.sqrMagnitude >
                      animationSpeedThreshold * animationSpeedThreshold;

        if (moving)
        {
            if (!isRunPlaying)
            {
                PlayState(runState);
                isRunPlaying = true;
            }
        }
        else
        {
            StopRunAnimation();
        }
    }

    private void StopRunAnimation()
    {
        isRunPlaying = false;

        // 별도의 Idle이 없으므로 Run 애니메이션은 유지한다.
    }

    private void StopMoving()
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        StopRunAnimation();
    }

    private void FaceTarget()
    {
        if (target == null)
            return;

        Vector3 direction =
            target.transform.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion rotation = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            rotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private void StartAttack(bool ranged)
    {
        if (target == null)
            return;

        StopMoving();

        isAttacking = true;
        attackHit = false;

        nextAttackTime = Time.time + attackCooldown;

        string attackState = ranged ? throwState : meleeState;

        if (!string.IsNullOrEmpty(attackState))
            PlayState(attackState);

        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);

        attackCoroutine = StartCoroutine(
            AttackRoutine(ranged)
        );
    }

    private IEnumerator AttackRoutine(bool ranged)
    {
        float delay = ranged ? throwDelay : meleeDelay;

        yield return new WaitForSeconds(delay);

        if (target != null && !target.IsDead)
        {
            if (ranged)
                SpawnRock();
            else
                MeleeHit();
        }

        yield return new WaitForSeconds(
            Mathf.Max(0f, attackLockDuration - delay)
        );

        isAttacking = false;
        attackCoroutine = null;
    }

    private void MeleeHit()
    {
        if (attackHit)
            return;

        attackHit = true;

        Vector3 hitPosition =
            transform.position +
            transform.forward * meleeHitForwardOffset;

        Collider[] hits = Physics.OverlapSphere(
            hitPosition,
            meleeHitRadius,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider hit in hits)
        {
            PlayerHealth player =
                hit.GetComponentInParent<PlayerHealth>();

            if (player == null || player.IsDead)
                continue;

            player.TakeDamage(meleeDamage, meleeHurtSound);
            break;
        }
    }

    private void SpawnRock()
    {
        if (rockPrefab == null || throwPoint == null)
        {
            Debug.LogWarning(
                "[EnemyAI] Rock Prefab 또는 Throw Point가 연결되지 않았습니다.",
                this
            );
            return;
        }

        Vector3 targetPosition =
            target.transform.position + Vector3.up * 0.8f;

        Vector3 direction =
            (targetPosition - throwPoint.position).normalized;

        GameObject rock = Instantiate(
            rockPrefab,
            throwPoint.position,
            Quaternion.LookRotation(direction)
        );

        EnemyRockProjectile projectile =
            rock.GetComponent<EnemyRockProjectile>();

        if (projectile == null)
        {
            Debug.LogError(
                "[EnemyAI] Rock Prefab에 EnemyRockProjectile이 없습니다.",
                rock
            );

            Destroy(rock);
            return;
        }

        projectile.Initialize(
            direction,
            throwDamage,
            throwHurtSound
        );
    }

    private void PlayState(string stateName)
    {
        if (animator == null || string.IsNullOrEmpty(stateName))
            return;

        int stateHash = Animator.StringToHash(stateName);

        if (!animator.HasState(0, stateHash))
        {
            Debug.LogWarning(
                $"[EnemyAI] Animator에 '{stateName}' State가 없습니다.",
                this
            );
            return;
        }

        animator.CrossFadeInFixedTime(stateHash, 0.1f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, throwRange);
    }
}
