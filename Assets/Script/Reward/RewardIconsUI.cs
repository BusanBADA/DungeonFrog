using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>HP 막대 오른쪽에 얻은 보상의 작은 아이콘과 합계 수치를 보여준다. 위치와 크기는 InGameMenuUI 프리팹에서 바꾼다.</summary>
public class RewardIconsUI : MonoBehaviour
{
    [Serializable]
    private struct Slot
    {
        public GameObject root;
        public Image icon;
        public TMP_Text amount;
    }

    [SerializeField] private Slot[] slots;

    private RewardTable table;

    private void Awake()
    {
        table = RewardTable.Load();
    }

    private void OnEnable()
    {
        PlayerRewards.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        PlayerRewards.Changed -= Refresh;
    }

    private void Refresh()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            RewardRecord record = i < PlayerRewards.All.Count ? PlayerRewards.All[i] : null;
            RewardTable.Reward reward = record != null ? table.Find(record.id) : null;

            slots[i].root.SetActive(reward != null);

            if (reward == null)
                continue;

            slots[i].icon.sprite = reward.icon;
            slots[i].amount.text = reward.Format(record.amount);
        }
    }
}
