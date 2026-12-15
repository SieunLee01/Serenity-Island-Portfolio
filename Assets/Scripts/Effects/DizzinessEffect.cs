using System;
using System.Collections;
using UnityEngine;

public class DizzinessEffect : MonoBehaviour
{
    public static DizzinessEffect Instance;

    [Header("머티리얼 투명도 설정")]
    [Tooltip("Dizziness_M 셰이더 그래프에서 투명도/강도를 조절하는 프로퍼티 이름 (예: _Alpha, _Opacity)")]
    [SerializeField] private string alphaPropertyName = "_Alpha";
    [Tooltip("머티리얼의 BaseColor / Color 알파값도 함께 조절할지 여부")]
    [SerializeField] private bool controlColorAlpha = true;

    [Header("연출 시간 및 강도")]
    [SerializeField] private float fadeInDuration = 2.0f; // 점점 뿌얘지는 데 걸리는 시간 (초)
    [Range(0f, 1f)]
    [SerializeField] private float maxAlpha = 1.0f;       // 최대 흐림 강도 (0 ~ 1)

    private Renderer targetRenderer;
    private Material matInstance;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        Instance = this;
        targetRenderer = GetComponent<Renderer>();

        // 화면 앞 Quad가 뒤에 있는 대사창 클릭을 가로막지 않도록 콜라이더 자동 해제
        if (TryGetComponent<Collider>(out var col))
        {
            col.enabled = false;
        }

        if (targetRenderer != null)
        {
            matInstance = targetRenderer.material;
            SetAlpha(0f);
        }

        gameObject.SetActive(false);
    }

    // ★ '약 먹기' 선택 시 호출
    public void StartDizziness(Action onComplete = null)
    {
        gameObject.SetActive(true);

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(CoFadeAlpha(0f, maxAlpha, fadeInDuration, onComplete));
    }

    // ★ 시야가 다시 맑아질 때 호출 (필요 시 사용)
    public void ClearDizziness(float duration = 1.0f, Action onComplete = null)
    {
        if (!gameObject.activeSelf) return;

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(CoFadeAlpha(GetCurrentAlpha(), 0f, duration, () =>
        {
            gameObject.SetActive(false);
            onComplete?.Invoke();
        }));
    }

    // 즉시 끄기
    public void HideImmediate()
    {
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        SetAlpha(0f);
        gameObject.SetActive(false);
    }

    private IEnumerator CoFadeAlpha(float from, float to, float duration, Action onComplete)
    {
        float safeDuration = Mathf.Max(0.05f, duration);
        float elapsed = 0f;

        SetAlpha(from);

        while (elapsed < safeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            // SmoothStep 대신 초반에 천천히 올라가는 곡선(t * t) 적용
            float easedT = t * t;
            SetAlpha(Mathf.Lerp(from, to, easedT));
            yield return null;
        }

        SetAlpha(to);
        fadeCoroutine = null;
        onComplete?.Invoke();
    }

    private float GetCurrentAlpha()
    {
        if (matInstance == null) return 0f;

        if (!string.IsNullOrEmpty(alphaPropertyName) && matInstance.HasProperty(alphaPropertyName))
            return matInstance.GetFloat(alphaPropertyName);

        if (matInstance.HasProperty("_BaseColor"))
            return matInstance.GetColor("_BaseColor").a;

        if (matInstance.HasProperty("_Color"))
            return matInstance.GetColor("_Color").a;

        return 0f;
    }

    private void SetAlpha(float alpha)
    {
        if (matInstance == null) return;

        if (!string.IsNullOrEmpty(alphaPropertyName) && matInstance.HasProperty(alphaPropertyName))
        {
            matInstance.SetFloat(alphaPropertyName, alpha);
        }

        if (controlColorAlpha)
        {
            if (matInstance.HasProperty("_BaseColor"))
            {
                Color c = matInstance.GetColor("_BaseColor");
                c.a = alpha;
                matInstance.SetColor("_BaseColor", c);
            }
            else if (matInstance.HasProperty("_Color"))
            {
                Color c = matInstance.GetColor("_Color");
                c.a = alpha;
                matInstance.SetColor("_Color", c);
            }
        }
    }
}