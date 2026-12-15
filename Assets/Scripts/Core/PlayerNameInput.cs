using UnityEngine;
using UnityEngine.Video;
using TMPro;

public class PlayerNameInput : MonoBehaviour
{
    [Header("UI 연결")]
    [SerializeField] private TMP_InputField nameInputField; // InputField (TMP)
    [SerializeField] private GameObject nameInputPanel;     // 전체 Name-Panel (검은 배경 포함)
    [SerializeField] private GameObject namePopupBox;       // 양피지 이름 입력 팝업 오브젝트

    [Header("인트로 영상 연결")]
    [SerializeField] private GameObject videoScreen;        // IntroVideoScreen (Raw Image 오브젝트)
    [SerializeField] private VideoPlayer videoPlayer;       // IntroVideoScreen에 붙은 Video Player
    [SerializeField] private bool allowVideoSkip = true;    // 클릭/스페이스바 스킵 허용 여부

    [Header("설정")]
    [SerializeField] private string defaultName = "주인공";   // 미입력 시 기본 이름

    private bool isVideoPlaying = false;

    /// <summary>이번 회차에 플레이어 이름 입력을 마쳤는지 여부</summary>
    public static bool HasPlayerName => PlayerPrefs.GetInt(PlayerPrefsKeys.HasSetPlayerName, 0) == 1;

    private void Start()
    {
        if (!HasPlayerName)
        {
            if (nameInputPanel != null) nameInputPanel.SetActive(true);
            if (namePopupBox != null) namePopupBox.SetActive(false);

            PlayIntroVideo();
        }
        else
        {
            if (nameInputPanel != null) nameInputPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (!isVideoPlaying || !allowVideoSkip) return;

        // 영상이 실제로 재생 중일 때만 스킵 허용
        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
            {
                videoPlayer.Stop();
                OnVideoFinished(videoPlayer);
            }
        }
    }

    private void PlayIntroVideo()
    {
        if (videoPlayer != null && videoPlayer.clip != null)
        {
            isVideoPlaying = true;
            if (videoScreen != null) videoScreen.SetActive(true);

            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.prepareCompleted += OnVideoPrepared;

            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.loopPointReached += OnVideoFinished;

            videoPlayer.errorReceived -= OnVideoError;
            videoPlayer.errorReceived += OnVideoError;

            // 첫 프레임 로딩 후 재생 시작
            videoPlayer.Prepare();
        }
        else
        {
            Debug.LogWarning("[PlayerNameInput] VideoPlayer 또는 VideoClip이 연결되지 않았습니다.");
            ShowNamePopup();
        }
    }

    private void OnVideoPrepared(VideoPlayer vp)
    {
        vp.prepareCompleted -= OnVideoPrepared;
        Debug.Log("[PlayerNameInput] 인트로 영상 준비 완료 -> 재생 시작");
        vp.Play();
    }

    private void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError($"[PlayerNameInput] 영상 재생 오류: {message}");
        OnVideoFinished(vp);
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        if (!isVideoPlaying) return;
        isVideoPlaying = false;

        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.errorReceived -= OnVideoError;
        }

        ShowNamePopup();
    }

    private void ShowNamePopup()
    {
        if (videoScreen != null) videoScreen.SetActive(false);
        if (namePopupBox != null) namePopupBox.SetActive(true);
    }

    /// <summary>
    /// [시작하기] 버튼 OnClick()에 연결
    /// </summary>
    public void OnClickConfirmName()
    {
        string inputName = nameInputField != null ? nameInputField.text.Trim() : "";

        if (string.IsNullOrEmpty(inputName))
        {
            inputName = defaultName;
        }

        PlayerPrefs.SetString(PlayerPrefsKeys.PlayerName, inputName);
        PlayerPrefs.SetInt(PlayerPrefsKeys.HasSetPlayerName, 1);
        PlayerPrefs.Save();

        Debug.Log($"[PlayerNameInput] 최초 이름 저장 완료: '{inputName}'");

        if (nameInputPanel != null)
        {
            nameInputPanel.SetActive(false);
        }

        // 이름 입력 때문에 미뤄 두었던 그날의 대사 시작 (StageManager가 대사 시작을 단독으로 담당)
        if (StageManager.Instance != null)
        {
            StageManager.Instance.StartDayDialogue();
        }
        else
        {
            Debug.LogWarning("[PlayerNameInput] StageManager가 없어 대사를 시작할 수 없습니다. (Title 씬부터 실행했는지 확인)");
        }
    }
}