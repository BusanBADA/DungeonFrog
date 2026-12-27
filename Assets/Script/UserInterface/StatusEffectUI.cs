using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HP와 스태미나 막대 아래의 상태이상 아이콘. 걸려 있는 동안만 보이고, 둘레의 띠가 남은 시간만큼 줄어든다.
/// 위치, 크기, 띠 색은 InGameMenuUI 프리팹에서 바꾼다. 그림은 Assets/Sprites/UI의 UI_STATUS_* 파일이다.
/// </summary>
public class StatusEffectUI : MonoBehaviour
{
    [Serializable]
    private struct Slot
    {
        public StatusEffect effect;
        public GameObject root;
        [Tooltip("남은 시간 띠. 12시 방향부터 시계 방향으로 사라진다.")]
        public Image ring;
    }

    [SerializeField] private Slot[] slots;

    private PlayerStatusEffects effects;

    private void Update()
    {
        // 플레이어는 씬이 열린 뒤에 만들어지므로 찾을 때까지 계속 찾는다.
        if (effects == null)
            effects = FindFirstObjectByType<PlayerStatusEffects>();

        foreach (Slot slot in slots)
        {
            float ratio = effects != null ? effects.GetRatio(slot.effect) : 0f;
            bool isShown = ratio > 0f;

            if (slot.root.activeSelf != isShown)
                slot.root.SetActive(isShown);

            slot.ring.fillAmount = ratio;
        }
    }
}
