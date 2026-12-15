using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// VN 체크포인트("영양제를 먹을까?") 팝업에서 예/아니오 어느 쪽을 눌러도 재생되는 알약 획득 모션.
/// 손바닥의 알약들이 붕 떠올라 화면 중앙에 모이면 뒤에서 반짝임 이펙트(FX_SparkleBurst)가 터지고,
/// 잠깐 떠 있다가 이펙트가 먼저 사라진 뒤 알약이 살짝 커졌다 작아지며 화면 아래로 사라진다.
/// 끝나면 onComplete로 원래 흐름(GameController)을 이어간다.
///
/// VN 캔버스는 Screen Space Overlay라 3D 파티클이 UI 뒤에 가려진다.
/// 그래서 화면 밖 전용 카메라로 이펙트를 RenderTexture에 찍어 RawImage(effectView)로 UI 안에 보여준다.
/// CheckPoint 패널 루트에 붙인다. 팝업이 다시 열릴 때마다 알약은 손바닥 위치로 복귀한다.
/// </summary>
public class PillPickupMotion : MonoBehaviour
{
    [Header("연결")]
    [Tooltip("손바닥 위 알약 이미지들 (Hand의 자식)")]
    [SerializeField] private RectTransform[] pills;
    [Tooltip("모션 중 다시 눌리지 않게 잠글 버튼들 (예/아니오)")]
    [SerializeField] private Button[] buttonsToLock;

    [Header("떠오르기")]
    [Tooltip("화면 중앙 기준, 알약들이 모일 위치")]
    [SerializeField] private Vector2 floatOffset = new Vector2(0f, 60f);
    [Tooltip("두 알약 사이 가로 간격")]
    [SerializeField] private float pillSpacing = 150f;
    [Tooltip("떠올랐을 때 크기 배율 (손바닥 위 크기 기준)")]
    [SerializeField] private float floatScale = 2.2f;
    [SerializeField] private float riseDuration = 0.6f;
    [Tooltip("중앙에서 떠 있는 시간")]
    [SerializeField] private float holdDuration = 0.8f;
    [Tooltip("떠 있는 동안 위아래 바운스 높이")]
    [SerializeField] private float bobHeight = 8f;

    [Header("이펙트 (알약 뒤)")]
    [SerializeField] private GameObject effectPrefab;
    [Tooltip("이펙트를 표시할 RawImage (알약보다 뒤, 재질은 Serenity/UI/AdditiveRT)")]
    [SerializeField] private RawImage effectView;
    [Tooltip("화면에 보이는 이펙트 크기 (픽셀)")]
    [SerializeField] private float effectViewSize = 700f;
    [Tooltip("이펙트 카메라가 찍는 범위 (월드 단위, 클수록 이펙트가 작게 보임)")]
    [SerializeField] private float effectCaptureSize = 4f;
    [SerializeField, Range(0f, 1f)] private float effectOpacity = 1f;
    [Tooltip("떠오르기 진행도가 이 비율에 도달하면 이펙트 재생 (1 = 다 떠오른 뒤)")]
    [SerializeField, Range(0f, 1f)] private float effectStartProgress = 0.8f;
    [SerializeField] private float effectFadeOutDuration = 0.2f;
    [Tooltip("이펙트 전용 레이어 (메인 카메라와 겹치지 않는 빈 레이어)")]
    [SerializeField] private int effectLayer = 30;
    [SerializeField] private int effectTextureSize = 512;

    [Header("수집 (사라지기)")]
    [SerializeField] private float popScale = 1.15f;
    [SerializeField] private float popDuration = 0.12f;
    [Tooltip("화면 아래로 내려가는 거리")]
    [SerializeField] private float dropDistance = 650f;
    [SerializeField] private float dropDuration = 0.35f;

    public bool IsPlaying { get; private set; }

    private struct Home
    {
        public Transform parent;
        public int sibling;
        public Vector2 anchorMin, anchorMax, pivot, anchoredPos, size;
        public Quaternion rotation;
        public Vector3 scale;
        public CanvasGroup group; // 알약 + 자식(그림자 등)을 함께 페이드
    }

    private static readonly Vector3 EffectStagePosition = new Vector3(0f, -5000f, 0f); // 화면 밖 무대

    private readonly List<Home> homes = new List<Home>();
    private Sequence seq;
    private GameObject effectStage;
    private RenderTexture effectRT;

    private void Awake()
    {
        foreach (var p in pills)
        {
            homes.Add(p == null ? default : new Home
            {
                parent = p.parent,
                sibling = p.GetSiblingIndex(),
                anchorMin = p.anchorMin,
                anchorMax = p.anchorMax,
                pivot = p.pivot,
                anchoredPos = p.anchoredPosition,
                size = p.sizeDelta,
                rotation = p.localRotation,
                scale = p.localScale,
                // 이미지 색의 투명도는 건드리지 않고(인스펙터 값 유지), CanvasGroup으로 통째로 페이드
                group = p.TryGetComponent<CanvasGroup>(out var cg) ? cg : p.gameObject.AddComponent<CanvasGroup>(),
            });
        }
    }

    private void OnEnable() => ResetPills();

    private void OnDisable()
    {
        seq?.Kill();
        IsPlaying = false;
        DestroyEffect();
    }

    private void OnDestroy() => DestroyEffect();

    /// <summary>팝업이 열릴 때: 알약을 손바닥으로 되돌리고 이펙트/버튼 상태 초기화</summary>
    private void ResetPills()
    {
        seq?.Kill();
        IsPlaying = false;
        DestroyEffect();

        for (int i = 0; i < pills.Length; i++)
        {
            var p = pills[i];
            if (p == null) continue;
            var h = homes[i];
            p.DOKill();
            p.SetParent(h.parent, false);
            p.SetSiblingIndex(h.sibling);
            p.anchorMin = h.anchorMin;
            p.anchorMax = h.anchorMax;
            p.pivot = h.pivot;
            p.anchoredPosition = h.anchoredPos;
            p.sizeDelta = h.size;
            p.localRotation = h.rotation;
            p.localScale = h.scale;
            if (h.group != null)
            {
                h.group.DOKill();
                h.group.alpha = 1f;
                h.group.blocksRaycasts = false;
            }
            p.gameObject.SetActive(true);
        }

        if (effectView != null)
        {
            effectView.DOKill();
            effectView.gameObject.SetActive(false);
        }

        foreach (var b in buttonsToLock) if (b != null) b.interactable = true;
    }

    /// <summary>알약 획득 모션 재생. 끝나면 onComplete 호출.</summary>
    public void Play(Action onComplete)
    {
        if (IsPlaying) return;
        IsPlaying = true;

        foreach (var b in buttonsToLock) if (b != null) b.interactable = false;

        var root = (RectTransform)transform;
        seq = DOTween.Sequence().SetUpdate(true);

        // 1. 이펙트 화면(RawImage)을 알약들 바로 뒤에 배치
        if (effectView != null)
        {
            var v = effectView.rectTransform;
            v.SetParent(root, false);
            v.SetAsLastSibling();
            v.anchorMin = v.anchorMax = v.pivot = new Vector2(0.5f, 0.5f);
            v.anchoredPosition = floatOffset;
            v.sizeDelta = new Vector2(effectViewSize, effectViewSize);
            v.localScale = Vector3.one;
            effectView.raycastTarget = false;
            effectView.gameObject.SetActive(false);
        }

        // 2. 알약들: 화면 중앙 위로 떠오르며 커짐 (이펙트보다 앞에 그려지도록 맨 뒤 형제로)
        int count = pills.Length;
        for (int i = 0; i < count; i++)
        {
            var p = pills[i];
            if (p == null) continue;

            Vector3 world = p.position;
            p.SetParent(root, true);
            p.SetAsLastSibling();
            p.position = world;

            float t = count > 1 ? (i / (float)(count - 1)) - 0.5f : 0f; // -0.5 ~ 0.5
            Vector3 target = new Vector3(floatOffset.x + t * pillSpacing, floatOffset.y - t * 30f, 0f);
            Vector3 scale = p.localScale * floatScale;

            seq.Insert(0f, p.DOLocalMove(target, riseDuration).SetEase(Ease.OutCubic));
            seq.Insert(0f, p.DOScale(scale, riseDuration).SetEase(Ease.OutBack));

            // 3. 떠 있는 동안 잔잔한 바운스 (좌우 흔들림 없음)
            seq.Insert(riseDuration, p.DOLocalMoveY(target.y + bobHeight, holdDuration * 0.5f)
                .SetEase(Ease.InOutSine).SetLoops(2, LoopType.Yoyo));
        }

        // 4. 알약이 거의 다 모였을 때 이펙트 재생
        if (effectView != null && effectPrefab != null)
            seq.InsertCallback(riseDuration * effectStartProgress, StartEffect);

        float collectAt = riseDuration + holdDuration;

        // 5. 수집: 이펙트가 먼저 사라지고 → 알약이 살짝 커졌다가 작아지며 화면 아래로
        if (effectView != null)
            seq.Insert(collectAt, effectView.DOFade(0f, effectFadeOutDuration));

        for (int i = 0; i < pills.Length; i++)
        {
            var p = pills[i];
            if (p == null) continue;
            seq.Insert(collectAt, p.DOScale(p.localScale * floatScale * popScale, popDuration).SetEase(Ease.OutQuad));
            float dropAt = collectAt + popDuration;
            seq.Insert(dropAt, p.DOLocalMoveY(floatOffset.y - dropDistance, dropDuration).SetEase(Ease.InQuad));
            seq.Insert(dropAt, p.DOScale(p.localScale * floatScale * 0.3f, dropDuration).SetEase(Ease.InQuad));
            var group = homes[i].group;
            if (group != null) seq.Insert(dropAt + dropDuration * 0.4f, group.DOFade(0f, dropDuration * 0.6f));
        }

        seq.OnComplete(() =>
        {
            foreach (var p in pills) if (p != null) p.gameObject.SetActive(false);
            if (effectView != null) effectView.gameObject.SetActive(false);
            DestroyEffect();
            IsPlaying = false;
            onComplete?.Invoke();
        });
    }

    /// <summary>화면 밖 무대에 이펙트 + 전용 카메라를 만들고, 카메라 화면을 RawImage에 연결</summary>
    private void StartEffect()
    {
        DestroyEffect();

        effectRT = new RenderTexture(effectTextureSize, effectTextureSize, 16, RenderTextureFormat.ARGB32) { name = "PillFX_RT" };
        effectRT.Create();

        effectStage = new GameObject("PillFX Stage");
        effectStage.transform.position = EffectStagePosition;

        var camGo = new GameObject("PillFX Camera");
        camGo.transform.SetParent(effectStage.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0f, -10f);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = effectCaptureSize * 0.5f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 30f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.cullingMask = 1 << effectLayer;
        cam.targetTexture = effectRT;
        cam.depth = -100;
        cam.allowHDR = false;
        cam.allowMSAA = false;

        var fx = Instantiate(effectPrefab, effectStage.transform);
        fx.transform.localPosition = Vector3.zero;
        fx.transform.localRotation = Quaternion.identity;
        foreach (var t in fx.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = effectLayer;
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.useUnscaledTime = true; // 일시정지 중에도 재생
        }
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Play(true);

        effectView.texture = effectRT;
        SetAlpha(effectView, effectOpacity);
        effectView.gameObject.SetActive(true);
    }

    private void DestroyEffect()
    {
        if (effectView != null) effectView.texture = null;
        if (effectStage != null) Destroy(effectStage);
        effectStage = null;
        if (effectRT != null)
        {
            effectRT.Release();
            Destroy(effectRT);
        }
        effectRT = null;
    }

    private static void SetAlpha(Graphic g, float a)
    {
        if (g == null) return;
        var col = g.color;
        col.a = a;
        g.color = col;
    }
}
