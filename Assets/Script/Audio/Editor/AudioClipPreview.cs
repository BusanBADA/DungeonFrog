using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>소리 파일을 지금 설정한 볼륨(파일별 x 분류별 x 전체)으로 에디터에서 들려준다.</summary>
public static class AudioClipPreview
{
    private static readonly System.Type AudioUtil = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");

    private static AudioClip scaledClip;

    public static void Play(AudioVolumeSettings settings, string path)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        if (clip == null)
            return;

        AudioClip scaled = CreateScaledClip(clip, settings.GetClipGain(clip) * settings.GetChannelGain(AudioVolumeMenu.FindGroupPath(path)));

        if (scaled == null)
        {
            Debug.LogWarning($"[AudioClipPreview] {clip.name}: Load Type이 Decompress On Load가 아니어서 미리 들을 수 없습니다. 게임에는 볼륨이 적용됩니다.", clip);
            return;
        }

        Invoke("StopAllPreviewClips");

        if (scaledClip != null)
            Object.DestroyImmediate(scaledClip);

        scaledClip = scaled;
        Invoke("PlayPreviewClip", scaledClip, 0, false);
    }

    public static AudioClip CreateScaledClip(AudioClip clip, float gain)
    {
        if (clip.loadType != AudioClipLoadType.DecompressOnLoad || !clip.LoadAudioData())
            return null;

        var samples = new float[clip.samples * clip.channels];

        if (!clip.GetData(samples, 0))
            return null;

        for (int i = 0; i < samples.Length; i++)
            samples[i] *= gain;

        AudioClip scaled = AudioClip.Create(clip.name, clip.samples, clip.channels, clip.frequency, false);
        scaled.hideFlags = HideFlags.HideAndDontSave;
        scaled.SetData(samples, 0);
        return scaled;
    }

    private static void Invoke(string method, params object[] arguments)
    {
        MethodInfo info = AudioUtil?.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        if (info == null)
            Debug.LogWarning($"[AudioClipPreview] 이 유니티 버전에서는 미리 듣기를 쓸 수 없습니다 ({method}).");
        else
            info.Invoke(null, arguments);
    }
}
