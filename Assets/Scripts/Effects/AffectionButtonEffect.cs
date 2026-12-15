using System.Collections;
using UnityEngine;

/// <summary>
/// 선택지 결과(호감도 변화량)에 따라 캐릭터 표정 애니메이션과 파티클을 재생한다.
/// AffectionManager가 씬 로드 시 찾아서 선택지 클릭마다 PlayByScore를 호출한다.
/// 주의: 선택지 패널은 클릭 직후 꺼지므로, 코루틴이 끊기지 않도록 항상 켜져 있는 오브젝트(VN 씬의 Effects)에 붙인다.
/// </summary>
public class AffectionButtonEffect : MonoBehaviour
{
    [Header("호감도 파티클 이펙트")]
    [Tooltip("호감도 상승 시 재생할 파티클 (하트, 반짝임 등)")]
    [SerializeField] private ParticleSystem increaseParticle;

    [Tooltip("호감도 하락 시 재생할 파티클 (어두운 이펙트, 깨진 하트 등)")]
    [SerializeField] private ParticleSystem decreaseParticle;

    [Header("캐릭터 애니메이션 연결")]
    [Tooltip("애니메이션을 재생할 캐릭터의 Animator")]
    [SerializeField] private Animator characterAnimator;

    [Tooltip("호감도 상승 시 실행할 Animator Trigger 이름")]
    [SerializeField] private string increaseTriggerName = "Happy";

    [Tooltip("호감도 하락 시 실행할 Animator Trigger 이름")]
    [SerializeField] private string decreaseTriggerName = "Bad";

    [Tooltip("호감도 변화가 없을 때 실행할 Animator Trigger 이름")]
    [SerializeField] private string noneTriggerName = "None";

    [Header("재생 시간 설정")]
    [Tooltip("파티클이 연출될 총 시간 (초)")]
    [SerializeField] private float displayDuration = 2.0f;

    private Coroutine particleCoroutine;

    private void Awake()
    {
        if (increaseParticle != null) increaseParticle.gameObject.SetActive(false);
        if (decreaseParticle != null) decreaseParticle.gameObject.SetActive(false);
    }

    // 점수 부호에 따라 상승/하락/변화 없음 연출을 고른다
    public void PlayByScore(int score)
    {
        if (score > 0) PlayIncreaseEffect();
        else if (score < 0) PlayDecreaseEffect();
        else PlayNoneEffect();
    }

    public void PlayIncreaseEffect()
    {
        PlayEffect(increaseParticle);
        TriggerCharacterAnimation(increaseTriggerName);
    }

    public void PlayDecreaseEffect()
    {
        PlayEffect(decreaseParticle);
        TriggerCharacterAnimation(decreaseTriggerName);
    }

    public void PlayNoneEffect()
    {
        TriggerCharacterAnimation(noneTriggerName);
    }

    private void TriggerCharacterAnimation(string targetTrigger)
    {
        if (characterAnimator == null || string.IsNullOrEmpty(targetTrigger)) return;

        if (!string.IsNullOrEmpty(increaseTriggerName))
            characterAnimator.ResetTrigger(increaseTriggerName);
        if (!string.IsNullOrEmpty(decreaseTriggerName))
            characterAnimator.ResetTrigger(decreaseTriggerName);
        if (!string.IsNullOrEmpty(noneTriggerName))
            characterAnimator.ResetTrigger(noneTriggerName);

        characterAnimator.SetTrigger(targetTrigger);
    }

    private void PlayEffect(ParticleSystem targetParticle)
    {
        if (targetParticle == null) return;

        if (particleCoroutine != null)
        {
            StopCoroutine(particleCoroutine);
        }

        particleCoroutine = StartCoroutine(CoPlayParticle(targetParticle));
    }

    private IEnumerator CoPlayParticle(ParticleSystem targetParticle)
    {
        // 1. 다른 파티클 끄기
        if (increaseParticle != null && increaseParticle != targetParticle)
            increaseParticle.gameObject.SetActive(false);
        if (decreaseParticle != null && decreaseParticle != targetParticle)
            decreaseParticle.gameObject.SetActive(false);

        // 2. 파티클 활성화 및 초기화 후 재생
        targetParticle.gameObject.SetActive(true);
        targetParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        targetParticle.Play(true);

        // 3. 정확히 설정한 시간(2초) 동안 대기
        yield return new WaitForSecondsRealtime(displayDuration);

        // 4. 2초 정각에 즉시 모든 입자 소멸 및 비활성화 (잔상 제거)
        targetParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        targetParticle.gameObject.SetActive(false);
        particleCoroutine = null;
    }
}