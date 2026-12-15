using UnityEngine;
using UnityEngine.UI;

public class TabletController : MonoBehaviour
{
    public GameObject TPanel;          // Tablet 전체 패널

    [Header("메인 탭 패널")]
    public GameObject MLlPanel;
    public GameObject MapPanel;
    public GameObject MemoPanel;

    [Header("캐릭터 인포 패널")]
    public GameObject saraInfoPanel;
    public GameObject sionInfoPanel;
    public GameObject yuriInfoPanel;
    public GameObject daheeInfoPanel;

    [Header("캐릭터 버튼들 (상태 고정용)")]
    public Button saraButton;
    public Button sionButton;
    public Button yuriButton;
    public Button daheeButton;

    // GameController가 호출할 타블렛 열기 함수
    public void OpenTablet()
    {
        TPanel.SetActive(true);
        OnMLButtonClick();
    }

    // ML 버튼 클릭 시 (MEMBER 탭을 열 때 사라를 기본으로 켬)
    public void OnMLButtonClick()
    {
        OpenMainPanel(MLlPanel);

        // ML 탭이 켜질 때 사라 인포를 켜고, 사라 버튼을 선택(고정) 상태로 켬
        OpenCharacterInfo(saraInfoPanel, saraButton);
    }

    public void OnMapButtonClick()
    {
        OpenMainPanel(MapPanel);
    }

    public void OnMemoButtonClick()
    {
        OpenMainPanel(MemoPanel);
    }

    private void OpenMainPanel(GameObject panelToOpen)
    {
        if (MLlPanel != null) MLlPanel.SetActive(false);
        if (MapPanel != null) MapPanel.SetActive(false);
        if (MemoPanel != null) MemoPanel.SetActive(false);

        if (panelToOpen != null)
        {
            panelToOpen.SetActive(true);
        }
    }

 
    public void OnSaraButtonClick()
    {
        OpenCharacterInfo(saraInfoPanel, saraButton);
    }

    public void OnSionButtonClick()
    {
        OpenCharacterInfo(sionInfoPanel, sionButton);
    }

    public void OnYuriButtonClick()
    {
        OpenCharacterInfo(yuriInfoPanel, yuriButton);
    }

    public void OnDaheeButtonClick()
    {
        OpenCharacterInfo(daheeInfoPanel, daheeButton);
    }

    // --- 패널 전환 및 버튼 이미지 상태 고정 함수 ---
    private void OpenCharacterInfo(GameObject panelToOpen, Button selectedButton)
    {
        // 1. 모든 인포 패널 끄기
        if (saraInfoPanel != null) saraInfoPanel.SetActive(false);
        if (sionInfoPanel != null) sionInfoPanel.SetActive(false);
        if (yuriInfoPanel != null) yuriInfoPanel.SetActive(false);
        if (daheeInfoPanel != null) daheeInfoPanel.SetActive(false);

        // 2. 모든 버튼을 활성화 (interactable = true -> 어두운 실루엣 상태로 복귀)
        if (saraButton != null) saraButton.interactable = true;
        if (sionButton != null) sionButton.interactable = true;
        if (yuriButton != null) yuriButton.interactable = true;
        if (daheeButton != null) daheeButton.interactable = true;

        // 3. 선택한 패널 켜기
        if (panelToOpen != null)
        {
            panelToOpen.SetActive(true);
        }

        // 4.  선택한 버튼만 비활성화
        if (selectedButton != null)
        {
            selectedButton.interactable = false;
        }
    }
}