using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StageManager : MonoBehaviour
{
    public static StageManager Instance;

    [Header("Scene Name Settings")]
    public string dgRoomSceneName = "DG-Room";
    public string vnSceneName = "VN"; // 다음날 씬 이름 (바뀔수있으니까)

    [Header("Game Progress")] //스테이지 시스템
    public int currentDay = 1; // 현재 몇 일째인지 기록하는 변수 추가 (기본 1일차)

    [Header("Stage Rewards")]
    public List<ItemData> acquiredItems;

    [Header("UI Settings")]
    public TextMeshProUGUI dayText; // 화면에 Day를 표시

    private bool isProcessing = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name.Contains("DG-Room") || scene.name == dgRoomSceneName)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // ★ 이전 씬의 파괴된 UI 참조(Missing Reference) 초기화
        dayText = null;

        // 스테이지 시스템 Day UI 자동 탐색 및 갱신
        FindDayTextAutomatically();
        UpdateDayUI();

        // VN 씬(대사 씬) 진입 시 현재 일차 대사 자동 시작
        if (scene.name == vnSceneName)
        {
            StartCoroutine(AutoStartDayDialogue());
        }
    }

    // 씬 로드 직후 0.3초 뒤(씬 오브젝트 초기화 후)에 그날의 대사를 시작
    private IEnumerator AutoStartDayDialogue()
    {
        yield return new WaitForSeconds(0.3f);

        // 이름을 아직 입력하지 않았다면 PlayerNameInput이 입력 완료 후 StartDayDialogue()를 호출한다
        if (!PlayerNameInput.HasPlayerName) yield break;

        StartDayDialogue();
    }

    /// <summary>
    /// 현재 Day의 VN 대사(Chapter{Day}_Intro)를 시작한다. VN 대사 시작은 이 함수 한 곳에서만 한다.
    /// </summary>
    public void StartDayDialogue()
    {
        string scriptKey = $"Chapter{currentDay}_Intro";

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.StartDialogue(scriptKey);
            Debug.Log($"[StageManager] Day {currentDay} 시작! '{scriptKey}' 대사를 실행합니다.");
        }
        else
        {
            Debug.LogWarning("[StageManager] DialogueManager 인스턴스를 찾지 못해 대사를 시작할 수 없습니다.");
        }
    }

    // 현재 씬에서 Day 표시용 텍스트를 자동으로 찾는 함수
    private void FindDayTextAutomatically()
    {
        dayText = null;

        // 씬 내의 모든 TextMeshProUGUI 컴포넌트를 가져옴 (꺼져있는 오브젝트 포함)
        TextMeshProUGUI[] allTexts = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var t in allTexts)
        {
            // 오브젝트 이름이 정확히 "Day-N"인 텍스트 탐색
            if (t != null && t.gameObject.name == "Day-N")
            {
                dayText = t;

                // 텍스트 오브젝트나 상위 Canvas가 꺼져있다면 활성화
                if (!dayText.gameObject.activeSelf)
                {
                    dayText.gameObject.SetActive(true);
                }

                Debug.Log($"[{SceneManager.GetActiveScene().name}] Day 텍스트 자동 연결 성공: {t.gameObject.name}");
                break;
            }
        }
    }

    public void AddAcquiredItem(ItemData newItem)
    {
        if (newItem != null && !acquiredItems.Contains(newItem))
        {
            acquiredItems.Add(newItem);
        }
    }

    /// <summary>오늘 획득 목록에서 제거 (아이템을 버렸을 때, 결과창에 나오지 않도록)</summary>
    public void RemoveAcquiredItem(ItemData item)
    {
        if (item != null && acquiredItems != null) acquiredItems.Remove(item);
    }

    // 현재 씬에 있는 ResultManager를 찾아 결과를 띄우는 함수
    public void TriggerStageEndDynamic()
    {
        if (isProcessing) return;
        isProcessing = true;

        if (SleepEffect.Instance != null)
        {
            SleepEffect.Instance.PlaySleepEffect(() => ExecuteStageEndDynamic());
        }
        else
        {
            ExecuteStageEndDynamic();
        }
    }

    private void ExecuteStageEndDynamic()
    {
        if (AffectionManager.Instance == null)
        {
            Debug.LogError("AffectionManager 인스턴스를 찾을 수 없습니다!");
            isProcessing = false;
            return;
        }

        ResultManager currentResultManager = FindFirstObjectByType<ResultManager>(FindObjectsInactive.Include);

        if (currentResultManager == null)
        {
            Debug.LogError("현재 씬에서 ResultManager를 찾을 수 없습니다!");
            isProcessing = false;
            return;
        }

        List<int> finalResults = AffectionManager.Instance.GetStageResults(currentResultManager.characterDatas);
        List<ItemData> finalItems = acquiredItems;

        currentResultManager.OpenResultPanel(finalResults, finalItems);
        AffectionManager.Instance.ResetStageChanges();

        // 결과창이 뜨는 시점에 자동 저장 (이어하기는 다음 날부터)
        SaveSystem.SaveAtResult();

        isProcessing = false;
    }

    // 다음날(VN 씬)로 넘어가기
    public void GoToVNScene()
    {
        currentDay++;
        Debug.Log($"[StageManager] 다음 날로 이동합니다. 현재 Day: {currentDay}");
        acquiredItems.Clear();

        SceneManager.LoadScene(vnSceneName);
    }

    // UI 업데이트 함수
    public void UpdateDayUI()
    {
        // 텍스트 연결이 비어있거나 Missing Reference라면 재검색
        if (dayText == null)
        {
            FindDayTextAutomatically();
        }

        if (dayText != null)
        {
            dayText.text = $"DAY {currentDay}"; // "DAY 2", "DAY 3" 등으로 표시
        }
        else
        {
            Debug.LogWarning($"[{SceneManager.GetActiveScene().name}] 현재 씬에서 Day-N 텍스트를 찾지 못했습니다.");
        }
    }

    public void ResetStageData()
    {
        currentDay = 1; // 1일차로 리셋
        isProcessing = false;

        if (acquiredItems != null)
        {
            acquiredItems.Clear(); // 수집 아이템 목록 초기화
        }

        Debug.Log("[StageManager] Stage Data가 성공적으로 Day 1로 리셋되었습니다.");
    }
}
