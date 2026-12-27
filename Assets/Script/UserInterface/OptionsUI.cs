using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정 화면 (기획서 1.6의 UI_OPTIONS). 바꾸면 바로 적용되고 창을 닫을 때 저장된다.
/// 픽셀 필터, 자막, 카메라 흔들림은 해당 기능이 아직 없어 항목도 없다.
/// </summary>
public class OptionsUI : MenuWindow
{
    [Header("음량 (0~100)")]
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider voiceSlider;
    [SerializeField] private Slider ambSlider;

    [Header("조작")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private Toggle invertYToggle;

    [SerializeField] private Button resetButton;

    private bool wasListenerPaused;

    protected override void Awake()
    {
        base.Awake();

        SetUp(bgmSlider, value => PlayerProfile.Data.bgm_volume = value);
        SetUp(sfxSlider, value => PlayerProfile.Data.sfx_volume = value);
        SetUp(voiceSlider, value => PlayerProfile.Data.voice_volume = value);
        SetUp(ambSlider, value => PlayerProfile.Data.amb_volume = value);
        SetUp(sensitivitySlider, value => PlayerProfile.Data.mouse_sensitivity = value);

        invertYToggle.onValueChanged.AddListener(value => PlayerProfile.Data.invert_y = value);
        resetButton.onClick.AddListener(ResetToDefault);
    }

    private static void SetUp(Slider slider, System.Action<float> store)
    {
        slider.onValueChanged.AddListener(value =>
        {
            store(value);
            ShowValue(slider);
            ApplyVolume();
        });
    }

    protected override void OnOpened()
    {
        // 일시정지 중에도 배경음을 들으며 조절할 수 있게 한다.
        wasListenerPaused = AudioListener.pause;
        AudioListener.pause = false;

        Refresh();
    }

    protected override void OnClosed()
    {
        AudioListener.pause = wasListenerPaused;
        PlayerProfile.Save();
    }

    private void ResetToDefault()
    {
        ProfileData defaults = new ProfileData();
        ProfileData data = PlayerProfile.Data;

        data.bgm_volume = defaults.bgm_volume;
        data.sfx_volume = defaults.sfx_volume;
        data.voice_volume = defaults.voice_volume;
        data.amb_volume = defaults.amb_volume;
        data.mouse_sensitivity = defaults.mouse_sensitivity;
        data.invert_y = defaults.invert_y;

        Refresh();
        ApplyVolume();
    }

    private void Refresh()
    {
        ProfileData data = PlayerProfile.Data;

        SetSlider(bgmSlider, data.bgm_volume);
        SetSlider(sfxSlider, data.sfx_volume);
        SetSlider(voiceSlider, data.voice_volume);
        SetSlider(ambSlider, data.amb_volume);
        SetSlider(sensitivitySlider, data.mouse_sensitivity);
        invertYToggle.SetIsOnWithoutNotify(data.invert_y);
    }

    private static void SetSlider(Slider slider, float value)
    {
        slider.SetValueWithoutNotify(value);
        ShowValue(slider);
    }

    /// <summary>슬라이더 옆의 숫자. 슬라이더의 자식 중 글자 하나를 쓴다.</summary>
    private static void ShowValue(Slider slider)
    {
        slider.GetComponentInChildren<TMP_Text>().text = Mathf.RoundToInt(slider.value).ToString();
    }

    private static void ApplyVolume()
    {
        if (AudioVolumeApplier.Instance != null)
            AudioVolumeApplier.Instance.Settings.Apply();
    }
}
