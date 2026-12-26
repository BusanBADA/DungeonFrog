using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AudioVolumeSettings를 게임에 적용한다. 게임이 시작될 때 자동으로 만들어지므로 씬에 직접 넣지 않는다.
/// 분류별 볼륨은 믹서에, 소리 파일별 볼륨은 각 AudioSource의 volume에 곱해서 적용한다.
/// </summary>
[AddComponentMenu("")]
[DefaultExecutionOrder(10000)]
public class AudioVolumeApplier : MonoBehaviour
{
    private struct SourceState
    {
        public float original; // 게임 코드나 인스펙터가 정한 volume
        public float applied;  // 소리 파일별 볼륨을 곱해 넣은 volume
    }

    private readonly Dictionary<AudioSource, SourceState> states = new Dictionary<AudioSource, SourceState>();
    private readonly List<AudioSource> destroyed = new List<AudioSource>();

    public static AudioVolumeApplier Instance { get; private set; }

    public AudioVolumeSettings Settings { get; set; }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        Settings.Apply();
    }

    private void LateUpdate()
    {
        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);

        foreach (AudioSource source in sources)
            ApplyClipVolume(source);

        if (states.Count > sources.Length * 2 + 32)
            ForgetDestroyedSources();
    }

    private void ApplyClipVolume(AudioSource source)
    {
        float current = source.volume;

        // 마지막에 넣은 값과 다르면 다른 코드가 volume을 새로 정한 것이다.
        if (!states.TryGetValue(source, out SourceState state) || current != state.applied)
            state.original = current;

        float target = state.original * Settings.GetClipGain(source.clip);

        if (current != target)
            source.volume = target;

        state.applied = source.volume;
        states[source] = state;
    }

    private void ForgetDestroyedSources()
    {
        destroyed.Clear();

        foreach (AudioSource source in states.Keys)
        {
            if (source == null)
                destroyed.Add(source);
        }

        foreach (AudioSource source in destroyed)
            states.Remove(source);
    }

    /// <summary>source.volume에 이미 곱해져 있는 소리 파일별 볼륨</summary>
    public float GetAppliedGain(AudioSource source)
    {
        return states.TryGetValue(source, out SourceState state) &&
               source.volume == state.applied && state.original > 0f
            ? state.applied / state.original
            : 1f;
    }
}

public static class AudioVolumeExtensions
{
    /// <summary>
    /// AudioSource.PlayOneShot 대신 쓴다. PlayOneShot은 어떤 파일을 재생하는지 밖에서 알 수 없어
    /// 소리 파일별 볼륨이 적용되지 않기 때문이다.
    /// </summary>
    public static void PlayOneShotWithVolume(this AudioSource source, AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null)
            return;

        AudioVolumeApplier applier = AudioVolumeApplier.Instance;

        if (applier != null)
        {
            volumeScale *= applier.Settings.GetClipGain(clip);

            // source에 다른 클립이 걸려 있으면 그 클립의 볼륨이 이미 곱해져 있으므로 되돌린다.
            float appliedGain = applier.GetAppliedGain(source);

            if (appliedGain > 0f)
                volumeScale /= appliedGain;
        }

        source.PlayOneShot(clip, volumeScale);
    }
}
