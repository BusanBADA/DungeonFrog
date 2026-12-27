using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// 게임 전체의 볼륨을 한 곳에서 조절하는 설정.
/// 메뉴 Tools > Audio > 볼륨 조절 로 연다. 플레이 중에 바꾸면 바로 들리고, 바꾼 값은 그대로 남는다.
/// 소리는 AudioSource의 Output이 GameAudioMixer의 그룹으로 연결되어 있어야 조절된다.
/// </summary>
public class AudioVolumeSettings : ScriptableObject
{
    [Serializable]
    public struct Channel
    {
        [Range(0f, 100f)] public float volume;
        public bool mute;

        public Channel(float volume)
        {
            this.volume = volume;
            mute = false;
        }

        public float Decibels =>
            mute || volume <= 0f
                ? MinDecibels
                : Mathf.Max(MinDecibels, 20f * Mathf.Log10(volume / 100f));
    }

    [Serializable]
    public class ClipVolume
    {
        public string name;
        [HideInInspector] public string guid;
        [Range(0f, 100f)] public float volume = 100f;
    }

    public const string ResourcePath = "Audio/AudioVolumeSettings";

    private const float MinDecibels = -80f;

    [SerializeField, HideInInspector] private AudioMixer mixer;

    [Header("전체")]
    [SerializeField] private Channel master = new Channel(100f);

    [Header("배경음악, 징글 (Audios/BGM)")]
    [SerializeField] private Channel bgm = new Channel(100f);

    [Header("효과음 전체 (UI + 오브젝트)")]
    [SerializeField] private Channel sfx = new Channel(100f);

    [Header("효과음 - UI (Audios/SFX_UI)")]
    [SerializeField] private Channel sfxUI = new Channel(100f);

    [Header("효과음 - 오브젝트 (Audios/SFX_OBJECTS)")]
    [SerializeField] private Channel sfxObjects = new Channel(100f);

    [Header("목소리 (Audios/SFX_VOICE)")]
    [SerializeField] private Channel voice = new Channel(100f);

    [Header("환경음 (AMB, 아직 소리 없음)")]
    [SerializeField] private Channel amb = new Channel(100f);

    // 프로젝트의 소리 파일 목록. 파일이 추가, 삭제되거나 이름이 바뀌면 에디터가 자동으로 맞춘다.
    [SerializeField, HideInInspector] private List<ClipVolume> clips = new List<ClipVolume>();

    private Dictionary<string, float> gainsByName;
    private readonly Dictionary<AudioClip, float> gainsByClip = new Dictionary<AudioClip, float>();

    public AudioMixer Mixer => mixer;
    public List<ClipVolume> Clips => clips;

    /// <summary>소리 파일 하나의 볼륨(0~1). 목록에 없는 소리는 1이다.</summary>
    public float GetClipGain(AudioClip clip)
    {
        if (clip == null)
            return 1f;

        if (gainsByClip.TryGetValue(clip, out float gain))
            return gain;

        if (gainsByName == null)
        {
            gainsByName = new Dictionary<string, float>();

            foreach (ClipVolume entry in clips)
                gainsByName[entry.name] = Mathf.Clamp01(entry.volume / 100f);
        }

        if (!gainsByName.TryGetValue(clip.name, out gain))
            gain = 1f;

        gainsByClip[clip] = gain;
        return gain;
    }

    public void ClearClipCache()
    {
        gainsByName = null;
        gainsByClip.Clear();
    }

    /// <summary>현재 값을 믹서에 적용한다. 믹서 값은 플레이 중에만 바뀐다.</summary>
    public void Apply()
    {
        if (mixer == null)
        {
            Debug.LogError("[AudioVolumeSettings] 믹서가 비어 있습니다.", this);
            return;
        }

        ProfileData player = PlayerProfile.Data;

        Apply("MasterVolume", master);
        Apply("BGMVolume", bgm, player.bgm_volume);
        Apply("SFXVolume", sfx, player.sfx_volume);
        Apply("SFX_UIVolume", sfxUI);
        Apply("SFX_OBJECTSVolume", sfxObjects);
        Apply("VOICEVolume", voice, player.voice_volume);
        Apply("AMBVolume", amb, player.amb_volume);
    }

    // playerVolume은 플레이어가 설정 화면에서 정한 음량(0~100)이다.
    private void Apply(string parameter, Channel channel, float playerVolume = 100f)
    {
        float decibels = Mathf.Max(MinDecibels, channel.Decibels + new Channel(playerVolume).Decibels);

        if (!mixer.SetFloat(parameter, decibels))
            Debug.LogError($"[AudioVolumeSettings] 믹서에 {parameter} 값이 없습니다.", this);
    }

#if UNITY_EDITOR
    /// <summary>믹서 그룹 경로에 적용되는 분류별 볼륨과 전체 볼륨의 곱(0~1). 에디터 미리 듣기에 쓴다.</summary>
    public float GetChannelGain(string groupPath)
    {
        float decibels = master.Decibels;

        switch (groupPath)
        {
            case "Master/BGM": decibels += bgm.Decibels; break;
            case "Master/SFX/SFX_UI": decibels += sfx.Decibels + sfxUI.Decibels; break;
            case "Master/SFX/SFX_OBJECTS": decibels += sfx.Decibels + sfxObjects.Decibels; break;
            case "Master/VOICE": decibels += voice.Decibels; break;
            case "Master/AMB": decibels += amb.Decibels; break;
        }

        return decibels <= MinDecibels ? 0f : Mathf.Pow(10f, decibels / 20f);
    }

    private void OnValidate()
    {
        ClearClipCache();

        if (Application.isPlaying && mixer != null)
            Apply();
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplyOnStart()
    {
        AudioVolumeSettings settings = Resources.Load<AudioVolumeSettings>(ResourcePath);

        if (settings == null)
        {
            Debug.LogError($"[AudioVolumeSettings] Resources/{ResourcePath} 가 없습니다.");
            return;
        }

        // 믹서는 첫 Start 전에 넣은 값을 버리므로 Start에서 적용한다.
        // 이 오브젝트가 설정을 붙잡고 있어 씬이 바뀌어도 믹서 값이 초기화되지 않는다.
        GameObject holder = new GameObject(nameof(AudioVolumeApplier));
        DontDestroyOnLoad(holder);
        holder.AddComponent<AudioVolumeApplier>().Settings = settings;
    }
}
