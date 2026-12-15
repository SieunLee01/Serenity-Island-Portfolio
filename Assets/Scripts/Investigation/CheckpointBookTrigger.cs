using UnityEngine;

public class CheckpointBookTrigger : MonoBehaviour
{
    [Header("UI to Open on Click")]
    public GameObject checkpointPanel; // DG-Room 씬에 있는 체크포인트 패널을 인스펙터에서 연결해주세요!

    void Awake()
    {
        // 눌러야 하는 곳이 잘 보이도록 은은하게 빛나는 외곽선 (직접 붙여 두었으면 그 설정 사용)
        if (GetComponentInChildren<CheckpointOutline>(true) == null && GetComponentInParent<CheckpointOutline>(true) == null)
            gameObject.AddComponent<CheckpointOutline>().autoAdded = true;
    }

    void Update()
    {
        // 마우스 좌클릭 시
        if (Input.GetMouseButtonDown(0))
        {
            // UI를 클릭한 경우는 무시 (버튼이나 패널 클릭했을 때 책이 눌리는 것 방지)
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                // 클릭된 오브젝트가 자신(책)이거나 책의 자식 오브젝트인 경우
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                {
                    Debug.Log("레이캐스트로 Book 클릭 감지 성공!");

                    // 1. 팝업이 떠 있는 동안 타이머 일시정지
                    GameTimer.PauseTimer();

                    // 2. 체크포인트 팝업 활성화
                    if (checkpointPanel != null)
                    {
                        checkpointPanel.SetActive(true);

                        // 마우스 커서 보이게 처리
                        Cursor.lockState = CursorLockMode.None;
                        Cursor.visible = true;
                    }
                    else
                    {
                        Debug.LogWarning("StageClear에 CheckpointPanel이 연결되어 있지 않습니다!");
                    }
                }
            }
        }
    }
}