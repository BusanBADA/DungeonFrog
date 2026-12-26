using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public static class AudioVolumeMenu
{
    // 소리 폴더와 믹서 그룹의 짝
    private static readonly (string folder, string group)[] Routes =
    {
        ("Assets/Audios/BGM/", "Master/BGM"),
        ("Assets/Audios/SFX_UI/", "Master/SFX/SFX_UI"),
        ("Assets/Audios/SFX_OBJECTS/", "Master/SFX/SFX_OBJECTS"),
        ("Assets/Audios/SFX_VOICE/", "Master/VOICE"),
        ("Assets/Audios/AMB/", "Master/AMB"),
    };

    [MenuItem("Tools/Audio/볼륨 조절")]
    private static void OpenSettings()
    {
        AudioVolumeSettings settings = LoadSettings();

        if (settings == null)
            return;

        Selection.activeObject = settings;
        EditorGUIUtility.PingObject(settings);
        EditorApplication.ExecuteMenuItem("Window/General/Inspector");
    }

    /// <summary>
    /// 열려 있는 씬(또는 프리팹 편집 화면)의 AudioSource 중 Output이 빈 것을 클립의 폴더에 맞는 그룹에 연결한다.
    /// </summary>
    [MenuItem("Tools/Audio/열린 씬의 소리를 볼륨 그룹에 연결")]
    public static void ConnectOpenScenes()
    {
        AudioVolumeSettings settings = LoadSettings();

        if (settings == null)
            return;

        int connected = 0;
        int skipped = 0;

        foreach (AudioSource source in Resources.FindObjectsOfTypeAll<AudioSource>())
        {
            if (EditorUtility.IsPersistent(source) || !IsInEditedScene(source.gameObject))
                continue;

            if (source.outputAudioMixerGroup != null)
                continue;

            AudioMixerGroup group = FindGroup(settings.Mixer, source.clip);

            if (group == null)
            {
                skipped++;
                Debug.LogWarning($"[AudioVolumeMenu] {source.name}: 클립이 비었거나 분류 폴더 밖에 있어 연결하지 못했습니다. Output을 직접 골라 주세요.", source);
                continue;
            }

            Undo.RecordObject(source, "소리를 볼륨 그룹에 연결");
            source.outputAudioMixerGroup = group;
            PrefabUtility.RecordPrefabInstancePropertyModifications(source);

            if (!Application.isPlaying)
                EditorSceneManager.MarkSceneDirty(source.gameObject.scene);

            connected++;
        }

        Debug.Log($"[AudioVolumeMenu] 연결 {connected}개, 연결하지 못함 {skipped}개");
    }

    private static bool IsInEditedScene(GameObject target)
    {
        PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();

        if (stage != null)
            return stage.IsPartOfPrefabContents(target);

        Scene scene = target.scene;
        return scene.IsValid() && scene.isLoaded && !EditorSceneManager.IsPreviewScene(scene);
    }

    private static AudioMixerGroup FindGroup(AudioMixer mixer, AudioClip clip)
    {
        string path = FindGroupPath(AssetDatabase.GetAssetPath(clip));

        if (path == null)
            return null;

        AudioMixerGroup[] found = mixer.FindMatchingGroups(path);
        return found.Length > 0 ? found[0] : null;
    }

    /// <summary>소리 파일이 있는 폴더에 맞는 믹서 그룹 경로. 분류 폴더 밖이면 null.</summary>
    public static string FindGroupPath(string clipPath)
    {
        foreach ((string folder, string group) in Routes)
        {
            if (clipPath.StartsWith(folder))
                return group;
        }

        return null;
    }

    private static AudioVolumeSettings LoadSettings()
    {
        AudioVolumeSettings settings = Resources.Load<AudioVolumeSettings>(AudioVolumeSettings.ResourcePath);

        if (settings == null || settings.Mixer == null)
        {
            Debug.LogError($"[AudioVolumeMenu] Resources/{AudioVolumeSettings.ResourcePath} 또는 믹서를 찾지 못했습니다.");
            return null;
        }

        return settings;
    }
}
