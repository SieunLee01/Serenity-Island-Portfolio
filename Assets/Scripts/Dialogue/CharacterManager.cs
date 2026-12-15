using System.Collections;
using UnityEngine;

public class CharacterManager : MonoBehaviour
{
    public static CharacterManager Instance;

    [Header("3D 캐릭터 모델링")]
    public GameObject saraObject;
    public GameObject daheeObject;

    [Header("위치 및 각도 마커 (Transform)")]
    public Transform centerPos; // 중앙 마커
    public Transform leftPos;   // 왼쪽 마커 (다희 위치)
    public Transform rightPos;  // 오른쪽 마커 (사라 위치)

    [Header("연출 옵션")]
    public float moveDuration = 0.4f; // 이동 및 회전 소요 시간
    public float fadeDuration = 0.3f; // ★ 딤처리 페이드(밝아짐/어두워짐) 전환 시간
    public Color normalColor = Color.white; // 말하는 캐릭터 (기본 밝기)
    public Color dimmedColor = new Color(0.35f, 0.35f, 0.35f, 1f); // 듣는 캐릭터 (어두운 딤처리 색상)

    private Renderer[] saraRenderers;
    private Renderer[] daheeRenderers;

    private Coroutine saraMoveCoroutine;
    private Coroutine saraFadeCoroutine;
    private Coroutine daheeFadeCoroutine;

    private bool isDaheePresent = false; // 현재 다희가 씬에 등장해 있는지 여부

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (saraObject != null) saraRenderers = saraObject.GetComponentsInChildren<Renderer>();
        if (daheeObject != null) daheeRenderers = daheeObject.GetComponentsInChildren<Renderer>();
    }

    private void Start()
    {
        ResetToDefaultState();
    }

    // 기본 초기화: 사라는 중앙, 다희는 비활성화
    public void ResetToDefaultState()
    {
        isDaheePresent = false;

        if (saraObject != null && centerPos != null)
        {
            saraObject.transform.position = centerPos.position;
            saraObject.transform.rotation = centerPos.rotation;
            SetRenderersColorInstant(saraRenderers, normalColor);
        }

        if (daheeObject != null)
        {
            daheeObject.SetActive(false);
        }
    }

    // DialogueManager에서 대사 갱신 시 호출하는 연출 함수
    public void OnLineDisplayed(string speakerName)
    {
        // 1. "다희퇴장" 키워드 처리
        if (speakerName.Equals("다희퇴장") || speakerName.Equals("{HIDE_DAHEE}"))
        {
            HideDaheeAndResetSara();
            return;
        }

        // 2. 화자가 "다희"이고 아직 씬에 없는 경우 ➔ 등장
        if (speakerName.Equals("다희") && !isDaheePresent)
        {
            ShowDaheeEntrance();
        }

        // 3. 다희가 나와있을 때 부드러운 딤처리(Fade) 적용
        if (isDaheePresent)
        {
            if (speakerName.Equals("다희"))
            {
                // 다희 밝게, 사라 어둡게
                FadeCharacterColor(ref daheeFadeCoroutine, daheeRenderers, normalColor);
                FadeCharacterColor(ref saraFadeCoroutine, saraRenderers, dimmedColor);
            }
            else if (speakerName.Equals("사라"))
            {
                // 사라 밝게, 다희 어둡게
                FadeCharacterColor(ref saraFadeCoroutine, saraRenderers, normalColor);
                FadeCharacterColor(ref daheeFadeCoroutine, daheeRenderers, dimmedColor);
            }
            else
            {
                // 둘 다 밝게 (나레이션 / 플레이어 대사)
                FadeCharacterColor(ref saraFadeCoroutine, saraRenderers, normalColor);
                FadeCharacterColor(ref daheeFadeCoroutine, daheeRenderers, normalColor);
            }
        }
        else
        {
            // 사라 혼자 있을 때는 항상 밝게
            FadeCharacterColor(ref saraFadeCoroutine, saraRenderers, normalColor);
        }
    }

    /// <summary>
    /// 다희 등장: 사라 ➔ 오른쪽 이동 및 각도, 다희 ➔ 왼쪽 등장
    /// </summary>
    public void ShowDaheeEntrance()
    {
        isDaheePresent = true;

        if (saraObject != null && rightPos != null)
        {
            if (saraMoveCoroutine != null) StopCoroutine(saraMoveCoroutine);
            saraMoveCoroutine = StartCoroutine(CoMoveTransform(saraObject.transform, rightPos));
        }

        if (daheeObject != null && leftPos != null)
        {
            daheeObject.transform.position = leftPos.position;
            daheeObject.transform.rotation = leftPos.rotation;
            // 등장 직후 초기 색상을 dimmedColor로 맞추고 활성화
            SetRenderersColorInstant(daheeRenderers, dimmedColor);
            daheeObject.SetActive(true);
        }
    }

    /// <summary>
    /// 다희 퇴장: 다희 끄기 및 사라 중앙 복귀
    /// </summary>
    public void HideDaheeAndResetSara()
    {
        if (!isDaheePresent) return;
        isDaheePresent = false;

        if (daheeObject != null)
        {
            daheeObject.SetActive(false);
        }

        if (saraObject != null && centerPos != null)
        {
            FadeCharacterColor(ref saraFadeCoroutine, saraRenderers, normalColor);
            if (saraMoveCoroutine != null) StopCoroutine(saraMoveCoroutine);
            saraMoveCoroutine = StartCoroutine(CoMoveTransform(saraObject.transform, centerPos));
        }
    }

    // 위치 & 회전 부드러운 이동 코루틴
    private IEnumerator CoMoveTransform(Transform target, Transform destinationMarker)
    {
        Vector3 startPos = target.position;
        Quaternion startRot = target.rotation;
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / moveDuration);

            target.position = Vector3.Lerp(startPos, destinationMarker.position, t);
            target.rotation = Quaternion.Lerp(startRot, destinationMarker.rotation, t);
            yield return null;
        }

        target.position = destinationMarker.position;
        target.rotation = destinationMarker.rotation;
    }

    // ★ 색상 페이드(밝아짐/어두워짐) 시작 함수
    private void FadeCharacterColor(ref Coroutine fadeCoroutine, Renderer[] renderers, Color targetColor)
    {
        if (renderers == null || renderers.Length == 0) return;

        // 기존 페이드 코루틴이 진행 중이라면 멈추고 현 상태부터 보간 시작
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        fadeCoroutine = StartCoroutine(CoFadeRenderersColor(renderers, targetColor));
    }

    // ★ 색상 보간 코루틴 (Mathf.SmoothStep + Color.Lerp)
    private IEnumerator CoFadeRenderersColor(Renderer[] renderers, Color targetColor)
    {
        if (renderers == null || renderers.Length == 0) yield break;

        // 현재 렌더러들의 출발 색상들 저장
        Color[] startColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].material != null)
            {
                if (renderers[i].material.HasProperty("_BaseColor"))
                    startColors[i] = renderers[i].material.GetColor("_BaseColor");
                else if (renderers[i].material.HasProperty("_Color"))
                    startColors[i] = renderers[i].material.GetColor("_Color");
                else
                    startColors[i] = normalColor;
            }
        }

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / fadeDuration);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || renderers[i].material == null) continue;

                Color currentColor = Color.Lerp(startColors[i], targetColor, t);

                if (renderers[i].material.HasProperty("_BaseColor"))
                {
                    renderers[i].material.SetColor("_BaseColor", currentColor);
                }
                else if (renderers[i].material.HasProperty("_Color"))
                {
                    renderers[i].material.SetColor("_Color", currentColor);
                }
            }

            yield return null;
        }

        // 연출 완료 후 목표 색상 정착
        SetRenderersColorInstant(renderers, targetColor);
    }

    // 즉시 색상 적용 헬퍼
    private void SetRenderersColorInstant(Renderer[] renderers, Color color)
    {
        if (renderers == null) return;

        foreach (Renderer rend in renderers)
        {
            if (rend == null || rend.material == null) continue;

            if (rend.material.HasProperty("_BaseColor"))
            {
                rend.material.SetColor("_BaseColor", color);
            }
            else if (rend.material.HasProperty("_Color"))
            {
                rend.material.SetColor("_Color", color);
            }
        }
    }
}