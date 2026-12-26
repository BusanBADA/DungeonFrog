using UnityEngine;
using UnityEngine.Audio;

public enum UISoundType
{
    Click,      // 일반 버튼
    SaveSelect, // 세이브 파일 선택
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

    [Header("볼륨 그룹 (GameAudioMixer의 SFX_UI)")]
    [SerializeField] private AudioMixerGroup output;

    public AudioMixerGroup Output => output;

    public AudioClip GetClip(UISoundType type)
    {
        return type == UISoundType.SaveSelect ? saveSelect : click;
    }
}
