using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 세이브 파일 하나의 진행 상황. 임시 구현이라 스테이지와 현자의 보상, 만점으로 통과한 스테이지만 저장한다.
/// 기획서 6.3의 run_checkpoint 필드는 해당 기능이 생길 때 추가한다.
/// </summary>
[Serializable]
public class SaveData
{
    public int schema_version = SaveSystem.SchemaVersion;
    public string run_id;
    public string stage_id = "BG_STAGE_01";
    public string saved_at;
    public List<RewardRecord> rewards = new List<RewardRecord>(); // 현자에게서 얻은 보상의 합계
    public List<int> perfect_stages = new List<int>(); // 감점 없이 통과한 스테이지 번호
}

public enum SaveSlotState
{
    Empty,
    Ready,
    Broken, // 파일은 있지만 원본과 백업 모두 읽을 수 없음
}

/// <summary>세이브 파일 3개를 읽고 쓴다. 위치는 Application.persistentDataPath/Saves 이다.</summary>
public static class SaveSystem
{
    public const int SlotCount = 3;
    public const int SchemaVersion = 1;
    public const int StageCount = 3;

    // 파일을 고르지 않고 시작했을 때의 진행 상황. 게임을 끄면 사라진다.
    private static SaveData unsaved;

    /// <summary>지금 플레이 중인 파일 번호(0부터). 파일을 고르지 않았으면 -1.</summary>
    public static int CurrentSlot { get; private set; } = -1;

    /// <summary>지금 플레이 중인 파일의 내용. 파일을 고르지 않았으면 null.</summary>
    public static SaveData Current { get; private set; }

    /// <summary>지금 진행 상황. 파일을 고르지 않고 시작했으면 저장되지 않는 임시 내용이다.</summary>
    public static SaveData Run => Current ?? (unsaved ?? (unsaved = new SaveData()));

    /// <summary>지금 스테이지 번호(1~3)</summary>
    public static int CurrentStage
    {
        get
        {
            string id = Run.stage_id;
            return id.Length > 0 && int.TryParse(id.Substring(id.Length - 1), out int stage) && stage > 0 ? stage : 1;
        }
    }

    /// <summary>파일을 고른다. 빈 파일이면 새로 만든다. 실패하면 false.</summary>
    public static bool Select(int slot)
    {
        SaveSlotState state = Read(slot, out SaveData data);

        if (state == SaveSlotState.Broken)
            return false;

        if (state == SaveSlotState.Empty)
        {
            data = new SaveData { run_id = Guid.NewGuid().ToString("N") };

            if (!Write(slot, data))
                return false;
        }

        CurrentSlot = slot;
        Current = data;
        return true;
    }

    /// <summary>파일을 고르지 않고 처음부터 시작한다.</summary>
    public static void StartWithoutSave()
    {
        ClearCurrent();
    }

    /// <summary>모든 스테이지를 감점 없이 통과했는지. 완벽 엔딩의 조건이다.</summary>
    public static bool IsPerfectRun
    {
        get
        {
            for (int stage = 1; stage <= StageCount; stage++)
            {
                if (!Run.perfect_stages.Contains(stage))
                    return false;
            }

            return true;
        }
    }

    /// <summary>지금 스테이지를 감점 없이 통과했는지 기록한다. 저장하려면 이어서 SaveCurrent를 부른다.</summary>
    public static void RecordStageResult(bool isPerfect)
    {
        Run.perfect_stages.Remove(CurrentStage);

        if (isPerfect)
            Run.perfect_stages.Add(CurrentStage);
    }

    /// <summary>다음 스테이지로 바꾼다. 저장하려면 이어서 SaveCurrent를 부른다.</summary>
    public static void AdvanceStage()
    {
        if (CurrentStage < StageCount)
            Run.stage_id = $"BG_STAGE_{CurrentStage + 1:00}";
    }

    /// <summary>Current의 내용을 지금 플레이 중인 파일에 저장한다.</summary>
    public static bool SaveCurrent()
    {
        return Current != null && Write(CurrentSlot, Current);
    }

    public static SaveSlotState Read(int slot, out SaveData data)
    {
        string path = GetPath(slot);
        bool exists = File.Exists(path) || File.Exists(GetBackupPath(slot));

        if (TryReadFile(path, out data) || TryReadFile(GetBackupPath(slot), out data))
            return SaveSlotState.Ready;

        return exists ? SaveSlotState.Broken : SaveSlotState.Empty;
    }

    public static bool Delete(int slot)
    {
        try
        {
            // 백업을 먼저 지워야 중간에 실패해도 삭제한 파일이 백업에서 되살아나지 않는다.
            File.Delete(GetBackupPath(slot));
            File.Delete(GetPath(slot));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"[SaveSystem] 파일 {slot + 1}을 삭제하지 못했습니다: {e.Message}");
            return false;
        }

        if (CurrentSlot == slot)
            ClearCurrent();

        return true;
    }

    private static bool Write(int slot, SaveData data)
    {
        string path = GetPath(slot);
        string tempPath = path + ".tmp";

        try
        {
            data.saved_at = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            // 저장하다 꺼져도 기존 파일이 깨지지 않게 임시 파일에 다 쓴 뒤 바꾼다.
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));

            // 원본이 깨져 있으면 정상 백업을 덮어쓰지 않게 백업은 그대로 둔다.
            if (TryReadFile(path, out _))
                File.Copy(path, GetBackupPath(slot), true);

            if (File.Exists(path))
                File.Replace(tempPath, path, null);
            else
                File.Move(tempPath, path);

            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"[SaveSystem] 파일 {slot + 1}을 저장하지 못했습니다: {e.Message}");
            return false;
        }
    }

    private static bool TryReadFile(string path, out SaveData data)
    {
        data = null;

        if (!File.Exists(path))
            return false;

        try
        {
            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        {
            Debug.LogWarning($"[SaveSystem] {path} 를 읽지 못했습니다: {e.Message}");
        }

        if (data != null && data.schema_version == SchemaVersion && !string.IsNullOrEmpty(data.run_id))
            return true;

        data = null;
        return false;
    }

    private static string GetPath(int slot)
    {
        return Path.Combine(Application.persistentDataPath, "Saves", $"save_{slot + 1}.json");
    }

    private static string GetBackupPath(int slot)
    {
        return GetPath(slot) + ".bak";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCurrent()
    {
        CurrentSlot = -1;
        Current = null;
        unsaved = null;
    }
}
