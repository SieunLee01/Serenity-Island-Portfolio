using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class VignettePulseController : MonoBehaviour
{
    [Header("Volume 설정")]
    [Tooltip("씬에 배치된 Global Volume 오브젝트")]
    [SerializeField] private Volume globalVolume;

    [Header("경고 박동 연출 설정")]
    [SerializeField] private Color warningColor = Color.red; // 붉은색
    [Tooltip("두근거리는 속도 (높을수록 빠르게 박동)")]
    [SerializeField] private float pulseSpeed = 6f;
    [Tooltip("최소 짙기")]
    [SerializeField] private float minIntensity = 0.25f;
    [Tooltip("최대 짙기")]
    [SerializeField] private float maxIntensity = 0.55f;

    private Vignette vignette;
    private bool isPulsing = false;

    private Color originalColor = Color.black;
    private float originalIntensity = 0f;

    private void Start()
    {
        // Global Volume의 Profile에서 Vignette 컴포넌트 추출
        if (globalVolume != null && globalVolume.profile.TryGet(out vignette))
        {
            originalColor = vignette.color.value;
            originalIntensity = vignette.intensity.value;
        }
    }

    private void Update()
    {
        if (!isPulsing || vignette == null) return;

        // Sin 곡선을 이용해 0~1 사이 값을 부드럽게 왕복 (두근두근 효과)
        float wave = (Mathf.Sin(Time.time * pulseSpeed) + 1f) / 2f;
        vignette.intensity.value = Mathf.Lerp(minIntensity, maxIntensity, wave);
    }

    // 10초 남았을 때 호출
    public void StartWarningPulse()
    {
        if (isPulsing) return;
        isPulsing = true;

        if (vignette != null)
        {
            vignette.color.value = warningColor;
        }
    }

    // 타이머 리셋 또는 게임 종료 시 초기화
    public void StopPulse()
    {
        isPulsing = false;
        if (vignette != null)
        {
            vignette.color.value = originalColor;
            vignette.intensity.value = originalIntensity;
        }
    }

    private void Awake()
    {
        // 인스펙터에 연결되어 있지 않다면 씬의 Global Volume을 자동으로 탐색
        if (globalVolume == null)
        {
            globalVolume = FindFirstObjectByType<Volume>();
        }
    }
}