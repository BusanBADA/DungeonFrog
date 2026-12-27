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
    private bool initialized;
    private bool hasHit;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void Initialize(
        Vector3 direction,
        float damageAmount,
        GameSound sound
    )
    {
        damage = damageAmount;
        hurtSound = sound;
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
            player.TakeDamage(damage, hurtSound);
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