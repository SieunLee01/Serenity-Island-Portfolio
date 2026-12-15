using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MapManager : MonoBehaviour
{
    public static MapManager Instance;

    [Header("장소 상세 정보 팝업 UI 오브젝트")]
    public GameObject placePopupGroup;
    public Button goButton;

    [Header("팝업 내부 연동 UI 컴포넌트들")]
    public Image popupThumbnailImage;
    public TextMeshProUGUI popupNameText;
    public TextMeshProUGUI popupDescText;

    [Header("경고/알림 연동 UI")]
    public GameObject noticePanel;          // VN 씬용 Notice 1
    public GameObject noticePanel2;         // 동일 씬 중복용 Notice 2

    [Header("사운드 효과")]
    [Tooltip("실제 맵 이동이 실행될 때 재생할 문 열림 효과음 (dooropen)")]
    [SerializeField] private AudioClip doorOpenClip;

    private PlaceData currentSelectedPlace;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        ClosePlacePopup();
        if (noticePanel != null) noticePanel.SetActive(false);
        if (noticePanel2 != null) noticePanel2.SetActive(false);
    }

    // 팝업창 열기
    public void OpenPlacePopup(PlaceData data)
    {
        if (data == null) return;

        currentSelectedPlace = data;
        Debug.Log($"[MapManager] 팝업 열림: {data.placeName} (이동 목표 씬: {data.targetSceneName})");

        if (popupNameText != null) popupNameText.text = data.placeName;
        if (popupDescText != null) popupDescText.text = data.placeDescription;
        if (popupThumbnailImage != null)
        {
            popupThumbnailImage.sprite = data.placeThumbnail;
            popupThumbnailImage.gameObject.SetActive(true);
        }

        if (placePopupGroup != null) placePopupGroup.SetActive(true);
    }

    // 팝업창 닫기
    public void ClosePlacePopup()
    {
        if (placePopupGroup != null) placePopupGroup.SetActive(false);
    }

    // ★ '< 예 >' (GO) 버튼 클릭 시 호출
    public void OnClickGoButton()
    {
        Debug.Log("[MapManager] OnClickGoButton 호출 성공!");

        if (currentSelectedPlace == null || string.IsNullOrEmpty(currentSelectedPlace.targetSceneName))
        {
            Debug.LogWarning("[MapManager] 이동할 장소 데이터나 targetSceneName이 설정되지 않았습니다.");
            return;
        }

        string currentSceneName = SceneManager.GetActiveScene().name;
        Debug.Log($"[MapManager] 현재 씬: '{currentSceneName}' / 목표 씬: '{currentSelectedPlace.targetSceneName}'");

        // 1. [조건 1] 현재 씬이 "VN"인 경우 -> Notice 1 출력
        if (currentSceneName == "VN")
        {
            Debug.Log("[맵 시스템] 현재 VN 씬이므로 이동 불가! Notice 1 창을 켭니다.");
            ClosePlacePopup();

            if (noticePanel != null)
            {
                noticePanel.SetActive(true);
                CancelInvoke(nameof(CloseNoticePanel));
                Invoke(nameof(CloseNoticePanel), 2.0f);
            }
        }
        // 2. [조건 2] 이미 해당 씬에 머무는 경우 -> Notice 2 출력
        else if (currentSceneName == currentSelectedPlace.targetSceneName)
        {
            Debug.Log($"[맵 시스템] 이미 {currentSelectedPlace.placeName} 씬에 있습니다! Notice 2 창을 켭니다.");
            ClosePlacePopup();

            if (noticePanel2 != null)
            {
                noticePanel2.SetActive(true);
                CancelInvoke(nameof(CloseNoticePanel2));
                Invoke(nameof(CloseNoticePanel2), 2.0f);
            }
        }
        // 3. [조건 3] 이동 가능한 경우 -> 문 열림 사운드 재생 + SceneFader를 통한 페이드 씬 이동
        else
        {
            Debug.Log($"[맵 시스템] {currentSelectedPlace.targetSceneName} 씬으로 이동합니다!");

            if (SoundManager.Instance != null && doorOpenClip != null)
            {
                SoundManager.Instance.PlaySFX(doorOpenClip);
            }

            ClosePlacePopup();

            // 타블렛 창 닫기
            GameObject tabletObj = GameObject.Find("TabletController");
            if (tabletObj != null)
            {
                TabletController tablet = tabletObj.GetComponent<TabletController>();
                if (tablet != null && tablet.TPanel != null) tablet.TPanel.SetActive(false);
            }

            if (SceneFader.Instance != null)
            {
                SceneFader.Instance.ChangeScene(currentSelectedPlace.targetSceneName);
            }
            else
            {
                SceneManager.LoadScene(currentSelectedPlace.targetSceneName);
            }
        }
    }

    public void CloseNoticePanel()
    {
        if (noticePanel != null) noticePanel.SetActive(false);
    }

    public void CloseNoticePanel2()
    {
        if (noticePanel2 != null) noticePanel2.SetActive(false);
    }
}