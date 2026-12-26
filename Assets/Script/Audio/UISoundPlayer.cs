using UnityEngine;

/// <summary>
/// UI 소리를 재생한다. 처음 재생할 때 자동으로 만들어지므로 씬에 직접 넣지 않는다.
/// 씬이 바뀌어도 남아 있어 버튼을 눌러 씬을 옮길 때 소리가 끊기지 않는다.
/// </summary>
[AddComponentMenu("")]
public class UISoundPlayer : MonoBehaviour
{
    private static UISoundPlayer instance;

    private UISoundSettings settings;
    private AudioSource source;

    public static void Play(UISoundType type)
    {
        if (instance == null && !Create())
            return;

        instance.source.PlayOneShotWithVolume(instance.settings.GetClip(type));
    }

    private static bool Create()
    {
        UISoundSettings settings = Resources.Load<UISoundSettings>(UISoundSettings.ResourcePath);

        if (settings == null)
        {
            Debug.LogError($"[UISoundPlayer] Resources/{UISoundSettings.ResourcePath} 가 없습니다.");
            return false;
        }

        GameObject holder = new GameObject(nameof(UISoundPlayer));
        DontDestroyOnLoad(holder);

        instance = holder.AddComponent<UISoundPlayer>();
        instance.settings = settings;
        instance.source = holder.AddComponent<AudioSource>();
        instance.source.playOnAwake = false;
        instance.source.spatialBlend = 0f;
        instance.source.ignoreListenerPause = true;
        instance.source.outputAudioMixerGroup = settings.Output;
        return true;
    }
}
