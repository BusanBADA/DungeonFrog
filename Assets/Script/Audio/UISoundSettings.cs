using UnityEngine;
using UnityEngine.Audio;

public enum UISoundType
{
    Click,      // 일반 버튼
    SaveSelect, // 세이브 파일 선택
    Focus,      // 쓸 수 있는 대상을 조준했을 때, 인벤토리 칸을 바꿀 때
    Deny,       // 조건이 안 맞거나 가득 찼을 때
    AlbumOpen,  // 도감 열기
    ChecklistTick, // 미션 한 줄을 끝냈을 때
    Hover,      // 누를 수 있는 버튼에 마우스를 올렸을 때
    TimerWarn,  // 던전의 남은 시간이 60초, 10초가 되었을 때
}

/// <summary>
/// UI 소리 목록. Assets/Resources/Audio/UISoundSettings 에서 소리 파일을 바꾸면 모든 버튼에 적용된다.
/// </summary>
public class UISoundSettings : ScriptableObject
{
    public const string ResourcePath = "Audio/UISoundSettings";

    [Header("일반 버튼 클릭음")]
    [SerializeField] private AudioClip click;

    [Header("세이브 파일 선택음")]
    [SerializeField] private AudioClip saveSelect;

    [Header("대상 조준, 인벤토리 칸 선택")]
    [SerializeField] private AudioClip focus;

    [Header("조건 미충족, 가득 참")]
    [SerializeField] private AudioClip deny;

    [Header("도감 열기")]
    [SerializeField] private AudioClip albumOpen;

    [Header("미션 한 줄을 끝냈을 때")]
    [SerializeField] private AudioClip checklistTick;

    [Header("버튼에 마우스를 올렸을 때")]
    [SerializeField] private AudioClip hover;

    [Header("남은 시간 경고 (StageTimerSettings에 적은 때)")]
    [SerializeField] private AudioClip timerWarn;

    [Header("볼륨 그룹 (GameAudioMixer의 SFX_UI)")]
    [SerializeField] private AudioMixerGroup output;

    public AudioMixerGroup Output => output;

    public AudioClip GetClip(UISoundType type)
    {
        switch (type)
        {
            case UISoundType.SaveSelect: return saveSelect;
            case UISoundType.Focus: return focus;
            case UISoundType.Deny: return deny;
            case UISoundType.AlbumOpen: return albumOpen;
            case UISoundType.ChecklistTick: return checklistTick;
            case UISoundType.Hover: return hover;
            case UISoundType.TimerWarn: return timerWarn;
            default: return click;
        }
    }
}
