using System.Collections;
using UnityEngine;

/// <summary>
/// 얼굴 메쉬의 블렌드셰이프(모퍼)로 표정을 바꾼다.
/// 호감도 점수에 따라 happy / bad / none 표정을 부드럽게 켰다가, 일정 시간 뒤 원래 얼굴로 되돌린다.
/// AffectionManager가 씬 로드 시 찾아서 선택지 클릭마다 SetExpressionByScore를 호출한다.
/// </summary>
public class CharacterExpressionController : MonoBehaviour
{
    [Header("얼굴 SkinnedMeshRenderer (비우면 자기 자신에서 찾음)")]
    [SerializeField] private SkinnedMeshRenderer faceRenderer;

    [Header("블렌드셰이프 이름 (FBX 모퍼 타깃 이름)")]
    [SerializeField] private string increaseShapeName = "happy";
    [SerializeField] private string decreaseShapeName = "bad";
    [SerializeField] private string noneShapeName = "none";

    [Header("표정 연출 설정")]
    [Tooltip("표정 강도 (0~100)")]
    [Range(0f, 100f)]
    [SerializeField] private float expressionWeight = 100f;

    [Tooltip("표정이 나타나거나 사라질 때 걸리는 시간 (초)")]
    [SerializeField] private float fadeDuration = 0.25f;

    [Tooltip("표정을 최대로 유지하는 시간 (초)")]
    [SerializeField] private float holdDuration = 2.5f;

    private Coroutine expressionCoroutine;

    private void Awake()
    {
        if (faceRenderer == null)
            faceRenderer = GetComponent<SkinnedMeshRenderer>();
        ResetAllExpressions();
    }

    /// <summary>
    /// 점수 부호에 맞는 표정을 재생한다 (+: increase, -: decrease, 0: none)
    /// </summary>
    public void SetExpressionByScore(int score)
    {
        string shapeName = score > 0 ? increaseShapeName : score < 0 ? decreaseShapeName : noneShapeName;
        PlayExpression(shapeName);
    }

    public void PlayExpression(string shapeName)
    {
        if (faceRenderer == null || faceRenderer.sharedMesh == null || !isActiveAndEnabled) return;

        int index = faceRenderer.sharedMesh.GetBlendShapeIndex(shapeName);
        if (index < 0)
        {
            Debug.LogWarning($"[CharacterExpressionController] '{faceRenderer.sharedMesh.name}' 메쉬에 '{shapeName}' 블렌드셰이프가 없습니다.");
            return;
        }

        if (expressionCoroutine != null) StopCoroutine(expressionCoroutine);
        expressionCoroutine = StartCoroutine(ExpressionRoutine(index));
    }

    private IEnumerator ExpressionRoutine(int targetIndex)
    {
        int count = faceRenderer.sharedMesh.blendShapeCount;

        // 1. 현재 표정 -> 목표 표정으로 전환 (다른 표정은 0으로, 목표 표정은 expressionWeight로)
        float[] start = new float[count];
        for (int i = 0; i < count; i++) start[i] = faceRenderer.GetBlendShapeWeight(i);

        yield return Fade(fadeDuration, t =>
        {
            for (int i = 0; i < count; i++)
            {
                float target = i == targetIndex ? expressionWeight : 0f;
                faceRenderer.SetBlendShapeWeight(i, Mathf.Lerp(start[i], target, t));
            }
        });

        // 2. 유지 (선택지 연출 중 timeScale이 바뀌어도 일정하도록 실시간 기준)
        yield return new WaitForSecondsRealtime(holdDuration);

        // 3. 원래 얼굴로 복귀
        yield return Fade(fadeDuration, t =>
            faceRenderer.SetBlendShapeWeight(targetIndex, Mathf.Lerp(expressionWeight, 0f, t)));

        expressionCoroutine = null;
    }

    private static IEnumerator Fade(float duration, System.Action<float> apply)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            apply(elapsed / duration);
            yield return null;
        }
        apply(1f);
    }

    /// <summary>
    /// 모든 표정을 즉시 0으로 되돌린다
    /// </summary>
    public void ResetAllExpressions()
    {
        if (faceRenderer == null || faceRenderer.sharedMesh == null) return;

        for (int i = 0; i < faceRenderer.sharedMesh.blendShapeCount; i++)
            faceRenderer.SetBlendShapeWeight(i, 0f);
    }
}
