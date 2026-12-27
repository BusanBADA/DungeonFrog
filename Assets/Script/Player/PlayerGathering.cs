
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// E키를 꾹 눌러 채집하는 행동.
/// </summary>
[AddComponentMenu("")]
public class PlayerGathering : MonoBehaviour
{
    private PlayerHealth health;
    private AudioSource loopSource;
    private IHoldInteractable target;
    private CursorGatherUI gatherUI;
    private float elapsed;

    public bool IsGathering => target != null;

    public float Progress =>
        IsGathering ? Mathf.Clamp01(elapsed / target.HoldTime) : 0f;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();

        if (health != null)
            health.OnHurt += Cancel;
    }

    private void Start()
    {
        gatherUI = FindFirstObjectByType<CursorGatherUI>();

        if (gatherUI == null)
            Debug.LogError("[PlayerGathering] CursorGatherUI를 찾을 수 없습니다.");
        else
            gatherUI.Hide();
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnHurt -= Cancel;
    }

    private void OnDisable()
    {
        Cancel();
    }

    public void Begin(IHoldInteractable newTarget)
    {
        if (newTarget == null)
            return;

        target = newTarget;
        elapsed = 0f;

        Debug.Log($"[Gather] 채집 시작: {newTarget.HoldingPrompt}");

        UpdateUI();
        PlayLoop();
    }

    public bool Tick(IInteractable aimed)
    {
        if (!IsGathering)
            return false;

        if (aimed != target ||
            Keyboard.current == null ||
            !Keyboard.current.eKey.isPressed)
        {
            Cancel();
            return false;
        }

        elapsed += Time.deltaTime;
        UpdateUI();

        if (elapsed < target.HoldTime)
            return false;

        Cancel();
        return true;
    }

    private void UpdateUI()
    {
        if (gatherUI != null)
            gatherUI.Show(Progress);
    }

    public void Cancel()
    {
        if (target == null)
            return;

        target = null;
        elapsed = 0f;

        if (gatherUI != null)
            gatherUI.Hide();

        if (loopSource != null)
            loopSource.Stop();
    }

    private void PlayLoop()
    {
        if (loopSource == null)
        {
            GameSoundSettings settings = GameSoundSettings.Load();

            if (settings == null || settings.GatherLoop == null)
                return;

            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.playOnAwake = false;
            loopSource.loop = true;
            loopSource.clip = settings.GatherLoop;
            loopSource.outputAudioMixerGroup = settings.ObjectsOutput;
        }

        if (!loopSource.isPlaying)
            loopSource.Play();
    }
}
