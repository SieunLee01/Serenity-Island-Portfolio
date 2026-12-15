using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>엔딩 기록 → 타이틀 갤러리 표시 테스트. 기존 기록은 백업 후 복원.</summary>
public class GalleryTests
{
    private const string Key = "SeenEndings";
    private string backup;
    private static Type T(string name) => Type.GetType(name + ", Assembly-CSharp");

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        backup = PlayerPrefs.GetString(Key, null);
        PlayerPrefs.DeleteKey(Key);
        var load = SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        while (!load.isDone) yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (backup != null) PlayerPrefs.SetString(Key, backup); else PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
        yield return null;
    }

    [UnityTest]
    public IEnumerator SeenEndings_ShowInGallery_AndSurviveNewGame()
    {
        var records = T("EndingRecords");
        var endingType = T("EndingType");
        var mark = records.GetMethod("MarkSeen");
        mark.Invoke(null, new[] { Enum.Parse(endingType, "Ending7_EternalVoyage") });
        mark.Invoke(null, new[] { Enum.Parse(endingType, "Ending3_TimeOver") });
        mark.Invoke(null, new[] { Enum.Parse(endingType, "Ending7_EternalVoyage") }); // 중복은 한 번만

        T("GameSession").GetMethod("ResetAll").Invoke(null, null); // 새 회차여도 유지

        var title = Object.FindAnyObjectByType(T("TitleMenuController"));
        var prefab = (GameObject)title.GetType().GetField("galleryPanelPrefab").GetValue(title);
        var panel = Object.Instantiate(prefab, Object.FindAnyObjectByType<Canvas>().transform);
        yield return null;

        var ui = panel.GetComponent(T("GalleryPanelUI"));
        Assert.IsNotNull(ui, "Gallery-Panel에 GalleryPanelUI 없음");
        var count = ui.GetType().GetField("countText").GetValue(ui);
        StringAssert.Contains("2 / 11", (string)count.GetType().GetProperty("text").GetValue(count));

        var grid = (RectTransform)ui.GetType().GetField("gridRoot").GetValue(ui);
        Assert.AreEqual(11, grid.childCount, "카드 11장");
        Assert.IsNotNull(grid.Find("Card-7/Card"), "본 엔딩 7은 카드로 보여야 함");
        Assert.IsNotNull(grid.Find("Card-1/Locked"), "안 본 엔딩 1은 잠김");
        Object.Destroy(panel);
    }
}
