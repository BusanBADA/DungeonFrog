using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>프로젝트(Assets)의 소리 파일이 바뀔 때마다 AudioVolumeSettings의 목록을 맞춘다.</summary>
public class AudioClipListSync : AssetPostprocessor
{
    private static readonly HashSet<string> AudioExtensions = new HashSet<string>
    {
        ".wav", ".ogg", ".mp3", ".aif", ".aiff", ".flac", ".mod", ".it", ".s3m", ".xm"
    };

    [InitializeOnLoadMethod]
    private static void SyncOnLoad()
    {
        Schedule();
    }

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (imported.Concat(deleted).Concat(moved).Any(IsAudio))
            Schedule();
    }

    private static bool IsAudio(string path)
    {
        return AudioExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());
    }

    private static void Schedule()
    {
        EditorApplication.delayCall -= Sync;
        EditorApplication.delayCall += Sync;
    }

    public static void Sync()
    {
        AudioVolumeSettings settings = Resources.Load<AudioVolumeSettings>(AudioVolumeSettings.ResourcePath);

        if (settings == null)
            return;

        List<AudioVolumeSettings.ClipVolume> old = settings.Clips;
        var synced = new List<AudioVolumeSettings.ClipVolume>();

        foreach (string path in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" })
                     .Select(AssetDatabase.GUIDToAssetPath)
                     .Distinct()
                     .OrderBy(path => path, System.StringComparer.Ordinal))
        {
            string guid = AssetDatabase.AssetPathToGUID(path);
            string name = Path.GetFileNameWithoutExtension(path);

            // 이름이 바뀐 파일은 guid로, 지웠다가 같은 이름으로 다시 넣은 파일은 이름으로 찾아 볼륨을 이어받는다.
            AudioVolumeSettings.ClipVolume previous =
                old.Find(entry => entry.guid == guid) ?? old.Find(entry => entry.name == name);

            synced.Add(new AudioVolumeSettings.ClipVolume
            {
                name = name,
                guid = guid,
                volume = previous != null ? previous.volume : 100f
            });
        }

        bool same = old.Count == synced.Count &&
                    old.Zip(synced, (a, b) => a.guid == b.guid && a.name == b.name).All(equal => equal);

        if (same)
            return;

        old.Clear();
        old.AddRange(synced);
        settings.ClearClipCache();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);
    }
}
