using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 타이틀 화면 메뉴: 게임 시작, Load/Gallery/Settings 패널, 게임 종료
/// </summary>
public class TitleMenuController : MonoBehaviour
{
    [Header("씬 설정")]
    [SerializeField] private string firstSceneName = "VN";

    [Header("패널 프리팹")]
    public GameObject loadPanelPrefab;
    public GameObject galleryPanelPrefab;
    public GameObject settingsPanelPrefab;

    [Header("종료 확인 팝업")]
    public GameObject exitPanel;

    private readonly PanelSpawner panelSpawner = new PanelSpawner();

    void Start()
    {
        if (exitPanel != null)
            exitPanel.SetActive(false);
    }

    // Start 버튼
    public void StartGame()
    {
        SceneManager.LoadScene(firstSceneName);
    }

    // Load 버튼
    public void OnLoadButtonClick() => panelSpawner.Open(loadPanelPrefab);

    // Gallery 버튼
    public void OnGalleryButtonClick() => panelSpawner.Open(galleryPanelPrefab);

    // Settings 버튼
    public void OnSettingsButtonClick() => panelSpawner.Open(settingsPanelPrefab);

    // Exit 버튼
    public void OnExitButtonClick()
    {
        if (exitPanel != null)
            exitPanel.SetActive(true);
    }

    // Exit 팝업 - Yes
    public void OnConfirmExitClick()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Exit 팝업 - No
    public void OnCancelExitClick()
    {
        if (exitPanel != null)
            exitPanel.SetActive(false);
    }
}
