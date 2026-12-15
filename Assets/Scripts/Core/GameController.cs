using UnityEngine;

public class GameController : MonoBehaviour
{
    public static GameController Instance;

    public GameObject PausePanel;
    public GameObject ExitPanel;

    public GameObject galleryPanelPrefab;
    public GameObject settingsPanelPrefab;

    // 체크포인트 팝업
    public GameObject checkpointPanel;

    private readonly PanelSpawner panelSpawner = new PanelSpawner(); // Gallery/Settings 패널 (한 번에 하나)

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        ExclusiveButtonGroup.Attach(checkpointPanel); // 예/아니오 중 누른 버튼만 선택 이미지로
    }

    public void OnTabletButtonClick()
    {
        GameObject tabletCtrlObj = GameObject.Find("TabletController") as GameObject;
        if (tabletCtrlObj != null)
        {
            TabletController controller = tabletCtrlObj.GetComponent<TabletController>();
            if (controller != null)
            {
                // 타블렛 켬과 동시에 사라 디폴트 화면으로 리셋
                controller.OpenTablet();
            }
        }
    }

    // Pause-Button 클릭 시 팝업 열기
    public void OnPauseButtonClick()
    {
        if (PausePanel != null) PausePanel.SetActive(true);
    }

    // Exit 버튼 클릭 시 ExitPanel 활성화 (Yes 버튼은 EndingSceneUI.OnClickReturnToTitle에 연결됨)
    public void OnExitButtonClick()
    {
        if (ExitPanel != null) ExitPanel.SetActive(true);
    }

    // PausePanel 안의 Gallery 버튼 클릭 시 갤러리 패널 띄우기
    public void OnGalleryButtonClick() => panelSpawner.Open(galleryPanelPrefab);

    // PausePanel 안의 Settings 버튼 클릭 시 세팅 패널 띄우기
    public void OnSettingsButtonClick() => panelSpawner.Open(settingsPanelPrefab);

    public void OpenCheckpointPanel()
    {
        if (checkpointPanel != null)
        {
            checkpointPanel.SetActive(true);
            Debug.Log("[GameController] 체크포인트 팝업 활성화 성공!");
        }
        else
        {
            Debug.LogError("[GameController] checkpointPanel이 비어있습니다! 인스펙터 창에서 팝업 오브젝트를 연결해 주세요.");
        }
    }

    // ★ 체크포인트 팝업의 No 버튼 클릭 시 (스르륵 닫히는 애니메이션 후 대사 진행)
    public void OnCheckpointNoClick()
    {
        PlayPillMotionThen(() =>
        {
            SafeClosePanel(checkpointPanel, () =>
            {
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.OnCheckpointChoiceMade(false); // No 선택 전달
                }
            });
        });
    }

    // ★ 체크포인트 팝업의 Yes 버튼 클릭 시 (시야 흐림 연출 시작 + 팝업 닫힌 후 대사 진행)
    public void OnCheckpointYesClick()
    {
        PlayPillMotionThen(() =>
        {
            if (DizzinessEffect.Instance != null)
            {
                DizzinessEffect.Instance.StartDizziness();
            }

            SafeClosePanel(checkpointPanel, () =>
            {
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.OnCheckpointChoiceMade(true); // Yes 선택 전달
                }
            });
        });
    }

    /// <summary>
    /// 체크포인트 패널에 알약 획득 모션(PillPickupMotion)이 있으면 재생 후 next 실행, 없으면 바로 실행.
    /// 모션 재생 중 중복 클릭은 무시한다.
    /// </summary>
    private void PlayPillMotionThen(System.Action next)
    {
        PillPickupMotion motion = checkpointPanel != null ? checkpointPanel.GetComponent<PillPickupMotion>() : null;
        if (motion == null) { next(); return; }
        if (motion.IsPlaying) return;
        motion.Play(next);
    }

    /// <summary>
    /// UIAnimationManager가 있으면 스르륵 축소 애니메이션 완료 후 끄고, 없으면 즉시 비활성화하는 안전 함수
    /// </summary>
    private void SafeClosePanel(GameObject targetPanel, System.Action onComplete = null)
    {
        if (targetPanel == null)
        {
            onComplete?.Invoke();
            return;
        }

        UIAnimationManager anim = targetPanel.GetComponent<UIAnimationManager>();
        if (anim != null)
        {
            anim.ClosePopup(onComplete); // 애니메이션 완료 콜백으로 닫기 처리
        }
        else
        {
            targetPanel.SetActive(false);
            onComplete?.Invoke();
        }
    }
}