using UnityEngine;
using UnityEngine.UI; // UI 컴포넌트 사용을 위해 추가
using System.Collections.Generic;
using TMPro;

public class ResultManager : MonoBehaviour
{
    [Header("Character Affection Result")]
    public List<AffectionResultRowUI> characterRows;
    public List<CharacterData> characterDatas;

    [Header("Item Result")]
    public List<ItemSlotUI> itemSlots;

    [Header("UI Settings")]
    public TextMeshProUGUI resultDayText; // 결과창에 Day를 표시할 텍스트

    [Header("Buttons")]
    public Button nextDayButton; // 인스펙터나 프리팹 내부에서 연결할 다음 날 버튼

    // 결과창이 열려 있는 동안 중복 호출 방지.
    // (gameObject.activeSelf로 판단하면 씬에서 결과창을 켜 둔 채 배치했을 때 영영 열리지 않으므로 별도 플래그 사용)
    private bool isShowing = false;

    private void OnDisable()
    {
        isShowing = false;
    }

    public void OpenResultPanel(List<int> results, List<ItemData> earnedItems = null)
    {
        if (isShowing)
        {
            Debug.LogWarning("[ResultManager] 결과창이 이미 열려 있어 중복 호출을 무시합니다.");
            return;
        }
        isShowing = true;

        // 결과창 활성화 될 때 current Day 표시
        if (resultDayText != null && StageManager.Instance != null)
        {
            resultDayText.text = $"DAY {StageManager.Instance.currentDay}";
        }

        // 1. 캐릭터 행 초기화
        foreach (var row in characterRows)
        {
            if (row != null) row.Setup(null, 0);
        }

        // 2. 아이템 슬롯 초기화
        foreach (var slot in itemSlots)
        {
            if (slot != null) slot.Setup(null, 0);
        }

        // 3. 코드로 버튼 클릭 이벤트 안전하게 연결
        if (nextDayButton != null)
        {
            nextDayButton.onClick.RemoveAllListeners(); // 중복 등록 방지
            nextDayButton.onClick.AddListener(() => {
                if (StageManager.Instance != null)
                {
                    StageManager.Instance.GoToVNScene();
                }
            });
        }

        // 4. 패널 활성화
        gameObject.SetActive(true);

        // 5. 실제 데이터 주입
        DisplayResults(results);
        DisplayItems(earnedItems);
    }

    public void DisplayResults(List<int> results)
    {
        Debug.Log("--- 결과창 표시 시작 ---");
        for (int i = 0; i < characterRows.Count; i++)
        {
            if (i < results.Count)
            {
                characterRows[i].Setup(characterDatas[i], results[i]);
            }
        }
    }

    public void DisplayItems(List<ItemData> items)
    {
        Debug.Log("--- 아이템 결과 표시 시작 ---");
        for (int i = 0; i < itemSlots.Count; i++)
        {
            if (items != null && i < items.Count && items[i] != null)
            {
                itemSlots[i].gameObject.SetActive(true);
                itemSlots[i].Setup(items[i], 1);
            }
            else
            {
                itemSlots[i].Setup(null, 0);
            }
        }
    }
}