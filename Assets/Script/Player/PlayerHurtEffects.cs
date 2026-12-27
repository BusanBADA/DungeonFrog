using UnityEngine;

/// <summary>
/// 맞았을 때의 효과 (기획서 2.2). 붉은 화면은 모든 피해에 나오고,
/// 깨진 자국, 밀려남, 화면 진동은 몬스터의 공격이 실제로 맞았을 때 Play를 불러 나오게 한다.
/// 밀려나는 거리는 몬스터 프리팹의 EnemyAI에, 자국의 모양과 시간은 HurtScreenUI 프리팹에 있다.
/// 출혈과 기절은 PlayerStatusEffects가 맡는다.
/// </summary>
[RequireComponent(typeof(PlayerHealth), typeof(PlayerController))]
public class PlayerHurtEffects : MonoBehaviour
{
    [Header("밀려남")]
    [Tooltip("밀려나는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.05f)] private float knockbackTime = 0.25f;
    [Tooltip("밀려날 때 위로 뜨는 높이(m)")]
    [SerializeField, Min(0f)] private float hopHeight = 0.08f;
    [Tooltip("한 번 밀려난 뒤 다시 밀리지 않는 시간(초). 여러 마리에게 맞아도 계속 밀리지 않게 한다.")]
    [SerializeField, Min(0f)] private float knockbackInterval = 1f;

    [Header("화면 진동")]
    [SerializeField, Min(0f)] private float shakeTime = 0.2f;
    [SerializeField, Min(0f)] private float shakeAngle = 0.8f;
    [Tooltip("주먹에 맞았을 때의 큰 진동")]
    [SerializeField, Min(0f)] private float heavyShakeTime = 0.5f;
    [SerializeField, Min(0f)] private float heavyShakeAngle = 2.5f;

    private const float ShakeSpeed = 22f;

    private PlayerHealth health;
    private PlayerController controller;
    private Transform view;

    private float nextKnockbackTime;
    private float shakeDuration;
    private float shakeLeft;
    private float shakeStrength;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        controller = GetComponent<PlayerController>();
        view = GetComponentInChildren<Camera>().transform;

        health.OnHurt += HurtScreenUI.Flash;
        health.OnDied += Clear;

        // 다시 시작했을 때 이전 판의 자국이 남지 않게 한다.
        HurtScreenUI.Clear();
    }

    private void OnDestroy()
    {
        health.OnHurt -= HurtScreenUI.Flash;
        health.OnDied -= Clear;
        HurtScreenUI.Clear();
    }

    /// <summary>TakeDamage가 true일 때만 부른다. direction은 밀려나는 방향, knockback은 거리(m)이다.</summary>
    public void Play(HurtMark mark, Vector3 direction, float knockback)
    {
        if (health.IsDead)
            return;

        HurtScreenUI.AddMark(mark);
        Shake(mark == HurtMark.Fist);

        if (Time.time < nextKnockbackTime)
            return;

        if (controller.Knockback(direction, knockback, knockbackTime, hopHeight))
            nextKnockbackTime = Time.time + knockbackInterval;
    }

    private void Shake(bool heavy)
    {
        shakeDuration = shakeLeft = heavy ? heavyShakeTime : shakeTime;
        shakeStrength = heavy ? heavyShakeAngle : shakeAngle;
    }

    private void Clear()
    {
        HurtScreenUI.Clear();
        shakeLeft = 0f;
        view.localRotation = Quaternion.identity;
    }

    // 시점 회전은 카메라의 부모가 맡으므로 카메라 자신만 흔든다. 자리는 옮기지 않아 벽을 뚫고 보이지 않는다.
    private void LateUpdate()
    {
        if (shakeLeft <= 0f || Time.deltaTime <= 0f)
            return;

        shakeLeft -= Time.deltaTime;

        if (shakeLeft <= 0f)
        {
            view.localRotation = Quaternion.identity;
            return;
        }

        float angle = shakeStrength * shakeLeft / shakeDuration;
        float time = Time.time * ShakeSpeed;

        view.localRotation = Quaternion.Euler(
            Wave(time, 0f) * angle,
            Wave(time, 10f) * angle,
            Wave(time, 20f) * angle);
    }

    private static float Wave(float time, float seed) => Mathf.PerlinNoise(time, seed) * 2f - 1f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private int testCount;

    /// <summary>개발용 K키: 누를 때마다 할큄, 공, 주먹 자국을 차례로 보여 주며 뒤로 밀려난다.</summary>
    public void PlayTest()
    {
        HurtMark mark = HurtMark.Scratch + testCount++ % 3;
        Play(mark, -transform.forward, mark == HurtMark.Rock ? 2.5f : 1f);
    }
#endif
}
