using System;
using UnityEngine;

/// <summary>화면에 아이콘으로 보여 주는 상태이상.</summary>
public enum StatusEffect
{
    Stun,
    Bleed,
    Sprint
}

/// <summary>
/// 플레이어에게 걸린 상태이상과 남은 시간 (기획서 2.2). 아이콘은 StatusEffectUI가 그린다.
/// 스프린트는 향신료를 먹으면, 출혈과 기절은 늑대와 걷는 나무의 근접 공격(EnemyAI)에 맞으면 걸린다.
/// 기절하면 이동, 점프, 공격, 먹기를 할 수 없고 시점은 돌릴 수 있다.
/// </summary>
public class PlayerStatusEffects : MonoBehaviour
{
    [Tooltip("스프린트가 걸린 동안의 달리기 속도 배율")]
    [SerializeField, Min(1f)] private float sprintSpeedRate = 2f;

    [Tooltip("출혈이 걸린 동안의 이동 속도 배율")]
    [SerializeField, Range(0f, 1f)] private float bleedSpeedRate = 0.8f;
    [Tooltip("기절이 풀린 뒤 다시 기절하지 않는 시간(초)")]
    [SerializeField, Min(0f)] private float stunImmunity = 2f;

    private static readonly int EffectCount = Enum.GetValues(typeof(StatusEffect)).Length;

    private readonly float[] remaining = new float[EffectCount];
    private readonly float[] durations = new float[EffectCount];

    public float SprintSpeedRate => IsActive(StatusEffect.Sprint) ? sprintSpeedRate : 1f;

    public float MoveSpeedRate => IsActive(StatusEffect.Bleed) ? bleedSpeedRate : 1f;
    public bool IsStunned => IsActive(StatusEffect.Stun);

    private float stunImmunityLeft;

    private void Update()
    {
        // 메뉴나 대화창이 열려 움직일 수 없는 동안에는 줄지 않는다.
        if (UIFocus.IsOpen)
            return;

        if (!IsStunned)
            stunImmunityLeft = Mathf.Max(0f, stunImmunityLeft - Time.deltaTime);

        for (int i = 0; i < EffectCount; i++)
            remaining[i] = Mathf.Max(0f, remaining[i] - Time.deltaTime);
    }

    /// <summary>상태이상을 건다. 이미 걸려 있으면 겹치지 않고, 남은 시간이 더 짧을 때만 새로 시작한다.</summary>
    public void Apply(StatusEffect effect, float seconds)
    {
        int index = (int)effect;

        if (seconds <= remaining[index])
            return;

        if (effect == StatusEffect.Stun)
        {
            if (IsStunned || stunImmunityLeft > 0f)
                return;

            stunImmunityLeft = stunImmunity;
        }

        remaining[index] = seconds;
        durations[index] = seconds;
    }

    public bool IsActive(StatusEffect effect) => remaining[(int)effect] > 0f;

    /// <summary>남은 시간의 비율. 막 걸렸을 때 1, 끝나면 0.</summary>
    public float GetRatio(StatusEffect effect)
    {
        int index = (int)effect;
        return remaining[index] > 0f ? remaining[index] / durations[index] : 0f;
    }
}
