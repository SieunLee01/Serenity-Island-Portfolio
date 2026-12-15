using System;
using System.Collections;
using UnityEngine;
using DG.Tweening;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class SleepEffect : MonoBehaviour
{
    public static SleepEffect Instance;

    [Header("눈꺼풀 UI 연결 (비워두면 Sleep-u / Sleep-d 자동 탐색)")]
    public RectTransform topEyelid;    // Sleep-u (위쪽 눈꺼풀)
    public RectTransform bottomEyelid; // Sleep-d (아래쪽 눈꺼풀)

    [Header("시작(눈 뜸) / 끝(눈 감음) Y 위치")]
    [Tooltip("눈이 떠졌을 때 Sleep-u 위치")]
    public float topOpenY = 776f;
    [Tooltip("눈이 떠졌을 때 Sleep-d 위치")]
    public float bottomOpenY = -787f;

    [Tooltip("눈이 완전히 감겼을 때 Sleep-u 끝 위치")]
    public float topClosedY = 157f;
    [Tooltip("눈이 완전히 감겼을 때 Sleep-d 끝 위치")]
    public float bottomClosedY = -295f;

    [Header("1단계: 첫 번째 깜빡임 (0 = 완전히 뜸 / 1 = 완전히 감김)")]
    [Range(0f, 1f)] public float firstBlinkAmount = 0.55f;
    [Range(0f, 1f)] public float firstReopenAmount = 0.20f;
    public float firstBlinkDuration = 0.28f;

    [Header("2단계: 두 번째 무거운 깜빡임 (0 = 완전히 뜸 / 1 = 완전히 감김)")]
    [Range(0f, 1f)] public float secondBlinkAmount = 0.85f;
    [Range(0f, 1f)] public float secondReopenAmount = 0.45f;
    public float secondBlinkDuration = 0.38f;

    [Header("3단계: 최종 잠듦 및 속도 조절")]
    public float finalCloseDuration = 0.9f;
    public float pauseBetweenBlinks = 0.05f;
    public float holdDarkDuration = 0.35f;

    [Header("눈 감을 때 화면 흐림 (카메라 초점이 흐려지는 효과)")]
    [Tooltip("눈꺼풀이 감기는 만큼 화면(3D 장면)이 흐려집니다. UI는 흐려지지 않습니다.")]
    public bool blurScreen = true;
    [Tooltip("완전히 감았을 때 흐림 세기. 클수록 더 흐림 (렌즈 초점거리 mm)")]
    [Range(50f, 300f)] public float blurFocalLength = 260f;
    [Tooltip("작을수록 더 흐림 (조리개 값)")]
    [Range(1f, 8f)] public float blurAperture = 1.2f;
    [Tooltip("초점이 맞는 거리 (아주 가깝게 두면 장면 전체가 흐려짐)")]
    public float blurFocusDistance = 0.1f;

    private Volume blurVolume;
    private UniversalAdditionalCameraData blurCamData;
    private bool camPostBackup;

    private bool isPlaying = false;

    private void Awake()
    {
        Instance = this;

        if (topEyelid == null)
        {
            Transform u = transform.Find("Sleep-u");
            if (u != null) topEyelid = u.GetComponent<RectTransform>();
        }

        if (bottomEyelid == null)
        {
            Transform d = transform.Find("Sleep-d");
            if (d != null) bottomEyelid = d.GetComponent<RectTransform>();
        }

        ResetEyelidsImmediate();
        gameObject.SetActive(false);
    }

    public void ResetEyelidsImmediate()
    {
        if (topEyelid != null)
        {
            topEyelid.DOKill();
            topEyelid.anchoredPosition = new Vector2(topEyelid.anchoredPosition.x, topOpenY);
        }
        if (bottomEyelid != null)
        {
            bottomEyelid.DOKill();
            bottomEyelid.anchoredPosition = new Vector2(bottomEyelid.anchoredPosition.x, bottomOpenY);
        }
        isPlaying = false;
        SetBlur(0f, 0f);
        RestoreCamera();
    }

    public void PlaySleepEffect(Action onComplete = null)
    {
        if (isPlaying) return;

        gameObject.SetActive(true);
        StartCoroutine(CoSleepSequence(onComplete));
    }

    private IEnumerator CoSleepSequence(Action onComplete)
    {
        isPlaying = true;
        ResetEyelidsImmediate();
        isPlaying = true;
        PrepareBlur();

        // [1단계] 첫 번째 깜빡임
        MoveEyelids(firstBlinkAmount, firstBlinkDuration);
        yield return new WaitForSecondsRealtime(firstBlinkDuration);

        MoveEyelids(firstReopenAmount, firstBlinkDuration * 1.1f);
        yield return new WaitForSecondsRealtime(firstBlinkDuration * 1.1f + pauseBetweenBlinks);

        // [2단계] 두 번째 무거운 깜빡임
        MoveEyelids(secondBlinkAmount, secondBlinkDuration);
        yield return new WaitForSecondsRealtime(secondBlinkDuration + pauseBetweenBlinks);

        MoveEyelids(secondReopenAmount, secondBlinkDuration * 1.1f);
        yield return new WaitForSecondsRealtime(secondBlinkDuration * 1.1f + pauseBetweenBlinks);

        // [3단계] 끝 위치(topClosedY, bottomClosedY)로 완전히 감기며 암전
        MoveEyelids(1f, finalCloseDuration);
        yield return new WaitForSecondsRealtime(finalCloseDuration + holdDarkDuration);

        isPlaying = false;
        onComplete?.Invoke();
    }

    /// <summary>눈꺼풀을 amount(0 = 뜸, 1 = 감음)까지 움직이고, 화면 흐림도 같이 맞춘다.</summary>
    private void MoveEyelids(float amount, float duration)
    {
        topEyelid.DOAnchorPosY(Mathf.Lerp(topOpenY, topClosedY, amount), duration).SetEase(Ease.InOutSine).SetUpdate(true);
        bottomEyelid.DOAnchorPosY(Mathf.Lerp(bottomOpenY, bottomClosedY, amount), duration).SetEase(Ease.InOutSine).SetUpdate(true);
        SetBlur(amount, duration);
    }

    // ───────── 화면 흐림 (URP Depth of Field) ─────────

    private void PrepareBlur()
    {
        if (!blurScreen) return;
        var cam = Camera.main;
        if (cam == null) return;

        // 카메라 후처리가 꺼져 있으면(VN 씬) 효과 동안만 켬
        blurCamData = cam.GetUniversalAdditionalCameraData();
        if (blurCamData != null)
        {
            camPostBackup = blurCamData.renderPostProcessing;
            blurCamData.renderPostProcessing = true;
        }

        if (blurVolume == null)
        {
            // 현재 씬에 만들어서 씬이 바뀌면 같이 사라지게 함
            var go = new GameObject("SleepEffect Blur Volume");
            go.layer = FirstLayer(blurCamData != null ? (int)blurCamData.volumeLayerMask : 1);
            blurVolume = go.AddComponent<Volume>();
            blurVolume.isGlobal = true;
            blurVolume.priority = 100f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(blurFocusDistance);
            dof.focalLength.Override(blurFocalLength);
            dof.aperture.Override(blurAperture);
            blurVolume.sharedProfile = profile;
        }
        blurVolume.weight = 0f;
    }

    private void SetBlur(float amount, float duration)
    {
        if (blurVolume == null) return;
        DOTween.Kill(blurVolume);
        if (duration <= 0f) { blurVolume.weight = amount; return; }
        DOTween.To(() => blurVolume.weight, w => blurVolume.weight = w, amount, duration)
            .SetEase(Ease.InOutSine).SetUpdate(true).SetTarget(blurVolume);
    }

    private void RestoreCamera()
    {
        if (blurCamData != null) blurCamData.renderPostProcessing = camPostBackup;
        blurCamData = null;
    }

    private static int FirstLayer(int mask)
    {
        for (int i = 0; i < 32; i++) if ((mask & (1 << i)) != 0) return i;
        return 0;
    }

    private void OnDestroy()
    {
        if (blurVolume != null)
        {
            DOTween.Kill(blurVolume);
            Destroy(blurVolume.gameObject);
        }
    }
}