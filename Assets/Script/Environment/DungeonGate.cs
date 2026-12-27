using UnityEngine;

/// <summary>
/// 안전 구역과 던전 사이의 창살 문. 플레이어가 가까이 오면 위로 올라가고, 멀어지면 내려와 닫힌다.
/// 스테이지 1에서는 튜토리얼(StageTutorial)이 끝날 때까지 가까이 가도 열리지 않는다.
/// 움직이는 시간은 GameSoundSettings의 gate 소리 길이를 따른다. 소리 파일을 바꾸면 시간도 함께 바뀐다.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class DungeonGate : MonoBehaviour
{
    [Tooltip("위아래로 움직이는 창살")]
    [SerializeField] private Transform door;
    [Tooltip("닫힌 창살이 길을 막는 충돌체. 다 올라가면 끈다.")]
    [SerializeField] private Collider doorCollider;

    [Tooltip("다 열렸을 때 창살이 올라간 높이(m)")]
    [SerializeField, Min(0f)] private float openHeight = 3.08f;

    [Tooltip("플레이어가 이 거리(m) 안으로 들어오면 열린다")]
    [SerializeField, Min(0f)] private float openDistance = 6.5f;
    [Tooltip("플레이어가 이 거리(m)보다 멀어지면 닫힌다. 문 앞에서 열렸다 닫혔다 하지 않게 여는 거리보다 크게 둔다.")]
    [SerializeField, Min(0f)] private float closeDistance = 8f;

    [Tooltip("소리 파일이 없을 때 움직이는 시간(초)")]
    [SerializeField, Min(0.1f)] private float fallbackTime = 1f;

    private AudioSource source;
    private PlayerController player;
    private Vector3 closedPosition;
    private float moveTime;
    private float progress; // 0이면 닫힘, 1이면 열림
    private bool isOpening;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        GameSoundPlayer.SetUpWorldSource(source);

        closedPosition = door.localPosition;
        moveTime = fallbackTime;

        GameSoundSettings settings = GameSoundSettings.Load();
        AudioClip clip = settings != null ? settings.GetClip(GameSound.Gate) : null;

        if (clip == null)
            return;

        clip.LoadAudioData();
        source.clip = clip;
        source.outputAudioMixerGroup = settings.GetOutput(GameSound.Gate);
        moveTime = clip.length;
    }

    private void Update()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        if (player != null)
        {
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;

            float distance = offset.magnitude;

            if (!isOpening && distance < openDistance && !StageTutorial.IsGateLocked)
                StartMoving(true);
            else if (isOpening && distance > Mathf.Max(openDistance, closeDistance))
                StartMoving(false);
        }

        float target = isOpening ? 1f : 0f;

        if (progress == target)
            return;

        progress = Mathf.MoveTowards(progress, target, Time.deltaTime / moveTime);
        door.localPosition = closedPosition + Vector3.up * (openHeight * Mathf.SmoothStep(0f, 1f, progress));
        doorCollider.enabled = progress < 1f;
    }

    private void StartMoving(bool open)
    {
        isOpening = open;

        if (source.clip == null)
            return;

        // 움직이는 도중에 방향이 바뀌면 남은 거리만큼만 소리를 내어 창살과 함께 끝나게 한다.
        float skipped = open ? progress : 1f - progress;

        source.Stop();
        source.time = Mathf.Min(source.clip.length * skipped, source.clip.length - 0.01f);
        source.Play();
    }
}
