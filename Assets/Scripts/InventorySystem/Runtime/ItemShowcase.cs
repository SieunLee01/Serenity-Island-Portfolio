using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// 아이템 획득 선택 연출.
/// 1) Show: 클릭한 아이템이 카메라 앞(화면 중앙)으로 떠올라 위아래로 잔잔하게 바운스하고,
///    뒤에 강조 이펙트가 반복 재생됩니다. 마우스 드래그로 아이템을 360도 돌려볼 수 있습니다.
/// 2) Collect(예): 이펙트가 먼저 사라진 뒤, 아이템이 살짝 커졌다가 작아지면서 화면 아래로 사라집니다.
/// 3) Return(아니오): 이펙트가 먼저 사라진 뒤, 아이템이 원래 자리·회전·크기로 돌아갑니다.
/// ItemPickupPopup과 같은 오브젝트(PopupManager)에 붙이면 자동으로 사용됩니다.
/// 이 컴포넌트가 없는 씬은 기존 연출 그대로 동작합니다.
/// </summary>
public class ItemShowcase : MonoBehaviour
{
    /// <summary>연출 중이면 true. 이 동안 카메라 조작/다른 아이템 클릭을 막습니다.</summary>
    public static bool IsBusy { get; private set; }

    [Header("강조 이펙트 (아이템 뒤에 표시)")]
    [SerializeField] private GameObject highlightEffectPrefab;
    [Tooltip("이펙트 크기 (m). 아이템 크기와 상관없이 이 크기로 표시됩니다.")]
    [SerializeField] private float effectSize = 0.48f;
    [Tooltip("이펙트 불투명도 (1 = 원본, 0.8 = 80%)")]
    [Range(0f, 1f)] [SerializeField] private float effectOpacity = 0.8f;
    [Tooltip("이펙트를 아이템보다 얼마나 뒤(카메라 반대쪽)에 둘지 (m)")]
    [SerializeField] private float effectBehindOffset = 0.15f;
    [Tooltip("버튼을 누른 뒤 이펙트가 사라지는 시간 (초). 이펙트가 다 사라진 다음 아이템이 움직입니다.")]
    [SerializeField] private float effectFadeOutDuration = 0.2f;
    [Tooltip("이펙트가 나오는 시점. 아이템이 떠오르는 진행도 기준 (0.7 = 70% 왔을 때, 1 = 완전히 도착했을 때)")]
    [Range(0f, 1f)] [SerializeField] private float effectStartProgress = 0.7f;

    [Header("화면 중앙 위치")]
    [Tooltip("카메라에서 떨어진 거리 (m)")]
    [SerializeField] private float distanceFromCamera = 0.6f;
    [Tooltip("화면 중앙에서 위/아래로 옮기기 (m, +는 위)")]
    [SerializeField] private float verticalOffset = 0f;
    [Tooltip("떠 있을 때 아이템 크기 (가장 긴 변, m). 아이템마다 원래 크기가 달라도 이 크기로 맞춥니다. 이펙트 크기는 바뀌지 않습니다.")]
    [FormerlySerializedAs("displaySize")]
    [SerializeField] private float itemSize = 0.22f;

    [Header("카메라 라이트(손전등) 밝기")]
    [Tooltip("아이템이 떠 있는 동안 카메라에 붙은 라이트를 어둡게 합니다 (카메라 바로 앞이라 너무 밝게 보이는 것 방지).")]
    [SerializeField] private bool dimCameraLights = true;
    [Tooltip("떠 있는 동안의 카메라 라이트 밝기 (원래 밝기 대비. 0.15 = 15%)")]
    [Range(0f, 1f)] [SerializeField] private float cameraLightScale = 0.15f;
    [Tooltip("라이트가 어두워지거나 다시 밝아지는 시간 (초)")]
    [SerializeField] private float cameraLightFadeDuration = 0.3f;

    [Header("아이템 밝기 맞추기 (씬 조명)")]
    [Tooltip("떠오른 아이템이 원래 놓여 있던 자리보다 밝아 보이지 않게 아이템만 어둡게 합니다.\n" +
             "(그늘에 있던 아이템이 햇빛 아래로 올라오거나, 밝은 조명 가까이로 올 때 번쩍이는 것 방지)")]
    [SerializeField] private bool matchSceneBrightness = true;
    [Tooltip("자동 보정으로 어두워질 수 있는 한계 (원래 밝기 대비)")]
    [Range(0.1f, 1f)] [SerializeField] private float minItemBrightness = 0.35f;
    [Tooltip("씬별 추가 밝기 배율. 아이템이 여전히 너무 밝으면 낮추세요 (예: Beach 0.7)")]
    [Range(0.2f, 1.5f)] [SerializeField] private float itemBrightness = 1f;
    [Tooltip("햇빛(Directional)이 가려진 곳으로 판단될 때 남는 빛의 비율")]
    [Range(0f, 1f)] [SerializeField] private float shadowedSunFactor = 0.25f;

    [Header("떠오르기 / 바운스")]
    [SerializeField] private float flyDuration = 0.6f;
    [Tooltip("위아래 바운스 높이 (m). 0이면 멈춰 있음")]
    [SerializeField] private float bounceHeight = 0.006f;
    [Tooltip("바운스 한 번(위→아래→위)에 걸리는 시간 (초)")]
    [SerializeField] private float bouncePeriod = 2.4f;

    [Header("마우스 드래그로 돌려보기")]
    [Tooltip("마우스를 1픽셀 움직일 때 회전 각도")]
    [SerializeField] private float dragRotateSpeed = 0.4f;

    [Header("획득(예)")]
    [Tooltip("처음에 살짝 커지는 배율 (1.15 = 15% 커짐)")]
    [SerializeField] private float collectPopScale = 1.15f;
    [Tooltip("살짝 커지는 시간 (초)")]
    [SerializeField] private float collectPopDuration = 0.12f;
    [Tooltip("작아지면서 화면 아래로 내려가는 거리 (m). 0.35면 화면 아래 끝 근처")]
    [SerializeField] private float collectDropDistance = 0.35f;
    [Tooltip("작아지면서 아래로 사라지는 시간 (초)")]
    [SerializeField] private float collectDropDuration = 0.35f;

    [Header("돌아가기(아니오)")]
    [Tooltip("원래 자리로 돌아가는 시간 (초)")]
    [SerializeField] private float returnTime = 0.3f;

    [Header("검은 배경 / 대화창 내리기")]
    [SerializeField] private ItemShowcaseStage stage = new ItemShowcaseStage();

    private enum State { Idle, FlyIn, Floating, EffectOut, Collecting, Returning }
    private State state = State.Idle;
    private State afterEffectOut; // 이펙트가 사라진 뒤 시작할 단계 (Collecting / Returning)

    private Transform item;
    private Camera cam;
    private Collider[] itemColliders;

    // 원래 자리 (월드 기준)
    private Vector3 homePos;
    private Quaternion homeRot;
    private Vector3 homeScale;
    private Vector3 showScale;
    // 카메라 기준 아이템 회전 (드래그하면 바뀜). 클릭했을 때 보이던 각도에서 시작
    private Quaternion rotRelativeToCamera;
    // 아이템 피벗 → 보이는 중심(렌더러 중심) 오프셋 (아이템 로컬 좌표). 드래그 시 제자리에서 돌도록
    private Vector3 centerLocal;

    // 연출 진행
    private float timer;
    private float bounceTime;
    private Vector3 fromPos;
    private Quaternion fromRot;
    private Vector3 fromScale;
    private Vector3 fromCenter; // 단계 시작 시 아이템의 보이는 중심 (월드)
    private Action onFinished;

    // 드래그
    private bool dragging;
    private Vector3 lastMouse;

    // 강조 이펙트
    private GameObject effect;
    private Vector3 effectBaseScale;
    private bool effectPending; // 아이템 도착 후 이펙트를 재생해야 하는지

    // 카메라 라이트 원래 밝기
    private readonly List<Light> camLights = new List<Light>();
    private readonly List<float> camLightIntensity = new List<float>();
    private float lightBlend; // 0 = 원래 밝기, 1 = 어둡게
    private float homeDistance; // 클릭했을 때 카메라 ↔ 아이템 거리

    // 아이템별 조절값 (ItemObject 인스펙터)
    private float sizeMul = 1f, bounceMul = 1f, effectMul = 1f;
    // 클릭 시 꺼 둔 아이템 자식 이펙트 (아니오 → 다시 켬)
    private readonly List<GameObject> hiddenObjects = new List<GameObject>();

    private void OnDisable()
    {
        // 씬 전환 등으로 중간에 꺼져도 입력이 잠기거나 라이트가 어두운 채로 남지 않도록
        IsBusy = false;
        RestoreCameraLights();
        RestoreItemBrightness();
        stage.End();
    }

    /// <summary>아이템을 화면 중앙으로 띄웁니다.</summary>
    public void Show(GameObject itemObject)
    {
        if (itemObject == null) return;
        cam = Camera.main;
        if (cam == null) return;

        item = itemObject.transform;
        homePos = item.position;
        homeRot = item.rotation;
        homeScale = item.localScale;
        rotRelativeToCamera = Quaternion.Inverse(cam.transform.rotation) * homeRot;

        // 클릭이 다시 걸리지 않도록 콜라이더 끄기
        itemColliders = item.GetComponentsInChildren<Collider>();
        foreach (var c in itemColliders) c.enabled = false;

        // 아이템별 조절값 읽기
        var settings = item.GetComponent<ItemObject>();
        sizeMul = settings != null ? settings.showcaseSize : 1f;
        bounceMul = settings != null ? settings.showcaseBounce : 1f;
        effectMul = settings != null ? settings.showcaseEffectSize : 1f;

        // 아이템에 붙어 있던 자식 이펙트 숨기기 (크기 측정 전에 꺼야 이펙트 크기가 섞이지 않음)
        HideChildEffects(settings);

        // 아이템 크기를 itemSize × 아이템별 배율에 맞추고, 보이는 중심을 기억
        float longest = MeasureBounds(item, out Vector3 worldCenter);
        float factor = longest > 0.0001f ? itemSize * sizeMul / longest : 1f;
        showScale = homeScale * factor;
        centerLocal = item.InverseTransformPoint(worldCenter);
        homeDistance = Mathf.Max(0.01f, Vector3.Distance(cam.transform.position, worldCenter));
        CaptureItemBrightness(worldCenter);

        bounceTime = 0f;
        dragging = false;
        BeginPhase(State.FlyIn);
        IsBusy = true;

        CaptureCameraLights();
        // 검은 배경 깔기 + 아이템을 전용 카메라로 + 대화창 내리기
        stage.Begin(cam, item);
        // 이펙트는 아이템이 중앙에 도착(확대 완료)한 뒤에 재생합니다.
        DestroyEffectNow();
        effectPending = true;
    }

    /// <summary>예: 이펙트가 먼저 사라지고, 아이템이 살짝 떠올랐다가 사라진 뒤 삭제.</summary>
    public void Collect(Action onDone = null) => EndWith(State.Collecting, onDone);

    /// <summary>아니오: 이펙트가 먼저 사라지고, 아이템이 원래 자리로 돌아감.</summary>
    public void Return(Action onDone = null) => EndWith(State.Returning, onDone);

    private void EndWith(State next, Action onDone)
    {
        if (item == null) { onDone?.Invoke(); return; }
        onFinished = onDone;
        dragging = false;
        effectPending = false; // 아직 안 나온 이펙트는 취소
        // 검은 배경은 이펙트와 같은 속도로 걷어냄 (아이템이 움직이기 전에 다 사라지도록)
        stage.FadeOutDim(effectFadeOutDuration);
        afterEffectOut = next;
        BeginPhase(State.EffectOut);
    }

    private void BeginPhase(State next)
    {
        state = next;
        timer = 0f;
        if (item != null)
        {
            fromPos = item.position;
            fromRot = item.rotation;
            fromScale = item.localScale;
            fromCenter = item.TransformPoint(centerLocal);
        }
    }

    private void LateUpdate()
    {
        if (state == State.Idle) return;
        if (item == null || cam == null) { Finish(); return; }

        float dt = Time.unscaledDeltaTime;
        timer += dt;
        stage.Sync();

        Transform camT = cam.transform;
        Vector3 anchor = Anchor();

        // 떠 있는 동안: 바운스는 위아래로만 (좌우 움직임 없음)
        bool hovering = state == State.FlyIn || state == State.Floating || state == State.EffectOut;
        if (hovering) bounceTime += dt;
        float period = Mathf.Max(0.1f, bouncePeriod);
        Vector3 bounce = camT.up * (Mathf.Sin(bounceTime / period * Mathf.PI * 2f) * bounceHeight * bounceMul);

        if (state == State.Floating) HandleDrag();

        Quaternion showRot = camT.rotation * rotRelativeToCamera;

        switch (state)
        {
            case State.FlyIn:
            {
                float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, flyDuration));
                float e = EaseOutBack(t);
                item.rotation = Quaternion.Slerp(fromRot, showRot, EaseOutCubic(t));
                item.localScale = Vector3.LerpUnclamped(fromScale, showScale, e);
                // 피벗이 아니라 '보이는 중심'을 화면 중앙 anchor까지 옮김.
                // (피벗이 모델에서 멀리 떨어진 아이템은 피벗을 옮기면 크기가 바뀌는 동안 모델이 카메라 쪽으로
                //  크게 휘어 들어와 순간적으로 엄청 커 보였음. 위치는 튀지 않게 EaseOutCubic)
                Vector3 center = Vector3.Lerp(fromCenter, anchor + bounce * t, EaseOutCubic(t));
                item.position = center - CenterOffsetWorld();

                // 아이템이 거의 확대됐을 때 이펙트 재생
                if (effectPending && t >= effectStartProgress)
                {
                    effectPending = false;
                    SpawnEffect();
                }

                if (t >= 1f)
                {
                    state = State.Floating;
                    timer = 0f; // 이제부터 timer = 도착 후 지난 시간
                }
                break;
            }
            case State.Floating:
            case State.EffectOut:
            {
                item.rotation = showRot;
                item.localScale = showScale;
                item.position = anchor + bounce - CenterOffsetWorld();

                if (state == State.EffectOut)
                {
                    float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, effectFadeOutDuration));
                    if (effect != null) effect.transform.localScale = effectBaseScale * (1f - EaseOutCubic(t));
                    if (t >= 1f)
                    {
                        DestroyEffectNow();
                        // 제자리로 돌아갈 때는 원래 레이어로 되돌려 가구 등에 정상적으로 가려지게
                        if (afterEffectOut == State.Returning) stage.ReleaseItem();
                        BeginPhase(afterEffectOut);
                    }
                }
                break;
            }
            case State.Collecting:
            {
                item.rotation = fromRot;

                // 1) 살짝 커지기
                float popT = Mathf.Clamp01(timer / Mathf.Max(0.01f, collectPopDuration));
                // 2) 작아지면서 화면 아래로 떨어지듯 사라지기 (점점 빨라짐)
                float dropT = Mathf.Clamp01((timer - collectPopDuration) / Mathf.Max(0.01f, collectDropDuration));

                float size = timer < collectPopDuration
                    ? Mathf.Lerp(1f, collectPopScale, EaseOutCubic(popT))
                    : Mathf.Lerp(collectPopScale, 0f, EaseInQuad(dropT));
                item.localScale = fromScale * size;

                // 보이는 중심 기준으로 이동 (작아져도 중심이 흔들리지 않게)
                Vector3 center = fromCenter - camT.up * (collectDropDistance * EaseInCubic(dropT));
                item.position = center - CenterOffsetWorld();

                if (dropT >= 1f)
                {
                    // 삭제하지 않고 원래 자리·모습으로 되돌린 뒤 숨김 (인벤토리에서 버리면 다시 나타남)
                    var collected = item.gameObject;
                    item.position = homePos;
                    item.rotation = homeRot;
                    item.localScale = homeScale;
                    foreach (var c in itemColliders) if (c != null) c.enabled = true;
                    RestoreChildEffects();
                    Finish(); // 레이어·카메라 원래대로
                    if (collected.TryGetComponent<ItemChecker>(out var checker)) checker.HideAsCollected();
                    else collected.SetActive(false);
                }
                break;
            }
            case State.Returning:
            {
                float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, returnTime));
                float e = EaseInOutCubic(t);
                item.position = Vector3.Lerp(fromPos, homePos, e);
                item.rotation = Quaternion.Slerp(fromRot, homeRot, e);
                item.localScale = Vector3.Lerp(fromScale, homeScale, e);
                if (t >= 1f)
                {
                    item.position = homePos;
                    item.rotation = homeRot;
                    item.localScale = homeScale;
                    foreach (var c in itemColliders) if (c != null) c.enabled = true;
                    RestoreChildEffects();
                    Finish();
                }
                break;
            }
        }

        if (effect != null && hovering)
        {
            effect.transform.position = anchor + camT.forward * effectBehindOffset;
        }

        // 아이템을 옮긴 "다음"에 라이트 계산 (이번 프레임의 실제 거리 기준)
        if (item != null) UpdateCameraLights(hovering, dt);
    }

    // ───────── 드래그로 돌려보기 ─────────

    private void HandleDrag()
    {
        if (Input.GetMouseButtonDown(0) && !IsPointerOnButton())
        {
            dragging = true;
            lastMouse = Input.mousePosition;
        }
        if (!Input.GetMouseButton(0)) dragging = false;
        if (!dragging) return;

        Vector3 delta = Input.mousePosition - lastMouse;
        lastMouse = Input.mousePosition;
        if (delta.sqrMagnitude < 0.0001f) return;

        // 카메라 기준: 좌우 드래그 = 세로축 회전, 위아래 드래그 = 가로축 회전
        Quaternion yaw = Quaternion.AngleAxis(-delta.x * dragRotateSpeed, Vector3.up);
        Quaternion pitch = Quaternion.AngleAxis(delta.y * dragRotateSpeed, Vector3.right);
        rotRelativeToCamera = yaw * pitch * rotRelativeToCamera;
    }

    /// <summary>마우스가 예/아니오 같은 버튼 위에 있으면 드래그를 시작하지 않습니다.</summary>
    private static bool IsPointerOnButton()
    {
        if (EventSystem.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);
        foreach (var r in results)
        {
            if (r.gameObject != null && r.gameObject.GetComponentInParent<Selectable>() != null) return true;
        }
        return false;
    }

    // ───────── 아이템 자식 이펙트 숨기기/복구 ─────────

    private void HideChildEffects(ItemObject settings)
    {
        hiddenObjects.Clear();

        // 1) 자식에 있는 파티클 이펙트 (아이템 자기 자신은 제외)
        foreach (var ps in item.GetComponentsInChildren<ParticleSystem>())
        {
            if (ps.transform != item) Hide(ps.gameObject);
        }

        // 2) 인스펙터에서 직접 지정한 오브젝트
        if (settings != null)
        {
            foreach (var go in settings.hideWhileShowcasing) Hide(go);
        }
    }

    private void Hide(GameObject go)
    {
        if (go == null || go == item.gameObject || !go.activeSelf || hiddenObjects.Contains(go)) return;
        go.SetActive(false);
        hiddenObjects.Add(go);
    }

    private void RestoreChildEffects()
    {
        foreach (var go in hiddenObjects) if (go != null) go.SetActive(true);
        hiddenObjects.Clear();
    }

    // ───────── 카메라 라이트 어둡게/복구 ─────────

    private void CaptureCameraLights()
    {
        RestoreCameraLights();
        if (!dimCameraLights || cam == null) return;
        foreach (var l in cam.GetComponentsInChildren<Light>())
        {
            camLights.Add(l);
            camLightIntensity.Add(l.intensity);
        }
        lightBlend = 0f;
    }

    private void UpdateCameraLights(bool dim, float dt)
    {
        float speed = 1f / Mathf.Max(0.01f, cameraLightFadeDuration);
        lightBlend = Mathf.MoveTowards(lightBlend, dim ? 1f : 0f, speed * dt);
        UpdateItemBrightness();
        if (camLights.Count == 0) return;
        float k = Mathf.Lerp(1f, cameraLightScale, lightBlend);

        // 거리 보정: 빛은 거리의 제곱에 반비례해 밝아집니다.
        // 아이템이 카메라(라이트) 쪽으로 다가오는 만큼 바로 어둡게 해서,
        // 아이템이 받는 빛이 클릭했을 때보다 밝아지지 않게 합니다 (확대될 때 번쩍임 방지).
        // 돌아갈 때도 아이템이 멀어지는 만큼만 다시 밝아집니다.
        float d = Vector3.Distance(cam.transform.position, item.TransformPoint(centerLocal));
        float ratio = d / homeDistance;
        float distanceK = Mathf.Clamp(ratio * ratio, cameraLightScale, 1f);
        k = Mathf.Min(k, distanceK);

        for (int i = 0; i < camLights.Count; i++)
        {
            if (camLights[i] != null) camLights[i].intensity = camLightIntensity[i] * k;
        }
    }

    // ───────── 씬 조명에 맞춰 아이템 밝기 보정 ─────────

    private struct TintSlot { public Renderer renderer; public int index; public int prop; public Color color; }
    private readonly List<TintSlot> tintSlots = new List<TintSlot>();
    private readonly List<Light> sceneLights = new List<Light>();
    private MaterialPropertyBlock tintBlock;
    private float homeIllum;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void CaptureItemBrightness(Vector3 homeCenter)
    {
        RestoreItemBrightness();
        if (!matchSceneBrightness && Mathf.Approximately(itemBrightness, 1f)) return;

        foreach (var r in item.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                int prop = m.HasProperty(BaseColorId) ? BaseColorId : (m.HasProperty(ColorId) ? ColorId : 0);
                if (prop == 0) continue;
                tintSlots.Add(new TintSlot { renderer = r, index = i, prop = prop, color = m.GetColor(prop) });
            }
        }

        // 카메라에 붙은 라이트(손전등)는 위에서 따로 처리하므로 제외
        sceneLights.Clear();
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (!l.isActiveAndEnabled || l.intensity <= 0f || l.transform.IsChildOf(cam.transform)) continue;
            sceneLights.Add(l);
        }
        homeIllum = EstimateLight(homeCenter);
    }

    private void UpdateItemBrightness()
    {
        if (tintSlots.Count == 0 || item == null) return;

        float b = Mathf.Lerp(1f, itemBrightness, lightBlend);
        if (matchSceneBrightness)
        {
            // 원래 자리에서 받던 빛 ÷ 지금 받는 빛 (밝아진 만큼만 낮춤)
            float now = EstimateLight(item.TransformPoint(centerLocal));
            b *= Mathf.Clamp(homeIllum / Mathf.Max(0.0001f, now), minItemBrightness, 1f);
        }

        if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
        foreach (var s in tintSlots)
        {
            if (s.renderer == null) continue;
            s.renderer.GetPropertyBlock(tintBlock, s.index);
            var c = s.color;
            tintBlock.SetColor(s.prop, new Color(c.r * b, c.g * b, c.b * b, c.a));
            s.renderer.SetPropertyBlock(tintBlock, s.index);
        }
    }

    private void RestoreItemBrightness()
    {
        foreach (var s in tintSlots)
        {
            if (s.renderer != null) s.renderer.SetPropertyBlock(null, s.index);
        }
        tintSlots.Clear();
        sceneLights.Clear();
    }

    /// <summary>
    /// 한 점이 받는 빛의 대략적인 양 (밝기 비교용).
    /// 햇빛은 거리 상관없이 같고, 가려져 있으면(그늘) 줄어듦. 점/스포트 조명은 거리 제곱에 반비례.
    /// </summary>
    private float EstimateLight(Vector3 p)
    {
        float sum = RenderSettings.ambientIntensity * 0.25f + 0.05f; // 주변광 (0으로 나누기 방지)
        foreach (var l in sceneLights)
        {
            if (l == null || !l.isActiveAndEnabled) continue;
            float lum = l.intensity * l.color.grayscale;
            if (l.type == LightType.Directional)
            {
                Vector3 toLight = -l.transform.forward;
                bool shadowed = l.shadows != LightShadows.None &&
                                Physics.Raycast(p + toLight * 0.02f, toLight, 500f, ~0, QueryTriggerInteraction.Ignore);
                sum += lum * (shadowed ? shadowedSunFactor : 1f);
            }
            else if (l.type == LightType.Point || l.type == LightType.Spot)
            {
                Vector3 d = p - l.transform.position;
                float dist = d.magnitude;
                if (dist > l.range) continue;
                if (l.type == LightType.Spot && Vector3.Angle(l.transform.forward, d) > l.spotAngle * 0.5f) continue;
                float window = 1f - Mathf.Pow(dist / l.range, 4f);
                float att = window * window / Mathf.Max(dist * dist, 0.04f);
                bool shadowed = l.shadows != LightShadows.None && dist > 0.05f &&
                                Physics.Raycast(l.transform.position, d / dist, dist - 0.05f, ~0, QueryTriggerInteraction.Ignore);
                sum += lum * att * (shadowed ? 0.3f : 1f);
            }
        }
        return sum;
    }

    private void RestoreCameraLights()
    {
        for (int i = 0; i < camLights.Count; i++)
        {
            if (camLights[i] != null) camLights[i].intensity = camLightIntensity[i];
        }
        camLights.Clear();
        camLightIntensity.Clear();
        lightBlend = 0f;
    }

    private void Finish()
    {
        state = State.Idle;
        item = null;
        dragging = false;
        IsBusy = false;
        RestoreCameraLights();
        RestoreItemBrightness();
        DestroyEffectNow();
        stage.End(); // 대화창 다시 올리기, 레이어·카메라 원래대로
        var done = onFinished;
        onFinished = null;
        done?.Invoke();
    }

    private Vector3 Anchor()
    {
        Transform c = cam.transform;
        return c.position + c.forward * distanceFromCamera + c.up * verticalOffset;
    }

    /// <summary>현재 회전·크기 기준으로 피벗에서 보이는 중심까지의 월드 오프셋.</summary>
    private Vector3 CenterOffsetWorld() => item.TransformPoint(centerLocal) - item.position;

    // ───────── 강조 이펙트 ─────────

    private void SpawnEffect()
    {
        DestroyEffectNow();
        if (highlightEffectPrefab == null) return;

        effect = Instantiate(highlightEffectPrefab, Anchor() + cam.transform.forward * effectBehindOffset, Quaternion.identity);
        // MyFX 프리팹 기준 크기(약 5m)를 아이템 표시 크기에 맞춤
        effectBaseScale = Vector3.one * (effectSize * effectMul / 5f);
        effect.transform.localScale = effectBaseScale;

        // 불투명도: 각 파티클의 시작 색 알파에 곱함
        foreach (var ps in effect.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.startColor = MultiplyAlpha(main.startColor, effectOpacity);
        }

        // 한 번 재생하고 끝나는 이펙트를 떠 있는 동안 반복 재생
        if (effect.TryGetComponent<FXAutoDestroy>(out var auto))
        {
            auto.destroyWhenFinished = false;
            auto.replayDelay = 0.01f;
            auto.Replay(); // 바뀐 색으로 처음부터 다시
        }

        // 아이템과 같이 검은 배경 위에 보이도록 전용 레이어로
        stage.AddToStage(effect);
    }

    /// <summary>이펙트를 남김없이 즉시 지웁니다 (아이템보다 이펙트가 화면에 오래 남지 않도록).</summary>
    private void DestroyEffectNow()
    {
        if (effect == null) return;
        Destroy(effect);
        effect = null;
    }

    private static ParticleSystem.MinMaxGradient MultiplyAlpha(ParticleSystem.MinMaxGradient g, float a)
    {
        switch (g.mode)
        {
            case ParticleSystemGradientMode.Color:
                return new ParticleSystem.MinMaxGradient(MulA(g.color, a));
            case ParticleSystemGradientMode.TwoColors:
                return new ParticleSystem.MinMaxGradient(MulA(g.colorMin, a), MulA(g.colorMax, a));
            case ParticleSystemGradientMode.Gradient:
            case ParticleSystemGradientMode.RandomColor:
            {
                var r = new ParticleSystem.MinMaxGradient(MulA(g.gradient, a)) { mode = g.mode };
                return r;
            }
            case ParticleSystemGradientMode.TwoGradients:
                return new ParticleSystem.MinMaxGradient(MulA(g.gradientMin, a), MulA(g.gradientMax, a));
        }
        return g;
    }

    private static Color MulA(Color c, float a) { c.a *= a; return c; }

    private static Gradient MulA(Gradient src, float a)
    {
        if (src == null) return null;
        var keys = src.alphaKeys;
        for (int i = 0; i < keys.Length; i++) keys[i].alpha *= a;
        var g = new Gradient { mode = src.mode };
        g.SetKeys(src.colorKeys, keys);
        return g;
    }

    // ───────── 유틸 ─────────

    /// <summary>아이템 본체(이펙트 렌더러 제외)의 가장 긴 변과 중심.</summary>
    private static float MeasureBounds(Transform t, out Vector3 center)
    {
        bool found = false;
        Bounds b = default;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (!found) { b = r.bounds; found = true; }
            else b.Encapsulate(r.bounds);
        }
        center = found ? b.center : t.position;
        if (!found) return 0f;
        Vector3 s = b.size;
        return Mathf.Max(s.x, Mathf.Max(s.y, s.z));
    }

    private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
    private static float EaseInQuad(float t) => t * t;
    private static float EaseInCubic(float t) => t * t * t;

    private static float EaseInOutCubic(float t) =>
        t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.2f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
