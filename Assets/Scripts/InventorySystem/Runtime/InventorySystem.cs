using UnityEngine;
using System.Collections.Generic;

public class InventorySystem : MonoBehaviour
{
    public static InventorySystem Instance;

    // 수집된 아이템들이 담기는 실제 리스트
    public List<ItemData> acquiredItems = new List<ItemData>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 씬이 바뀌어도 인벤토리 데이터 유지
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // 맵에서 아이템을 획득했을 때 호출되어 리스트에 아이템을 집어넣는 함수
    public void AddItemData(ItemData item)
    {
        if (item == null) return;

        acquiredItems.Add(item);
        Debug.Log($"[가방 시스템] {item.itemName} 획득 성공! 현재 총 아이템 수: {acquiredItems.Count}개");

        if (StageManager.Instance != null)
        {
            StageManager.Instance.AddAcquiredItem(item);
        }

        if (InventoryPanelUI.Instance != null)
        {
            InventoryPanelUI.Instance.RefreshInventoryUI();
        }
    }

    // 아이템 고유 ID 저장
    public List<string> collectedItemIds = new List<string>();

    public void AddCollectedItem(string itemId)
    {
        if (!collectedItemIds.Contains(itemId))
        {
            collectedItemIds.Add(itemId);
        }
    }

    /// <summary>
    /// 아이템 버리기: 인벤토리·오늘의 획득 목록에서 빼고, 원래 있던 자리에 다시 나타나게 한다.
    /// (그 아이템이 있던 씬이 지금 열려 있으면 바로, 아니면 그 씬에 들어갈 때 나타남)
    /// </summary>
    public void DiscardItem(ItemData item)
    {
        if (item == null || !acquiredItems.Remove(item)) return;

        // 같은 id의 아이템을 아직 하나 더 갖고 있으면 월드 기록은 유지
        bool stillOwned = acquiredItems.Exists(i => i != null && i.itemId == item.itemId);
        if (!stillOwned)
        {
            collectedItemIds.Remove(item.itemId);
            ItemChecker.Respawn(item.itemId);
        }

        if (StageManager.Instance != null) StageManager.Instance.RemoveAcquiredItem(item);

        Debug.Log($"[가방 시스템] {item.itemName} 버림. 현재 총 아이템 수: {acquiredItems.Count}개");

        if (InventoryPanelUI.Instance != null) InventoryPanelUI.Instance.RefreshInventoryUI();
    }

    /// <summary>
    /// 아이템 합치기: 재료들을 인벤토리에서 빼고 결과 아이템을 넣는다.
    /// 재료의 수집 기록(collectedItemIds)은 유지 → 월드에 다시 나타나지 않음.
    /// </summary>
    public void CombineItems(List<ItemData> inputs, ItemData result)
    {
        if (inputs == null || result == null) return;

        foreach (var item in inputs)
        {
            if (acquiredItems.Remove(item) && StageManager.Instance != null)
                StageManager.Instance.RemoveAcquiredItem(item);
        }

        acquiredItems.Add(result);
        AddCollectedItem(result.itemId);
        if (StageManager.Instance != null) StageManager.Instance.AddAcquiredItem(result);

        Debug.Log($"[가방 시스템] 합치기 성공: {result.itemName}. 현재 총 아이템 수: {acquiredItems.Count}개");

        if (InventoryPanelUI.Instance != null) InventoryPanelUI.Instance.RefreshInventoryUI();
    }

    public bool HasItem(string itemId) => acquiredItems.Exists(i => i != null && i.itemId == itemId);

    /// <summary>
    /// 새 회차 시작을 위해 획득 아이템/수집 기록 초기화 (GameSession.ResetAll에서 호출)
    /// </summary>
    public void ResetInventory()
    {
        acquiredItems.Clear();
        collectedItemIds.Clear();
    }

    /// <summary>
    /// 수집한 아이템 중 아이템 고유 ID(itemId)에 'note'가 포함된 아이템 개수 카운트
    /// (쪽지 4개를 합친 '완성된 쪽지'는 4개로 셈)
    /// </summary>
    public int GetNoteCount()
    {
        int count = 0;
        foreach (var item in acquiredItems)
        {
            if (item != null && !string.IsNullOrEmpty(item.itemId))
            {
                if (item.itemId == CombineRecipes.NoteBundleId)
                {
                    count += 4;
                }
                else if (item.itemId.ToLower().Contains("note"))
                {
                    count++;
                }
            }
        }
        return count;
    }
}