using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// ItemShowcase의 "무대" 연출: 반투명 검은 배경, 아이템 전용 카메라, 화면 아래 대화창 내리기.
///
/// 팝업 UI(Screen Space - Overlay)에 검은 배경을 깔면 3D 아이템까지 같이 어두워지므로,
/// 떠 있는 아이템·이펙트를 비어 있는 레이어(showcaseLayer)로 옮기고 그 레이어만 그리는
/// 오버레이 카메라(URP Camera Stack)를 메인 카메라 위에 겹칩니다.
/// 그리는 순서: 장면(메인 카메라) → 검은 배경 → 아이템·이펙트(오버레이 카메라) → 팝업 글자·버튼(UI)
/// </summary>
[Serializable]
public class ItemShowcaseStage
{
    [Header("반투명 검은 배경")]
    [Tooltip("아이템이 떠 있는 동안 뒤 장면을 어둡게 해서 아이템을 강조합니다.")]
    public bool dimBackground = true;
    [Tooltip("검은 배경 진하기 (0 = 투명, 1 = 완전히 검정)")]
    [Range(0f, 1f)] public float dimAlpha = 0.6f;
    [Tooltip("검은 배경이 나타나는 시간 (초). 사라질 때는 이펙트가 사라지는 시간과 같습니다.")]
    public float dimFadeInDuration = 0.25f;
    [Tooltip("떠 있는 아이템을 그릴 때 쓰는 레이어 번호. 다른 오브젝트가 쓰지 않는 빈 레이어여야 합니다.")]
    [Range(8, 31)] public int showcaseLayer = 30;

    [Header("화면 아래 대화창 내리기")]
    [Tooltip("아이템이 떠 있는 동안 대화창(DialogueManager의 TextBox)을 화면 아래로 내립니다.")]
    public bool slideDownDialogueBox = true;
    [Tooltip("대화창 말고도 같이 내릴 UI가 있으면 여기에 넣으세요.")]
    public List<RectTransform> extraSlideDownUI = new List<RectTransform>();
    [Tooltip("내려가며 투명해지고, 올라오며 선명해지는 시간 (초)")]
    public float uiSlideDuration = 0.2f;

    // ───────── 실행 중 상태 ─────────
    [NonSerialized] private Camera mainCam;
    [NonSerialized] private Camera stageCam;
    [NonSerialized] private CanvasGroup dimGroup;
    [NonSerialized] private RectTransform dimRect;
    [NonSerialized] private int mainCullingMask;
    [NonSerialized] private bool active;

    [NonSerialized] private readonly List<KeyValuePair<GameObject, int>> layerBackup = new List<KeyValuePair<GameObject, int>>();
    [NonSerialized] private readonly List<RectTransform> slidUI = new List<RectTransform>();

    const float DimDistance = 3f; // 검은 배경을 카메라에서 이만큼 뒤에 둠 (아이템·이펙트보다 뒤)

    /// <summary>아이템이 떠오르기 시작할 때.</summary>
    public void Begin(Camera cam, Transform item)
    {
        End(); // 혹시 남아 있던 상태 정리
        mainCam = cam;
        if (mainCam == null) return;
        active = true;

        if (dimBackground) SetupStageCamera();
        if (stageCam != null)
        {
            MoveToStageLayer(item.gameObject);

            dimGroup.DOKill();
            dimGroup.alpha = 0f;
            dimGroup.DOFade(1f, dimFadeInDuration).SetUpdate(true);
        }

        SlideDownUI();
    }

    /// <summary>이펙트 등이 생기면 같은 레이어로 옮겨서 아이템과 함께 검은 배경 위에 보이게 합니다.</summary>
    public void AddToStage(GameObject go)
    {
        if (active && stageCam != null && go != null) MoveToStageLayer(go);
    }

    /// <summary>예/아니오를 눌렀을 때: 검은 배경을 걷어냅니다.</summary>
    public void FadeOutDim(float duration)
    {
        if (dimGroup == null) return;
        dimGroup.DOKill();
        dimGroup.DOFade(0f, duration).SetUpdate(true);
    }

    /// <summary>아이템이 다시 장면 속으로 돌아갈 때 (아니오): 원래 레이어로 되돌려 가구 등에 정상적으로 가려지게 합니다.</summary>
    public void ReleaseItem()
    {
        RestoreLayers();
    }

    /// <summary>연출이 완전히 끝났을 때 (아이템 확대 상태가 아님).</summary>
    public void End()
    {
        if (!active) return;
        active = false;

        RestoreLayers();

        if (dimGroup != null)
        {
            dimGroup.DOKill();
            dimGroup.alpha = 0f;
        }
        if (stageCam != null)
        {
            stageCam.enabled = false;
            if (mainCam != null) mainCam.cullingMask = mainCullingMask;
        }

        SlideUpUI();
    }

    /// <summary>매 프레임: 아이템 카메라를 메인 카메라와 같은 시야로 맞춥니다.</summary>
    public void Sync()
    {
        if (!active || stageCam == null || mainCam == null) return;
        stageCam.fieldOfView = mainCam.fieldOfView;
        stageCam.nearClipPlane = mainCam.nearClipPlane;
        stageCam.farClipPlane = Mathf.Max(mainCam.farClipPlane, DimDistance + 1f);
        FitDimToView();
    }

    // ───────── 아이템 전용 카메라 + 검은 배경 ─────────

    private void SetupStageCamera()
    {
        var mainData = mainCam.GetUniversalAdditionalCameraData();
        if (mainData == null || mainData.renderType != CameraRenderType.Base) return;

        if (stageCam == null)
        {
            var camGo = new GameObject("ItemShowcase Camera");
            camGo.transform.SetParent(mainCam.transform, false);
            stageCam = camGo.AddComponent<Camera>();
            var data = stageCam.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Overlay;
            // clearDepth는 기본값 true: 장면 깊이를 지워서 아이템이 가구에 가려지지 않음
            data.renderShadows = false;
            stageCam.cullingMask = 1 << showcaseLayer;

            // 검은 배경: 아이템 카메라 앞 DimDistance 위치의 월드 캔버스
            var canvasGo = new GameObject("ItemShowcase Dim");
            canvasGo.layer = showcaseLayer;
            canvasGo.transform.SetParent(camGo.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, DimDistance);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = stageCam;
            canvas.sortingOrder = -100; // 이펙트(0)보다 먼저 그려서 이펙트가 검은 배경 위에 보이게
            dimGroup = canvasGo.AddComponent<CanvasGroup>();
            dimGroup.blocksRaycasts = false;
            dimGroup.interactable = false;
            dimGroup.alpha = 0f;

            var imgGo = new GameObject("Dim");
            imgGo.layer = showcaseLayer;
            imgGo.transform.SetParent(canvasGo.transform, false);
            var img = imgGo.AddComponent<Image>();
            img.raycastTarget = false;
            dimRect = img.rectTransform;
            dimRect.anchorMin = dimRect.anchorMax = new Vector2(0.5f, 0.5f);
            dimRect.sizeDelta = Vector2.one;
            dimRect.localScale = Vector3.one;
            // 색은 FitDimToView에서 지정
        }

        if (!mainData.cameraStack.Contains(stageCam)) mainData.cameraStack.Add(stageCam);

        mainCullingMask = mainCam.cullingMask;
        mainCam.cullingMask &= ~(1 << showcaseLayer); // 메인 카메라는 떠 있는 아이템을 안 그림
        stageCam.enabled = true;
        Sync();
    }

    private void FitDimToView()
    {
        if (dimRect == null) return;
        var img = dimRect.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, dimAlpha);
        float h = 2f * DimDistance * Mathf.Tan(mainCam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.2f;
        float w = h * Mathf.Max(0.1f, mainCam.aspect) * 1.2f;
        dimRect.sizeDelta = new Vector2(w, h);
    }

    private void MoveToStageLayer(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            layerBackup.Add(new KeyValuePair<GameObject, int>(t.gameObject, t.gameObject.layer));
            t.gameObject.layer = showcaseLayer;
        }
    }

    private void RestoreLayers()
    {
        foreach (var kv in layerBackup)
        {
            if (kv.Key != null) kv.Key.layer = kv.Value;
        }
        layerBackup.Clear();
    }

    // ───────── 대화창 내리기/올리기 ─────────

    private void SlideDownUI()
    {
        var targets = new List<RectTransform>();
        if (slideDownDialogueBox && DialogueManager.Instance != null && DialogueManager.Instance.dialogueBoxPanel != null)
        {
            targets.Add(DialogueManager.Instance.dialogueBoxPanel.transform as RectTransform);
        }
        foreach (var r in extraSlideDownUI) if (r != null && !targets.Contains(r)) targets.Add(r);

        foreach (var rt in targets)
        {
            if (rt == null) continue;
            var group = GetFadeGroup(rt);
            rt.DOKill();
            group.DOKill();

            // 원래 위치·투명도는 처음 한 번만 기억 (올라오는 도중에 다시 클릭해도 어중간한 값이 저장되지 않게)
            if (!uiHome.TryGetValue(rt, out var home))
            {
                home = new UIHome { pos = rt.anchoredPosition, alpha = group.alpha };
                uiHome[rt] = home;
            }
            slidUI.Add(rt);

            float drop = rt.rect.height * rt.localScale.y + 40f;
            rt.DOAnchorPosY(home.pos.y - drop, uiSlideDuration).SetEase(Ease.InCubic).SetUpdate(true);
            // 내려가면서 점점 투명해짐 (완전히 안 보이게)
            group.DOFade(0f, uiSlideDuration).SetEase(Ease.InQuad).SetUpdate(true);
        }
    }

    private struct UIHome { public Vector2 pos; public float alpha; }
    [NonSerialized] private readonly Dictionary<RectTransform, UIHome> uiHome = new Dictionary<RectTransform, UIHome>();

    /// <summary>UI 전체(자식 글자 포함) 투명도를 한 번에 조절하기 위한 CanvasGroup. 없으면 붙입니다.</summary>
    private static CanvasGroup GetFadeGroup(RectTransform rt)
    {
        var group = rt.GetComponent<CanvasGroup>();
        if (group == null) group = rt.gameObject.AddComponent<CanvasGroup>();
        return group;
    }

    private void SlideUpUI()
    {
        for (int i = 0; i < slidUI.Count; i++)
        {
            var rt = slidUI[i];
            if (rt == null || !uiHome.TryGetValue(rt, out var home)) continue;
            rt.DOKill();
            rt.DOAnchorPos(home.pos, uiSlideDuration).SetEase(Ease.OutCubic).SetUpdate(true);

            // 올라오면서 다시 선명해짐
            var group = GetFadeGroup(rt);
            group.DOKill();
            group.DOFade(home.alpha, uiSlideDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        }
        slidUI.Clear();
    }
}
