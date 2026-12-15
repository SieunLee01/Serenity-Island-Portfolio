using UnityEngine;
using UnityEngine.UI;

public class DGTutorialManager : MonoBehaviour
{
    [Header("UI 연결")]
    public GameObject tutorialPanel;   // 튜토리얼 패널
    public Button startButton;        // '시작' 버튼

    [Header("테스트용")]
    public bool resetTutorialForTesting = false;

    private const string TUTORIAL_KEY = PlayerPrefsKeys.HasSeenDGTutorial;

    void Awake()
    {
        if (resetTutorialForTesting)
        {
            PlayerPrefs.DeleteKey(TUTORIAL_KEY);
        }
    }

    void Start()
    {
        bool hasSeen = PlayerPrefs.GetInt(TUTORIAL_KEY, 0) == 1;

        if (!hasSeen)
        {
            if (tutorialPanel != null) tutorialPanel.SetActive(true);

            // 진입 시 타이머 세우기
            GameTimer.PauseTimer();

            if (startButton != null)
            {
                startButton.onClick.RemoveAllListeners();
                startButton.onClick.AddListener(OnStartButtonClicked);
            }
        }
        else
        {
            if (tutorialPanel != null) tutorialPanel.SetActive(false);
            // 이미 확인한 유저면 즉시 재개
            GameTimer.ResumeTimer();
        }
    }

    public void OnStartButtonClicked()
    {
        PlayerPrefs.SetInt(TUTORIAL_KEY, 1);
        PlayerPrefs.Save();

        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }

        // ★ 버튼 클릭 시 타이머 재개
        GameTimer.ResumeTimer();
    }
}