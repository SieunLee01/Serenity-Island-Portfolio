using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// 아이템 합치기 흐름 테스트 (UI-Tablet 씬).
/// 게임 스크립트는 Assembly-CSharp에 있어 직접 참조할 수 없으므로 리플렉션으로 호출한다.
/// </summary>
public class CombineFlowTests
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    private static Type T(string name) => Type.GetType(name + ", Assembly-CSharp");

    private static ScriptableObject MakeItem(string id)
    {
        var item = ScriptableObject.CreateInstance(T("ItemData"));
        item.GetType().GetField("itemId").SetValue(item, id);
        item.GetType().GetField("itemName").SetValue(item, id);
        return item;
    }

    private Component inventory, panel;
    private IList Items => (IList)inventory.GetType().GetField("acquiredItems").GetValue(inventory);
    private Button Btn(string field) => (Button)panel.GetType().GetField(field).GetValue(panel);
    private GameObject Go(string field) => (GameObject)panel.GetType().GetField(field).GetValue(panel);
    private void ClickSlot(int i) => panel.GetType().GetMethod("OnClickItemSlot").Invoke(panel, new object[] { i });

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        var load = SceneManager.LoadSceneAsync("UI-Tablet", LoadSceneMode.Single);
        while (!load.isDone) yield return null;

        var invType = T("InventorySystem");
        inventory = (Component)invType.GetField("Instance", All).GetValue(null) as Component;
        if (inventory == null) inventory = new GameObject("InventorySystem").AddComponent(invType);
        Items.Clear();
        yield return null;

        panel = (Component)Object.FindAnyObjectByType(T("InventoryPanelUI"), FindObjectsInactive.Include);
        Assert.IsNotNull(panel, "InventoryPanelUI 없음");

        // 메모 탭이 보이는 상태로
        var memo = ((RectTransform)panel.GetType().GetField("slotsRoot").GetValue(panel)).transform;
        for (var t = memo; t != null; t = t.parent) t.gameObject.SetActive(true);
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (inventory != null) Object.Destroy(inventory.gameObject);
        yield return null;
    }

    private IEnumerator Combine(params int[] slots)
    {
        Btn("combineButton").onClick.Invoke();
        yield return null;
        Assert.IsTrue(Go("combineOverlay").activeSelf, "합치기 화면이 안 열림");
        foreach (int s in slots) ClickSlot(s);
        Btn("combineConfirmButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsTrue(Go("combineResultPanel").activeSelf, "결과 창이 안 열림");
    }

    [UnityTest]
    public IEnumerator Notes_CombineIntoOneItem_CountsAsFourNotes()
    {
        var add = inventory.GetType().GetMethod("AddItemData");
        foreach (var id in new[] { "Note-02", "Pill", "Note-01", "Note-04", "Note-03" }) add.Invoke(inventory, new object[] { MakeItem(id) });

        yield return Combine(0, 2, 3, 4);

        Assert.AreEqual(2, Items.Count, "쪽지 4개가 1개로 합쳐져야 함 (+알약)");
        Assert.AreEqual("Note-Complete", Items[1].GetType().GetField("itemId").GetValue(Items[1]));
        Assert.AreEqual(4, inventory.GetType().GetMethod("GetNoteCount").Invoke(inventory, null));

        Btn("combineResultOkButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsFalse(Go("combineOverlay").activeSelf, "성공 후 합치기 화면이 닫혀야 함");
    }

    [UnityTest]
    public IEnumerator WrongItems_StayInInventory()
    {
        var add = inventory.GetType().GetMethod("AddItemData");
        foreach (var id in new[] { "Note-01", "Plank-01" }) add.Invoke(inventory, new object[] { MakeItem(id) });

        yield return Combine(0, 1);

        Assert.AreEqual(2, Items.Count, "잘못된 조합이면 아이템이 그대로 남아야 함");
        Btn("combineResultOkButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsTrue(Go("combineOverlay").activeSelf, "실패 후엔 다시 고를 수 있어야 함");
        Btn("combineCancelButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsFalse(Go("combineOverlay").activeSelf);
    }

    [UnityTest]
    public IEnumerator ShipParts_CombineIntoRepairKit()
    {
        var add = inventory.GetType().GetMethod("AddItemData");
        foreach (var id in new[] { "Compass", "Plank-02", "UnknownPart", "Plank-01" }) add.Invoke(inventory, new object[] { MakeItem(id) });

        yield return Combine(0, 1, 2, 3);

        Assert.AreEqual(1, Items.Count);
        Assert.IsTrue((bool)inventory.GetType().GetMethod("HasItem").Invoke(inventory, new object[] { "ShipRepairKit" }));
    }

    [UnityTest]
    public IEnumerator SelectingRecipeItem_ShowsCollectProgress()
    {
        var add = inventory.GetType().GetMethod("AddItemData");
        foreach (var id in new[] { "Note-01", "Note-03", "Pill" }) add.Invoke(inventory, new object[] { MakeItem(id) });
        panel.GetType().GetMethod("RefreshInventoryUI").Invoke(panel, null);
        yield return null;

        var progress = (Component)panel.GetType().GetField("progressText").GetValue(panel);
        Assert.IsNotNull(progress, "progressText 연결 안 됨");
        string Text() => (string)progress.GetType().GetProperty("text").GetValue(progress);

        ClickSlot(0); // 쪽지 → 2 / 4
        Assert.IsTrue(progress.gameObject.activeSelf);
        StringAssert.Contains("2 / 4", Text());

        ClickSlot(2); // 알약 → 숨김
        Assert.IsFalse(progress.gameObject.activeSelf, "합치기 재료가 아니면 숨겨야 함");

        foreach (var id in new[] { "Note-02", "Note-04" }) add.Invoke(inventory, new object[] { MakeItem(id) });
        ClickSlot(1); // 쪽지 4개 다 모음
        StringAssert.Contains("다 모았어", Text());
    }
}
