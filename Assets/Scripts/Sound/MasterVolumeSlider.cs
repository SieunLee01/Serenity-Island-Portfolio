using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정창 "사운드" 슬라이더 → 게임 전체 소리 크기(AudioListener.volume).
/// BGM·효과음·영상·환경음까지 한 번에 조절되고, 값은 PlayerPrefs에 저장되어 다음 실행에도 유지됩니다.
/// Slider와 같은 오브젝트에 붙이면 자동으로 연결됩니다.
/// </summary>
[RequireComponent(typeof(Slider))]
public class MasterVolumeSlider : MonoBehaviour
{
    private const float DefaultVolume = 1f;

    private Slider slider;

    /// <summary>게임 시작 시 저장된 소리 크기를 적용 (설정창을 열지 않아도 적용되도록).</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedVolume()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(PlayerPrefsKeys.MasterVolume, DefaultVolume);
    }

    private void Awake()
    {
        slider = GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
    }

    private void OnEnable()
    {
        // 설정창이 열릴 때 현재 소리 크기를 슬라이더에 표시 (이벤트 없이)
        slider.SetValueWithoutNotify(AudioListener.volume);
        slider.onValueChanged.AddListener(OnSliderChanged);
    }

    private void OnDisable()
    {
        slider.onValueChanged.RemoveListener(OnSliderChanged);
        PlayerPrefs.Save(); // 설정창을 닫을 때 저장
    }

    private void OnSliderChanged(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PlayerPrefsKeys.MasterVolume, AudioListener.volume);
    }
}
