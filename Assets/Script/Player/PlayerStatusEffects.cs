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
/// 지금 실제로 거는 것은 향신료를 먹었을 때의 스프린트뿐이다. 기절과 출혈은 몬스터 공격이 생기면
/// Apply(StatusEffect.Stun, 초)처럼 부르고, 못 움직이거나 느려지는 효과는 IsActive로 확인해 따로 붙인다.
/// </summary>
public class PlayerStatusEffects : MonoBehaviour
{
    [Tooltip("스프린트가 걸린 동안의 달리기 속도 배율")]
    [SerializeField, Min(1f)] private float sprintSpeedRate = 2f;

    private static readonly int EffectCount = Enum.GetValues(typeof(StatusEffect)).Length;

    private readonly float[] remaining = new float[EffectCount];
    private readonly float[] durations = new float[EffectCount];

    public float SprintSpeedRate => IsActive(StatusEffect.Sprint) ? sprintSpeedRate : 1f;

    private void Update()
    {
        // 메뉴나 대화창이 열려 움직일 수 없는 동안에는 줄지 않는다.
        if (UIFocus.IsOpen)
            return;

        for (int i = 0; i < EffectCount; i++)
            remaining[i] = Mathf.Max(0f, remaining[i] - Time.deltaTime);
    }

    /// <summary>상태이상을 건다. 이미 걸려 있으면 겹치지 않고, 남은 시간이 더 짧을 때만 새로 시작한다.</summary>
    public void Apply(StatusEffect effect, float seconds)
    {
        int index = (int)effect;

        if (seconds <= remaining[index])
            return;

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
