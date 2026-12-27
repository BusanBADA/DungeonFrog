using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 채집처럼 E를 꾹 눌러 채우는 행동 (기획서 2.2). PlayerFrogInteractor가 만들어 쓴다.
/// E에서 손을 떼거나, 대상에서 시선이 벗어나거나, 멀어지거나, 맞으면 취소되고 처음부터 다시 해야 한다.
/// </summary>
[AddComponentMenu("")]
public class PlayerGathering : MonoBehaviour
{
    private PlayerHealth health;
    private AudioSource loopSource;
    private IHoldInteractable target;
    private float elapsed;

    public bool IsGathering => target != null;
    public float Progress => IsGathering ? Mathf.Clamp01(elapsed / target.HoldTime) : 0f;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();

        if (health != null)
            health.OnHurt += Cancel;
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
        target = newTarget;
        elapsed = 0f;

        GatherProgressUI.Show(0f);
        PlayLoop();
    }

    /// <summary>aimed는 지금 조준한 대상. 다 채운 순간에만 true를 돌려준다.</summary>
    public bool Tick(IInteractable aimed)
    {
        if (!IsGathering)
            return false;

        if (aimed != target || Keyboard.current == null || !Keyboard.current.eKey.isPressed)
        {
            Cancel();
            return false;
        }

        elapsed += Time.deltaTime;
        GatherProgressUI.Show(Progress);

        if (elapsed < target.HoldTime)
            return false;

        Cancel();
        return true;
    }

    public void Cancel()
    {
        if (!IsGathering)
            return;

        target = null;
        GatherProgressUI.Hide();

        if (loopSource != null)
            loopSource.Stop();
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
            loopSource.clip = settings.GatherLoop;
            loopSource.outputAudioMixerGroup = settings.ObjectsOutput;
        }

        loopSource.Play();
    }
}
