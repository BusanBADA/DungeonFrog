using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 게임 효과음을 재생한다. 처음 재생할 때 자동으로 만들어지므로 씬에 직접 넣지 않는다.
/// 소리를 낸 오브젝트가 바로 없어져도(몬스터 사망, 줍기) 소리는 끝까지 난다.
/// 버튼, 안내처럼 화면에서 나는 소리는 UISoundPlayer를 쓴다.
/// </summary>
[AddComponentMenu("")]
public class GameSoundPlayer : MonoBehaviour
{
    private const int SourceCount = 12;

    // 같은 소리가 한꺼번에 겹쳐 커지지 않게 한다 (기획서 8.1)
    private const float RepeatDelay = 0.1f;

    private static GameSoundPlayer instance;

    private readonly Dictionary<GameSound, float> lastPlayTimes = new Dictionary<GameSound, float>();
    private readonly AudioSource[] sources = new AudioSource[SourceCount];

    private GameSoundSettings settings;
    private int nextSource;

    /// <summary>플레이어가 내는 소리. 방향 없이 들린다.</summary>
    public static void Play(GameSound sound, float pitch = 1f)
    {
        if (instance != null || Create())
            instance.PlayInternal(sound, Vector3.zero, false, pitch);
    }

    /// <summary>position에서 나는 소리. 멀면 작게 들린다.</summary>
    public static void PlayAt(GameSound sound, Vector3 position)
    {
        if (instance != null || Create())
            instance.PlayInternal(sound, position, true, 1f);
    }

    /// <summary>3D 소리의 거리 설정. 직접 AudioSource를 만들 때도 같은 값을 쓴다.</summary>
    public static void SetUpWorldSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = 25f;
    }

    private static bool Create()
    {
        GameSoundSettings settings = GameSoundSettings.Load();

        if (settings == null)
            return false;

        GameObject holder = new GameObject(nameof(GameSoundPlayer));
        DontDestroyOnLoad(holder);

        instance = holder.AddComponent<GameSoundPlayer>();
        instance.settings = settings;

        for (int i = 0; i < SourceCount; i++)
        {
            GameObject child = new GameObject($"Source{i + 1}");
            child.transform.SetParent(holder.transform);
            instance.sources[i] = child.AddComponent<AudioSource>();
            SetUpWorldSource(instance.sources[i]);
        }

        // 처음 재생할 때 파일을 읽느라 늦지 않게 미리 읽는다.
        foreach (GameSound sound in Enum.GetValues(typeof(GameSound)))
        {
            AudioClip clip = settings.GetClip(sound);

            if (clip != null)
                clip.LoadAudioData();
        }

        return true;
    }

    private void PlayInternal(GameSound sound, Vector3 position, bool inWorld, float pitch)
    {
        AudioClip clip = settings.GetClip(sound);

        if (clip == null)
            return;

        if (lastPlayTimes.TryGetValue(sound, out float lastTime) && Time.unscaledTime - lastTime < RepeatDelay)
            return;

        lastPlayTimes[sound] = Time.unscaledTime;

        AudioSource source = TakeSource();
        source.transform.position = position;
        source.spatialBlend = inWorld ? 1f : 0f;
        source.pitch = pitch;
        source.outputAudioMixerGroup = settings.GetOutput(sound);
        source.PlayOneShotWithVolume(clip);
    }

    /// <summary>쉬고 있는 AudioSource. 모두 쓰는 중이면 가장 먼저 쓴 것을 멈추고 쓴다.</summary>
    private AudioSource TakeSource()
    {
        for (int i = 0; i < SourceCount; i++)
        {
            int index = (nextSource + i) % SourceCount;

            if (!sources[index].isPlaying)
            {
                nextSource = (index + 1) % SourceCount;
                return sources[index];
            }
        }

        AudioSource oldest = sources[nextSource];
        nextSource = (nextSource + 1) % SourceCount;
        oldest.Stop();
        return oldest;
    }
}
