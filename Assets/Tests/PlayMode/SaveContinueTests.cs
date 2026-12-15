using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// 자동 저장 → 이어하기 테스트 (Title 씬, 리플렉션 사용).
/// 실제 저장 파일이 있으면 백업했다가 테스트 후 되돌린다.
/// </summary>
public class SaveContinueTests
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static Type T(string name) => Type.GetType(name + ", Assembly-CSharp");
    private static object Static(string type, string member) => T(type).GetProperty(member, All)?.GetValue(null) ?? T(type).GetField(member, All)?.GetValue(null);
    private static object Call(string type, string method, params object[] args) => T(type).GetMethod(method, All).Invoke(null, args);

    private string filePath, backup;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        var load = SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        while (!load.isDone) yield return null;
        yield return null;

        filePath = (string)Static("SaveSystem", "FilePath");
        backup = filePath + ".testbackup";
        if (File.Exists(filePath)) File.Copy(filePath, backup, true);
        Call("SaveSystem", "Delete");
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Call("SaveSystem", "Delete");
        if (File.Exists(backup)) { File.Copy(backup, filePath, true); File.Delete(backup); }
        Call("GameSession", "ResetAll");
        foreach (var name in new[] { "StageManager", "InventorySystem", "AffectionManager", "EndingManager" })
        {
            var inst = Static(name, "Instance") as Component;
            if (inst != null) Object.Destroy(inst.gameObject);
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator SaveAtResult_ThenContinue_RestoresNextDayItemsAndAffection()
    {
        var stage = (Component)Static("StageManager", "Instance");
        var inv = (Component)Static("InventorySystem", "Instance");
        Assert.IsNotNull(stage, "Title 씬에 StageManager 없음");
        Assert.IsNotNull(inv, "Title 씬에 InventorySystem 없음");

        // 2일차를 마친 상태 만들기
        stage.GetType().GetField("currentDay").SetValue(stage, 2);
        var db = Resources.Load("ItemDatabase");
        Assert.IsNotNull(db, "Resources/ItemDatabase 없음");
        var find = db.GetType().GetMethod("Find");
        var add = inv.GetType().GetMethod("AddItemData");
        foreach (var id in new[] { "Note-01", "Compass" }) add.Invoke(inv, new[] { find.Invoke(db, new object[] { id }) });
        inv.GetType().GetMethod("AddCollectedItem").Invoke(inv, new object[] { "Note-01" });

        var sara = Resources.Load("C-DataFiles/Sara");
        sara.GetType().GetMethod("SetAffection").Invoke(sara, new object[] { 7 });

        Call("SaveSystem", "SaveAtResult");
        Assert.IsTrue(File.Exists(filePath), "저장 파일이 만들어지지 않음");

        // 타이틀로 돌아간 것처럼 초기화
        Call("GameSession", "ResetAll");
        Assert.AreEqual(1, stage.GetType().GetField("currentDay").GetValue(stage));

        // 이어하기 적용 (씬 이동은 제외)
        var data = Call("SaveSystem", "Load");
        Assert.IsNotNull(data);
        Assert.IsTrue((bool)Call("SaveSystem", "Apply", data));

        Assert.AreEqual(3, stage.GetType().GetField("currentDay").GetValue(stage), "다음 날(Day 3)부터 시작해야 함");
        var items = (IList)inv.GetType().GetField("acquiredItems").GetValue(inv);
        Assert.AreEqual(2, items.Count, "인벤토리 복원");
        Assert.IsTrue((bool)inv.GetType().GetMethod("HasItem").Invoke(inv, new object[] { "Compass" }));
        var collected = (IList)inv.GetType().GetField("collectedItemIds").GetValue(inv);
        Assert.IsTrue(collected.Contains("Note-01"), "주운 기록 복원");
        Assert.AreEqual(7, sara.GetType().GetProperty("AffectionScore").GetValue(sara), "호감도 복원");
        Assert.AreEqual(1, PlayerPrefs.GetInt("HasSetPlayerName", 0), "이름 입력을 다시 묻지 않아야 함");
        yield return null;
    }

    [UnityTest]
    public IEnumerator Saves_KeepLatestFour_NewestFirst_AndPanelListsThem()
    {
        var stage = (Component)Static("StageManager", "Instance");
        for (int day = 1; day <= 5; day++)
        {
            stage.GetType().GetField("currentDay").SetValue(stage, day);
            Call("SaveSystem", "SaveAtResult");
        }
        var all = (IList)Call("SaveSystem", "LoadAll");
        Assert.AreEqual(4, all.Count, "최근 4개만 보관");
        int Next(object s) => (int)s.GetType().GetField("nextDay").GetValue(s);
        Assert.AreEqual(6, Next(all[0]), "최신 기록이 맨 앞");
        Assert.AreEqual(3, Next(all[3]));

        // Load 패널: 4칸, 첫 클릭은 선택만
        var title = Object.FindAnyObjectByType(T("TitleMenuController"));
        var panelPrefab = (GameObject)title.GetType().GetField("loadPanelPrefab").GetValue(title);
        var panel = Object.Instantiate(panelPrefab, Object.FindAnyObjectByType<Canvas>().transform);
        yield return null;
        var ui = panel.GetComponent(T("LoadPanelUI"));
        var root = ((GameObject)ui.GetType().GetField("saveSlot", All).GetValue(ui)).transform;
        Assert.IsTrue(root.gameObject.activeSelf);
        int count = 0;
        foreach (Transform c in root) if (c.name.StartsWith("Slot-")) count++;
        Assert.AreEqual(4, count, "저장 기록 수만큼 칸");

        var slot2 = root.Find("Slot-2");
        slot2.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        var selectedSprite = (Sprite)ui.GetType().GetField("slotSelectedSprite", All).GetValue(ui);
        Assert.IsNotNull(selectedSprite, "선택 이미지 연결 안 됨");
        Assert.AreEqual(selectedSprite, slot2.GetComponent<UnityEngine.UI.Image>().sprite, "누른 칸만 선택 이미지");
        Assert.AreNotEqual(selectedSprite, root.Find("Slot-1").GetComponent<UnityEngine.UI.Image>().sprite);
        Object.Destroy(panel);
    }

    [UnityTest]
    public IEnumerator LoadPanel_ShowsEmptyMessage_WhenNoSave()
    {
        var title = Object.FindAnyObjectByType(T("TitleMenuController"));
        var panelPrefab = (GameObject)title.GetType().GetField("loadPanelPrefab").GetValue(title);
        var canvas = Object.FindAnyObjectByType<Canvas>();
        var panel = Object.Instantiate(panelPrefab, canvas.transform);
        yield return null;

        var ui = panel.GetComponent(T("LoadPanelUI"));
        Assert.IsNotNull(ui, "Load-Panel에 LoadPanelUI 없음");
        var slot = (GameObject)ui.GetType().GetField("saveSlot", All).GetValue(ui);
        Assert.IsFalse(slot.activeSelf, "저장 없을 때 슬롯이 숨겨져야 함");
        Object.Destroy(panel);
    }
}
