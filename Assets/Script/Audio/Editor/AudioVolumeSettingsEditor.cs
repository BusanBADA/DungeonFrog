using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>볼륨 조절 창. 위에는 분류별 볼륨, 아래에는 소리 파일별 볼륨이 나온다.</summary>
[CustomEditor(typeof(AudioVolumeSettings))]
public class AudioVolumeSettingsEditor : Editor
{
    private readonly HashSet<string> closedFolders = new HashSet<string>();
    private string search = "";

    private void OnEnable()
    {
        AudioClipListSync.Sync();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawPropertiesExcluding(serializedObject, "m_Script");

        EditorGUILayout.Space(16f);
        DrawClips(serializedObject.FindProperty("clips"));

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawClips(SerializedProperty clips)
    {
        EditorGUILayout.LabelField($"소리 파일별 볼륨 ({clips.arraySize}개)", EditorStyles.boldLabel);
        search = EditorGUILayout.TextField("이름으로 찾기", search);

        var names = new HashSet<string>();
        var duplicates = new List<string>();
        string currentFolder = null;

        for (int i = 0; i < clips.arraySize; i++)
        {
            SerializedProperty entry = clips.GetArrayElementAtIndex(i);
            string clipName = entry.FindPropertyRelative("name").stringValue;
            string path = AssetDatabase.GUIDToAssetPath(entry.FindPropertyRelative("guid").stringValue);
            string folder = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";

            if (!names.Add(clipName))
                duplicates.Add(clipName);

            if (search.Length > 0 &&
                clipName.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            if (folder != currentFolder)
            {
                currentFolder = folder;
                EditorGUILayout.Space(6f);

                bool open = EditorGUILayout.Foldout(!closedFolders.Contains(folder), folder, true, EditorStyles.foldoutHeader);

                if (open)
                    closedFolders.Remove(folder);
                else
                    closedFolders.Add(folder);
            }

            // 찾는 중에는 접어 둔 폴더의 결과도 보여 준다.
            if (search.Length == 0 && closedFolders.Contains(folder))
                continue;

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("volume"), new GUIContent(clipName));

                if (GUILayout.Button(new GUIContent("▶", "지금 볼륨으로 듣기"), GUILayout.Width(26f)))
                {
                    serializedObject.ApplyModifiedProperties();
                    AudioClipPreview.Play((AudioVolumeSettings)target, path);
                }
            }
        }

        if (duplicates.Count > 0)
        {
            EditorGUILayout.HelpBox(
                "이름이 같은 소리 파일이 있어 볼륨이 서로 섞입니다. 이름을 다르게 바꿔 주세요: " +
                string.Join(", ", duplicates), MessageType.Warning);
        }
    }
}
