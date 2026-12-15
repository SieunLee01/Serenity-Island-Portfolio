using UnityEngine;
using UnityEngine.UI;

public class DGCheckpointPopup : MonoBehaviour
{
    [Header("UI 연결")]
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;
    [SerializeField] private GameObject popupPanel; // 닫을 팝업 패널

    void Start()
    {
        // 팝업 패널을 비워두었을 경우 부모/현재 오브젝트로 자동 지정
        if (popupPanel == null)
        {
            popupPanel = gameObject;
        }

        // YES 버튼 이벤트 등록
        if (yesButton != null)
        {
            yesButton.onClick.RemoveAllListeners();
            yesButton.onClick.AddListener(OnClickYes);
        }

        // NO 버튼 이벤트 등록
        if (noButton != null)
        {
            noButton.onClick.RemoveAllListeners();
            noButton.onClick.AddListener(OnClickNo);
        }
    }

    /// <summary>
    /// YES 버튼 클릭 시 실행
    /// </summary>
    private void OnClickYes()
    {
        // 0. 마지막 날(Day 3)이면 결과창 대신 최종 엔딩으로 (쪽지 4개: 엔딩 2, 미완성: 엔딩 6)
        if (EndingManager.Instance != null && EndingManager.Instance.CheckDGCheckpointEnd())
        {
            GameTimer.StopAndDestroyTimer(); // 엔딩 씬에서 타이머가 계속 돌아 타임오버가 나지 않도록
            if (popupPanel != null) popupPanel.SetActive(false);
            return;
        }

        // 1. 다음 스테이지를 위해 타이머 120초 초기화
        GameTimer timer = FindAnyObjectByType<GameTimer>();
        if (timer != null)
        {
            timer.StartNewTimer();
        }

        // 2. 팝업 닫기
        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }

        // 3. StageManager 트리거 호출
        if (StageManager.Instance != null)
        {
            StageManager.Instance.TriggerStageEndDynamic();
        }
        else
        {
            Debug.LogError("StageManager 인스턴스를 찾을 수 없습니다!");
        }
    }

    /// <summary>
    /// NO 버튼 클릭 시 실행
    /// </summary>
    private void OnClickNo()
    {
        // 1. 일시정지되어 있던 타이머 재개
        GameTimer.ResumeTimer();

        // 2. 팝업 패널 비활성화
        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }

        Debug.Log("[DGCheckpointPopup] No 클릭 -> 팝업 비활성화 및 타이머 재개");
    }
}