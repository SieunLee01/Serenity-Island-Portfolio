using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 저장 파일의 아이템 id → ItemData 찾기용 목록 (Resources/ItemDatabase.asset).
/// 새 아이템을 만들면 여기 items 목록에도 추가해야 이어하기 때 인벤토리에 복원됩니다.
/// </summary>
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Inventory/Item Database")]
public class ItemDatabase : ScriptableObject
{
    public List<ItemData> items = new List<ItemData>();

    public ItemData Find(string itemId)
    {
        foreach (var item in items)
            if (item != null && item.itemId == itemId) return item;
        return null;
    }
}
