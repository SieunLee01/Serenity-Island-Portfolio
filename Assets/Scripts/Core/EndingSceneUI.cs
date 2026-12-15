using UnityEngine;
using UnityEngine.SceneManagement;

public class EndingSceneUI : MonoBehaviour
{
    [Header("씬 이동 설정")]
    [Tooltip("이동할 타이틀 씬의 정확한 이름")]
    [SerializeField] private string titleSceneName = "Title";

    [Header("엔딩 UI 패널들")]
    [SerializeField] private GameObject panelEnding1; // 순수 VN 엔딩
    [SerializeField] private GameObject panelEnding2; // 쪽지 4개 완성 엔딩
    [SerializeField] private GameObject panelEnding3; // 타임오버 엔딩
    [SerializeField] private GameObject panelEnding4; // 호감도 Bad 엔딩
    [SerializeField] private GameObject panelEnding5; // 호감도 Good 엔딩
    [SerializeField] private GameObject panelEnding6; // 쪽지 미완성 엔딩
    [SerializeField] private GameObject panelEnding7; // 영원한 항해 (배 수리 + 쪽지 미완성)
    [SerializeField] private GameObject panelEnding8; // 평화롭지 못한 세레니티 (배 수리 + 쪽지 완성)
    [SerializeField] private GameObject panelEnding9; // 호감도 최대 + 쪽지 완성
    [SerializeField] private GameObject panelEnding10; // 호감도 최대 + 배 수리 도구
    [SerializeField] private GameObject panelEnding11; // 호감도 최대 + 쪽지 완성 + 배 수리 도구

    private GameObject[] Panels => new[]
    {
        panelEnding1, panelEnding2, panelEnding3, panelEnding4, panelEnding5, panelEnding6,
        panelEnding7, panelEnding8, panelEnding9, panelEnding10, panelEnding11
    };

    void Start()
    {
        HideAllPanels();

        if (EndingManager.Instance == null)
        {
            Debug.LogWarning("[EndingSceneUI] EndingManager를 찾을 수 없습니다.");
            return;
        }

        // EndingType 순서: None, Ending1, Ending2, ... → 패널 배열 인덱스는 (값 - 1)
        int index = (int)EndingManager.Instance.CurrentEnding - 1;
        var panels = Panels;
        if (index >= 0 && index < panels.Length && panels[index] != null)
            panels[index].SetActive(true);
        else
            Debug.LogWarning($"[EndingSceneUI] '{EndingManager.Instance.CurrentEnding}' 엔딩 패널이 연결되지 않았습니다.");
    }

    private void HideAllPanels()
    {
        foreach (var p in Panels)
            if (p) p.SetActive(false);
    }

    /// <summary>
    /// [타이틀로 돌아가기] 버튼 (Ending 씬, VN 씬 Exit 팝업에서 사용): 회차 데이터 초기화 후 타이틀로 이동
    /// </summary>
    public void OnClickReturnToTitle()
    {
        GameSession.ResetAll();
        SceneManager.LoadScene(titleSceneName);
    }
}
