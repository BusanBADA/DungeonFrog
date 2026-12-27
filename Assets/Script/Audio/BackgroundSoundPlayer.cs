using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 장소에 맞는 배경음악과 환경음을 반복 재생하고, 바뀔 때 자연스럽게 겹쳐 넘긴다.
/// 게임이 시작될 때 자동으로 만들어지므로 씬에 직접 넣지 않는다.
/// 타이틀 씬은 타이틀 음악, 플레이어가 안전 구역에 있으면 안전 구역 소리, 그 밖의 방이면 던전 소리를 쓴다.
/// </summary>
[AddComponentMenu("")]
public class BackgroundSoundPlayer : MonoBehaviour
{
    private const float CheckInterval = 0.2f;

    // 방 경계에 서 있을 때 소리가 왔다 갔다 하지 않게, 지금 방은 이만큼 넓게 본다.
    private const float BoundsMargin = 0.5f;

    // 씬을 여느라 화면이 멈추면 줄어들던 소리도 멈춰 길게 남으므로, 로딩 화면이 다 덮이기 전에 끈다.
    private const float LoadingFadeTime = 0.3f;

    // 드럼롤은 대사에 맞춰 바로 시작하고 바로 멎어야 한다.
    private const float JudgeFadeTime = 0.15f;

    /// <summary>씬이 열려 처음 자리를 잡았을 때와 안전 구역과 던전 사이를 넘었을 때 부른다. 안전 구역이면 true.</summary>
    public static event Action<bool> AreaEntered;

    private static BackgroundSoundPlayer instance;

    private GameSoundSettings settings;
    private LoopChannel music;
    private LoopChannel ambience;

    private PlayerController player;
    private Room currentRoom;
    private float nextCheckTime;
    private bool isJudging;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameSoundSettings settings = GameSoundSettings.Load();

        if (settings == null)
            return;

        GameObject holder = new GameObject(nameof(BackgroundSoundPlayer));
        DontDestroyOnLoad(holder);

        BackgroundSoundPlayer created = holder.AddComponent<BackgroundSoundPlayer>();
        instance = created;
        created.settings = settings;
        created.music = new LoopChannel(holder, settings.MusicOutput);
        created.ambience = new LoopChannel(holder, settings.AmbienceOutput);

        // 드럼롤이 늦게 시작하지 않게 미리 읽는다.
        if (settings.JudgeRollMusic != null)
            settings.JudgeRollMusic.LoadAudioData();

        created.HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    /// <summary>배경음악과 환경음을 줄여 끈다. 씬을 새로 열면 다시 나온다.</summary>
    public static void FadeOut()
    {
        if (instance == null)
            return;

        instance.music.SetClip(null);
        instance.ambience.SetClip(null);
    }

    /// <summary>방 음악을 멈추고 심사 드럼롤을 반복한다.</summary>
    public static void PlayJudgeRoll()
    {
        if (instance == null)
            return;

        instance.isJudging = true;
        instance.music.SetClip(instance.settings.JudgeRollMusic);
    }

    /// <summary>드럼롤을 뚝 멈춘다. ResumeRoomMusic을 부를 때까지 음악 없이 조용하다.</summary>
    public static void StopJudgeRoll()
    {
        if (instance != null)
            instance.music.SetClip(null);
    }

    /// <summary>심사 동안 멈춘 방 음악을 다시 튼다.</summary>
    public static void ResumeRoomMusic()
    {
        if (instance == null || !instance.isJudging)
            return;

        instance.isJudging = false;

        if (instance.currentRoom != null)
            instance.music.SetClip(instance.GetRoomMusic(instance.currentRoom));
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;

        player = null;
        currentRoom = null;
        nextCheckTime = 0f;
        isJudging = false;

        music.SetClip(scene.name == settings.TitleSceneName ? settings.TitleMusic : null);
        ambience.SetClip(null);
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextCheckTime)
        {
            nextCheckTime = Time.unscaledTime + CheckInterval;
            CheckRoom();
        }

        float fadeTime = LoadingScreen.IsLoading ? LoadingFadeTime : settings.CrossfadeTime;
        music.Update(isJudging ? JudgeFadeTime : fadeTime);
        ambience.Update(fadeTime);
    }

    private void CheckRoom()
    {
        // 로딩 화면이 걷힐 때부터 소리를 낸다.
        if (LoadingScreen.IsLoading)
            return;

        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        if (player == null)
            return;

        Vector3 position = player.transform.position;

        if (currentRoom != null && ContainsWithMargin(currentRoom, position))
            return;

        Room room = FindRoom(position);

        // 어느 방에도 없으면 마지막 방의 소리를 이어 간다.
        if (room == null)
            return;

        bool isFirstRoom = currentRoom == null;
        bool crossedGate = !isFirstRoom && currentRoom.IsSafeRoom != room.IsSafeRoom;
        currentRoom = room;

        music.SetClip(GetRoomMusic(room));
        ambience.SetClip(room.IsSafeRoom ? settings.HubAmbience : settings.DungeonAmbience);

        if (crossedGate)
            GameSoundPlayer.Play(GameSound.Gate);

        if (isFirstRoom || crossedGate)
            AreaEntered?.Invoke(room.IsSafeRoom);
    }

    private AudioClip GetRoomMusic(Room room)
    {
        return room.IsSafeRoom ? settings.HubMusic : settings.DungeonMusic;
    }

    private static Room FindRoom(Vector3 position)
    {
        foreach (Room room in FindObjectsByType<Room>(FindObjectsSortMode.None))
        {
            if (room.ContainsPosition(position))
                return room;
        }

        return null;
    }

    private static bool ContainsWithMargin(Room room, Vector3 position)
    {
        RoomBounds roomBounds = room.GetComponent<RoomBounds>();

        if (roomBounds == null)
            return false;

        Bounds bounds = roomBounds.GetWorldBounds();
        bounds.Expand(BoundsMargin * 2f);
        return bounds.Contains(position);
    }

    /// <summary>반복 소리 하나. AudioSource 두 개를 번갈아 써서 앞 소리와 겹쳐 넘긴다.</summary>
    private class LoopChannel
    {
        private readonly AudioSource[] sources = new AudioSource[2];

        // AudioSource.volume에는 소리 파일별 볼륨이 곱해져 있으므로 페이드는 여기에서 따로 계산한다.
        private readonly float[] levels = new float[2];

        private int active;
        private AudioClip current;

        public LoopChannel(GameObject holder, UnityEngine.Audio.AudioMixerGroup output)
        {
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = holder.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].loop = true;
                sources[i].spatialBlend = 0f;
                sources[i].volume = 0f;
                sources[i].outputAudioMixerGroup = output;
            }
        }

        public void SetClip(AudioClip clip)
        {
            if (clip == current)
                return;

            current = clip;
            active = 1 - active;

            AudioSource source = sources[active];

            // 방금 넘어온 곳으로 바로 돌아가면 줄어들던 소리를 다시 키운다.
            if (clip == null || source.isPlaying && source.clip == clip)
                return;

            source.Stop();
            source.clip = clip;
            source.volume = 0f;
            levels[active] = 0f;
            source.Play();
        }

        public void Update(float fadeTime)
        {
            // 씬을 불러오느라 멈춘 시간만큼 페이드를 건너뛰지 않게 한다.
            float step = fadeTime > 0f ? Mathf.Min(Time.unscaledDeltaTime, 0.05f) / fadeTime : 1f;

            for (int i = 0; i < sources.Length; i++)
            {
                float target = i == active && current != null ? 1f : 0f;

                if (levels[i] == target)
                    continue;

                levels[i] = Mathf.MoveTowards(levels[i], target, step);
                sources[i].volume = levels[i];

                if (levels[i] == 0f)
                    sources[i].Stop();
            }
        }
    }
}
