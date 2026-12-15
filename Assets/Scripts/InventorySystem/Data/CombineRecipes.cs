using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 아이템 합치기 조합표. 재료 itemId 목록이 정확히 같을 때(순서 무관)만 합쳐진다.
/// 결과 아이템의 ItemData는 InventoryPanelUI.combineResultItems에 연결한다.
/// </summary>
public static class CombineRecipes
{
    /// <summary>쪽지 01~04를 합친 결과 (쪽지 4개를 모두 모은 것으로 취급)</summary>
    public const string NoteBundleId = "Note-Complete";
    /// <summary>판자 2개 + 알 수 없는 부품 + 나침반을 합친 결과 (해변의 배를 고칠 수 있음)</summary>
    public const string ShipKitId = "ShipRepairKit";

    public class Recipe
    {
        public string[] inputs;
        public string outputId;
        /// <summary>메모 탭 수집 현황에 보이는 이름 (예: "쪽지 2 / 4")</summary>
        public string label;
        /// <summary>모으는 중일 때 보이는 이름 (비우면 label). 예: "모은 쪽지 2 / 4"</summary>
        public string progressLabel;
    }

    public static readonly Recipe[] All =
    {
        new Recipe { inputs = new[] { "Note-01", "Note-02", "Note-03", "Note-04" }, outputId = NoteBundleId, label = "쪽지", progressLabel = "모은 쪽지" },
        new Recipe { inputs = new[] { "Plank-01", "Plank-02", "UnknownPart", "Compass" }, outputId = ShipKitId, label = "배 수리 재료" },
    };

    /// <summary>이 아이템을 재료로 쓰는 조합 (없으면 null)</summary>
    public static Recipe FindByInput(string itemId) => All.FirstOrDefault(r => r.inputs.Contains(itemId));

    /// <summary>고른 아이템 id들과 재료가 정확히 일치하는 조합 (없으면 null)</summary>
    public static Recipe Find(IEnumerable<string> itemIds)
    {
        var picked = itemIds.OrderBy(s => s).ToList();
        foreach (var r in All)
        {
            if (r.inputs.Length == picked.Count && r.inputs.OrderBy(s => s).SequenceEqual(picked))
                return r;
        }
        return null;
    }

    /// <summary>합치기로만 얻는 아이템인지 (월드에 원래 자리가 없어서 버릴 수 없음)</summary>
    public static bool IsResult(string itemId) => All.Any(r => r.outputId == itemId);
}
