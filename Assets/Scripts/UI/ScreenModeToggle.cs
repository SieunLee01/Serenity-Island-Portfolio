using UnityEngine;
using UnityEngine.UI;

public class ScreenModeToggle : MonoBehaviour
{
    [Header("UI 연동")]
    public Toggle fullScreenToggle; // 전체화면 토글
    public Toggle windowedToggle;   // 창모드 토글

    [Header("해상도 설정")]
    [Tooltip("체크 시 모니터 원본 해상도를 자동 감지하여 전체화면을 설정합니다. (색상 왜곡 방지)")]
    public bool useNativeResolutionForFullScreen = true;

    public int fullWidth = 1920;
    public int fullHeight = 1080;
    public int windowedWidth = 1280;
    public int windowedHeight = 720;

    void Start()
    {
        bool isFull = Screen.fullScreen;

        // 1. 이벤트 리스너 비우기 (중복 등록 방지)
        if (fullScreenToggle != null) fullScreenToggle.onValueChanged.RemoveAllListeners();
        if (windowedToggle != null) windowedToggle.onValueChanged.RemoveAllListeners();

        // 2. 이벤트를 발생시키지 않고 초기 체크 상태 설정
        if (fullScreenToggle != null) fullScreenToggle.SetIsOnWithoutNotify(isFull);
        if (windowedToggle != null) windowedToggle.SetIsOnWithoutNotify(!isFull);

        // 3. 이벤트 등록
        if (fullScreenToggle != null) fullScreenToggle.onValueChanged.AddListener(OnFullScreenChanged);
        if (windowedToggle != null) windowedToggle.onValueChanged.AddListener(OnWindowedChanged);
    }

    /// <summary>
    /// 두 토글이 항상 하나만 켜져 있게 맞춤.
    /// (전에는 전체화면을 켜도 창모드 토글이 켜진 채 남아서, 창모드를 누르면 '꺼짐'으로 바뀌어
    ///  아무 일도 일어나지 않았음 → 창모드로 돌아가지 않는 버그)
    /// </summary>
    private void SyncToggles(bool full)
    {
        if (fullScreenToggle != null) fullScreenToggle.SetIsOnWithoutNotify(full);
        if (windowedToggle != null) windowedToggle.SetIsOnWithoutNotify(!full);
    }

    // 켜진 토글을 다시 눌러 둘 다 꺼진 경우에만 현재 화면 모드대로 되돌림.
    // (ToggleGroup이 다른 토글을 켜는 중에 이쪽을 끄는 경우는 건드리지 않음)
    private void KeepOneOn()
    {
        bool anyOn = (fullScreenToggle != null && fullScreenToggle.isOn) || (windowedToggle != null && windowedToggle.isOn);
        if (!anyOn) SyncToggles(Screen.fullScreenMode != FullScreenMode.Windowed);
    }

    public void OnFullScreenChanged(bool isOn)
    {
        // 이미 켜진 토글을 다시 눌러 끄려는 경우: 끄지 않고 그대로 둠
        if (!isOn) { KeepOneOn(); return; }
        SyncToggles(true);
        {
            int targetWidth = fullWidth;
            int targetHeight = fullHeight;

            // 모니터 실제 해상도를 읽어와 윈도우 그래픽 스케일링으로 인한 색상 변형 방지
            if (useNativeResolutionForFullScreen)
            {
                Resolution currentRes = Screen.currentResolution;
                if (currentRes.width > 0 && currentRes.height > 0)
                {
                    targetWidth = currentRes.width;
                    targetHeight = currentRes.height;
                }
            }

            Screen.SetResolution(targetWidth, targetHeight, FullScreenMode.FullScreenWindow);
            Debug.Log($"[Screen] 전체화면 모드 전환 ({targetWidth}x{targetHeight})");
        }
    }

    public void OnWindowedChanged(bool isOn)
    {
        if (!isOn) { KeepOneOn(); return; }
        SyncToggles(false);
        {
            Screen.SetResolution(windowedWidth, windowedHeight, FullScreenMode.Windowed);
            Debug.Log($"[Screen] 창모드 전환 ({windowedWidth}x{windowedHeight})");
        }
    }
}