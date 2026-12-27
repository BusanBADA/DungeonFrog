using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 인벤토리에서 고른 메인·서브 재료를 우클릭을 꾹 눌러 먹고 HP를 회복한다 (기획서 2.2의 섭취로 회복, R014).
/// 손을 떼거나, 다른 칸을 고르거나, 맞거나, 창이 열리면 취소되고 재료는 남는다.
/// </summary>
[RequireComponent(typeof(PlayerInventory), typeof(PlayerHealth))]
public class PlayerEating : MonoBehaviour
{
    [Tooltip("우클릭을 누르고 있어야 하는 시간(초)")]
    [SerializeField, Min(0.1f)] private float eatTime = 3f;
    [SerializeField, Min(0f)] private float mainHeal = 40f;
    [SerializeField, Min(0f)] private float subHeal = 20f;
    [Tooltip("먹는 동안의 이동 속도 배율")]
    [SerializeField, Range(0f, 1f)] private float moveSpeedRate = 0.5f;

    private PlayerInventory inventory;
    private PlayerHealth health;
    private PlayerFrogInteractor interactor;
    private HeldDishView heldDish;
    private AudioSource loopSource;
    private ItemType eatingItem;
    private int eatingIndex;
    private float elapsed;

    public bool IsEating => eatingItem != ItemType.None;
    public float MoveSpeedRate => IsEating ? moveSpeedRate : 1f;

    /// <summary>"우클릭을 눌러 섭취"를 보여 줄 때인지. 보관대를 조준하면 우클릭은 재료 지정으로 쓴다.</summary>
    public bool ShowsPrompt => !IsEating && IsFree && !IsAimingStorage && GetHeal(inventory.SelectedItem) > 0f;

    private bool IsAimingStorage => interactor != null && interactor.IsAimingStorage;

    // 창이 열렸거나, 커서를 꺼냈거나, 채집하거나, 요리를 들고 있으면 먹을 수 없다.
    private bool IsFree =>
        !UIFocus.BlocksInput &&
        !UIFocus.IsCursorHeld &&
        !health.IsDead &&
        (interactor == null || !interactor.IsGathering) &&
        (heldDish == null || !heldDish.IsHolding);

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        health = GetComponent<PlayerHealth>();
        interactor = GetComponent<PlayerFrogInteractor>();
        heldDish = GetComponent<HeldDishView>();
        health.OnHurt += Cancel;
    }

    private void OnDestroy()
    {
        health.OnHurt -= Cancel;
    }

    private void OnDisable()
    {
        Cancel();
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;

        if (IsEating)
            Continue();
        else if (Mouse.current.rightButton.wasPressedThisFrame && IsFree && !IsAimingStorage)
            TryBegin();
    }

    /// <summary>먹었을 때의 회복량. 먹을 수 없는 것(향신료, 빈 칸)은 0.</summary>
    public float GetHeal(ItemType item)
    {
        if (item >= ItemType.MainIngredient_A && item <= ItemType.MainIngredient_C)
            return mainHeal;

        if (item >= ItemType.SubIngredient_A && item <= ItemType.SubIngredient_C)
            return subHeal;

        return 0f;
    }

    private void TryBegin()
    {
        ItemType item = inventory.SelectedItem;

        if (item == ItemType.None)
            return;

        if (GetHeal(item) <= 0f)
        {
            Deny($"{ItemNames.Get(item)}: 먹을 수 없습니다.");
            return;
        }

        if (health.Current >= health.Max)
        {
            Deny("HP가 가득 차 있어 먹지 않아도 됩니다.");
            return;
        }

        eatingItem = item;
        eatingIndex = inventory.SelectedIndex;
        elapsed = 0f;
        ShowProgress();
        PlayLoop();
    }

    private void Continue()
    {
        if (!IsFree ||
            !Mouse.current.rightButton.isPressed ||
            inventory.SelectedIndex != eatingIndex ||
            inventory.SelectedItem != eatingItem)
        {
            Cancel();
            return;
        }

        elapsed += Time.deltaTime;
        ShowProgress();

        if (elapsed >= eatTime)
            Finish();
    }

    private void Finish()
    {
        ItemType item = eatingItem;
        float before = health.Current;

        Cancel();

        if (!health.Heal(GetHeal(item)))
            return;

        inventory.RemoveAt(eatingIndex);
        GameHUD.ShowMessage($"{ItemNames.Get(item)} 섭취: HP +{Mathf.RoundToInt(health.Current - before)}");
    }

    private void Cancel()
    {
        if (!IsEating)
            return;

        eatingItem = ItemType.None;
        GatherProgressUI.Hide();

        if (loopSource != null)
            loopSource.Stop();
    }

    private void ShowProgress()
    {
        GatherProgressUI.Show(Mathf.Clamp01(elapsed / eatTime), "먹는 중...");
    }

    private void PlayLoop()
    {
        if (loopSource == null)
        {
            GameSoundSettings settings = GameSoundSettings.Load();

            if (settings == null)
                return;

            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.playOnAwake = false;
            loopSource.loop = true;
            loopSource.clip = settings.EatLoop;
            loopSource.outputAudioMixerGroup = settings.ObjectsOutput;
        }

        loopSource.Play();
    }

    private static void Deny(string message)
    {
        GameHUD.ShowMessage(message);
        UISoundPlayer.Play(UISoundType.Deny);
    }
}
