using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class EnemyRockProjectile : MonoBehaviour
{
    [Header("Projectile")]
    [SerializeField] private float speed = 12f;
    [SerializeField] private float lifeTime = 5f;

    private Rigidbody rb;
    private float damage;
    private GameSound hurtSound;
    private HurtMark hurtMark;
    private Vector3 flyDirection;
    private float knockback;
    private bool initialized;
    private bool hasHit;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void Initialize(
        Vector3 direction,
        float damageAmount,
        GameSound sound,
        HurtMark mark,
        float knockbackDistance
    )
    {
        damage = damageAmount;
        hurtSound = sound;
        hurtMark = mark;
        flyDirection = direction;
        knockback = knockbackDistance;
        initialized = true;

        rb.linearVelocity = direction.normalized * speed;

        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryHit(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryHit(collision.collider);
    }

    private void TryHit(Collider other)
    {
        if (!initialized || hasHit)
            return;

        // Pass through the thrower and other monsters.
        if (other.GetComponentInParent<EnemyBase>() != null)
            return;

        PlayerHealth player =
            other.GetComponentInParent<PlayerHealth>();

        if (player != null)
        {
            hasHit = true;

            if (player.TakeDamage(damage, hurtSound) && player.TryGetComponent(out PlayerHurtEffects hurt))
                hurt.Play(hurtMark, flyDirection, knockback);

            Destroy(gameObject);
            return;
        }

        // �÷��̾ �ƴ� ���̳� ��ֹ����� ���� �������.
        if (!other.isTrigger)
        {
            hasHit = true;
            Destroy(gameObject);
        }
    }
}