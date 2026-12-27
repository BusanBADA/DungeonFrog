using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>세이브 파일 3개가 함께 쓰는 내용: 플레이어 설정과 도감 해금 (기획서 6.3의 profile).</summary>
[Serializable]
public class ProfileData
{
    public int schema_version = PlayerProfile.SchemaVersion;

    // 음량(0~100). 개발자가 정한 AudioVolumeSettings에 곱해진다.
    public float bgm_volume = 100f;
    public float sfx_volume = 100f;
    public float voice_volume = 100f;
    public float amb_volume = 100f;

    public float mouse_sensitivity = 100f; // 기본 감도에 대한 비율(%)
    public bool invert_y;

    public List<string> album = new List<string>(); // 해금된 도감 키와 본 엔딩(ALB_*)
}

/// <summary>프로필을 읽고 쓴다. 위치는 Application.persistentDataPath/Saves/profile.json 이다.</summary>
public static class PlayerProfile
{
    public const int SchemaVersion = 1;

    private static ProfileData data;

    public static ProfileData Data => data ?? (data = Load());

    private static string FilePath => Path.Combine(Application.persistentDataPath, "Saves", "profile.json");
    private static string BackupPath => FilePath + ".bak";

    public static void Save()
    {
        string tempPath = FilePath + ".tmp";

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));

            // 저장하다 꺼져도 기존 파일이 깨지지 않게 임시 파일에 다 쓴 뒤 바꾼다.
            File.WriteAllText(tempPath, JsonUtility.ToJson(Data, true));

            if (File.Exists(FilePath))
                File.Replace(tempPath, FilePath, BackupPath);
            else
                File.Move(tempPath, FilePath);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"[PlayerProfile] 설정을 저장하지 못했습니다: {e.Message}");
        }
    }

    /// <summary>엔딩을 처음 봤을 때 기록한다. 도감 화면에는 나오지 않는다 (기획서 6.2).</summary>
    public static void RecordEnding(string key)
    {
        if (Data.album.Contains(key))
            return;

        Data.album.Add(key);
        Save();
    }

    private static ProfileData Load()
    {
        return Read(FilePath) ?? Read(BackupPath) ?? new ProfileData();
    }

    private static ProfileData Read(string path)
    {
        if (!File.Exists(path))
            return null;

        try
        {
            ProfileData loaded = JsonUtility.FromJson<ProfileData>(File.ReadAllText(path));

            if (loaded != null && loaded.schema_version == SchemaVersion)
                return loaded;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        {
            Debug.LogWarning($"[PlayerProfile] {path} 를 읽지 못했습니다: {e.Message}");
        }

        return null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Clear()
    {
        data = null;
    }
}
