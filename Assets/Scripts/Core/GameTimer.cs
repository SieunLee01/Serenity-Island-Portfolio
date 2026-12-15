using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameTimer : MonoBehaviour
{
    private static GameTimer instance;

    [Header("Timer Settings")]
    [SerializeField] private float totalTime = 120f; // 2분 (120초)
    [SerializeField] private float currentTime;
    [SerializeField] private bool isTimerRunning = false;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI timerText;
    [Tooltip("타이머 UI 묶음 패널 (비워두면 Text 및 부모 아이콘을 자동으로 켜고 끕니다)")]
    [SerializeField] private GameObject timerUIRoot;

    [Header("Timeover Effect")]
    [Tooltip("타이머 종료 시 프레임 연출 스크립트")]
    [SerializeField] private TimeoverSequence timeoverSequence;
    [Tooltip("프레임 연출이 시작된 후 씬 전환까지 대기할 시간 (초)")]
    [SerializeField] private float endingDelay = 1.5f;

    [Header("Vignette Warning Effect")]
    [Tooltip("20초 남았을 때 두근거리는 비네트 연출 스크립트")]
    [SerializeField] private VignettePulseController vignetteController;
    [Tooltip("경고 비네트 효과가 시작될 남은 시간 (초)")]
    [SerializeField] private float warningTime = 20f; // 기본값 20초 설정
    [Tooltip("경고 시작 시 반복 재생할 심장박동 효과음 (heart-beat)")]
    [SerializeField] private AudioClip heartBeatClip;

    private bool isGameOverTriggered = false;
    private bool isVignetteTriggered = false;
    private string previousSceneName = ""; // 이전 씬 이름을 저장

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);

            if (timerText == null)
            {
                timerText = GetComponentInChildren<TextMeshProUGUI>(true);
            }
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

    void Start()
    {
        // 에디터에서 DG-Room으로 바로 Play 했을 때의 처리
        if (SceneManager.GetActiveScene().name == "DG-Room" && !isTimerRunning)
        {
            StartNewTimer();
        }

        if (timerText != null)
            UpdateTimerUI(currentTime);
    }

    void Update()
    {
        if (!isTimerRunning || isGameOverTriggered) return;

        if (currentTime > 0)
        {
            currentTime -= Time.deltaTime;
            if (currentTime < 0) currentTime = 0;

            UpdateTimerUI(currentTime);

            // warningTime(20초) 이하일 때 붉은 비네트 + 심장박동 사운드 동시 발동
            if (currentTime <= warningTime && !isVignetteTriggered)
            {
                isVignetteTriggered = true;
                if (vignetteController != null)
                {
                    vignetteController.StartWarningPulse();
                }

                StartHeartBeat();
            }

            if (currentTime <= 0)
            {
                TriggerGameOver();
            }
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 1. DG-Room 씬에 진입한 경우
        if (scene.name == "DG-Room")
        {
            FindTimerText();
            SetUIVisibility(true);

            // 핵심: '이전 씬이 VN 씬이었거나' 혹은 '게임 최초 실행(previousSceneName이 비어있을 때)'만 리셋
            if (previousSceneName == "VN" || string.IsNullOrEmpty(previousSceneName))
            {
                StartNewTimer();
                Debug.Log("[GameTimer] VN -> DG-Room 진입: 타이머를 새로 시작합니다 (120초 리셋).");
            }
            else
            {
                // 다른 DG 서브 씬에서 DG-Room으로 복귀한 경우: 리셋 없이 남은 시간 유지 및 재개
                isTimerRunning = true;
                UpdateTimerUI(currentTime);
                Debug.Log($"[GameTimer] DG 서브 씬({previousSceneName}) -> DG-Room 복귀: 기존 타이머 유지 (남은 시간: {currentTime:F1}초)");
            }
        }
        // 2. VN 씬에 진입한 경우 -> 타이머 정지, 심장박동 정지 및 UI 숨기기
        else if (scene.name == "VN")
        {
            isTimerRunning = false;
            StopHeartBeat();
            SetUIVisibility(false);
            Debug.Log("[GameTimer] VN 씬 진입: 타이머 일시정지 및 UI 비활성화");
        }

        // 현재 씬 이름을 기록하여 다음 씬 이동 시 이전 씬으로 참조
        previousSceneName = scene.name;
    }

    private void SetUIVisibility(bool isVisible)
    {
        if (timerUIRoot != null)
        {
            timerUIRoot.SetActive(isVisible);
            return;
        }

        if (timerText == null) FindTimerText();

        if (timerText != null)
        {
            if (timerText.transform.parent != null && timerText.transform.parent.gameObject != this.gameObject)
            {
                timerText.transform.parent.gameObject.SetActive(isVisible);
            }
            else
            {
                timerText.gameObject.SetActive(isVisible);
            }
        }
    }

    private void FindTimerText()
    {
        if (timerText == null)
        {
            timerText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (timerText == null)
        {
            TextMeshProUGUI[] allTexts = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in allTexts)
            {
                if (t.gameObject.name.Contains("Timer") || t.gameObject.name.Contains("timer"))
                {
                    timerText = t;
                    break;
                }
            }
        }
    }

    public void StartNewTimer()
    {
        currentTime = totalTime;
        isTimerRunning = true;
        isGameOverTriggered = false;
        isVignetteTriggered = false; // 비네트 상태 리셋

        StopHeartBeat(); // 이전 심장박동 정지

        if (vignetteController != null)
        {
            vignetteController.StopPulse(); // 비네트 색상/짙기 복구
        }

        SetUIVisibility(true);

        if (timerText != null)
            UpdateTimerUI(currentTime);
    }

    void UpdateTimerUI(float timeInSeconds)
    {
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(timeInSeconds / 60);
            int seconds = Mathf.FloorToInt(timeInSeconds % 60);
            string newTimeString = string.Format("{0:00}:{1:00}", minutes, seconds);

            if (timerText.text != newTimeString)
            {
                timerText.text = newTimeString;
            }
        }
        else
        {
            timerText = GetComponentInChildren<TextMeshProUGUI>(true);
        }
    }

    void TriggerGameOver()
    {
        if (isGameOverTriggered) return;

        isGameOverTriggered = true;
        isTimerRunning = false;
        StopHeartBeat(); // 타임오버 시 심장박동 정지

        Debug.Log("[GameTimer] 2분 제한시간 종료! 타임오버 연출 후 엔딩으로 전환합니다.");

        // 1. 타임오버 프레임 연출 (꺼져 있는 TimeoverSequence도 탐색)
        if (timeoverSequence == null)
        {
            timeoverSequence = FindFirstObjectByType<TimeoverSequence>(FindObjectsInactive.Include);
        }
        if (timeoverSequence != null)
        {
            timeoverSequence.gameObject.SetActive(true);
            timeoverSequence.StartTimeoverSequence();
        }

        // 2. 엔딩 지정과 씬 전환은 EndingManager가 담당 (연출 시간 동안 엔딩 씬을 미리 로딩)
        if (EndingManager.Instance != null)
        {
            EndingManager.Instance.TriggerTimeOverEnding(endingDelay);
        }
        else
        {
            // 에디터에서 DG 씬을 바로 실행해 EndingManager(Title 씬 소속)가 없는 경우
            Debug.LogWarning("[GameTimer] EndingManager가 없어 엔딩 씬으로 이동할 수 없습니다. Title 씬부터 실행하세요.");
        }
    }

    private void StartHeartBeat()
    {
        if (SoundManager.Instance != null && heartBeatClip != null)
        {
            SoundManager.Instance.PlayLoopSFX(heartBeatClip);
        }
    }

    private void StopHeartBeat()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopLoopSFX();
        }
    }

    public static void StopAndDestroyTimer()
    {
        if (instance != null)
        {
            instance.StopHeartBeat();
            Destroy(instance.gameObject);
            instance = null;
        }
    }

    public static void PauseTimer()
    {
        if (instance != null)
        {
            instance.isTimerRunning = false;
            instance.StopHeartBeat();
        }
    }

    public static void ResumeTimer()
    {
        if (instance != null)
        {
            instance.isTimerRunning = true;
            instance.SetUIVisibility(true);

            // 이미 20초 경고 구간 진입 상태였다면 심장박동도 다시 재생
            if (instance.isVignetteTriggered && instance.currentTime > 0f)
            {
                instance.StartHeartBeat();
            }
        }
    }
}