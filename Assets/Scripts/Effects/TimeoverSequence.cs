using System.Collections;
using UnityEngine;

public class TimeoverSequence : MonoBehaviour
{
    [Header("UI 오브젝트")]
    [Tooltip("Timeover-Panel 오브젝트")]
    [SerializeField] private GameObject timeoverPanel;

    [Tooltip("순차적으로 켤 이미지들 (Frame-1 ~ Frame-4)")]
    [SerializeField] private GameObject[] frames;

    [Header("연출 설정")]
    [Tooltip("다음 프레임이 켜질 때까지의 간격(초)")]
    [SerializeField] private float frameInterval = 0.3f;

    [Tooltip("체크 시 이전 프레임을 켜둔 채 겹쳐가고, 해제 시 이전 프레임은 끕니다.")]
    [SerializeField] private bool keepPreviousFrames = true;

    private void Awake()
    {
        // 시작할 때 패널과 모든 프레임 비활성화
        InitState();
    }

    public void InitState()
    {
        if (frames != null)
        {
            foreach (var frame in frames)
            {
                if (frame != null) frame.SetActive(false);
            }
        }

        if (timeoverPanel != null)
        {
            timeoverPanel.SetActive(false);
        }
    }

    // 타이머가 끝났을 때 외부(GameTimer 등)에서 호출할 함수
    public void StartTimeoverSequence()
    {
        StartCoroutine(CoPlaySequence());
    }

    private IEnumerator CoPlaySequence()
    {
        // 1. Timeover-Panel 활성화
        if (timeoverPanel != null)
        {
            timeoverPanel.SetActive(true);
        }

        // 2. Frame-1부터 Frame-4까지 순차적으로 활성화
        for (int i = 0; i < frames.Length; i++)
        {
            // 이전 프레임을 꺼야 하는 설정인 경우
            if (!keepPreviousFrames && i > 0 && frames[i - 1] != null)
            {
                frames[i - 1].SetActive(false);
            }

            if (frames[i] != null)
            {
                frames[i].SetActive(true);
            }

            // 일시정지(timeScale = 0) 상태에서도 동작하는 대기 함수
            yield return new WaitForSecondsRealtime(frameInterval);
        }
    }
}