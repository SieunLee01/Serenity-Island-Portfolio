using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>저장 파일에 들어가는 내용 (JSON)</summary>
[Serializable]
public class SaveData
{
    public int version = 1;
    public int nextDay;                 // 이어하기 시 시작할 날 (결과창이 뜬 날 + 1)
    public string savedAt;              // 저장 시각 (표시용)
    public string playerName;
    public bool hasExploredDG;
    public List<string> itemIds = new List<string>();        // 인벤토리 (순서 유지)
    public List<string> collectedIds = new List<string>();   // 월드에서 주운 아이템 (다시 나타나지 않도록)
    public List<string> characterNames = new List<string>();
    public List<int> affections = new List<int>();
}

/// <summary>저장 파일 전체: 최근 저장 기록 목록 (최신이 맨 앞)</summary>
[Serializable]
public class SaveList
{
    public List<SaveData> saves = new List<SaveData>();
}

/// <summary>
/// 자동 저장/이어하기.
/// - 저장: 하루가 끝나 결과창이 뜰 때 (StageManager). 최근 MaxSlots개까지 목록으로 보관
/// - 이어하기: 타이틀 Load 패널에서 기록을 골라 → 그 기록의 "다음 날" VN부터 시작 (중간 저장 없음)
/// - 엔딩을 봐도 기록은 남음 (다른 엔딩을 보려고 이전 날부터 다시 할 수 있게)
/// </summary>
public static class SaveSystem
{
    private const string FileName = "saves.json";
    private const string OldFileName = "save.json"; // 예전 1칸 저장 (있으면 목록으로 옮김)
    /// <summary>보관하는 저장 기록 개수 (Load 패널 칸 수)</summary>
    public const int MaxSlots = 4;
    public const string ItemDatabasePath = "ItemDatabase"; // Resources/ItemDatabase.asset

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
    public static bool HasSave => File.Exists(FilePath);

    // ---------------------------------------------------------------- 저장
    public static void SaveAtResult()
    {
        var stage = StageManager.Instance;
        if (stage == null) { Debug.LogWarning("[SaveSystem] StageManager가 없어 저장하지 않습니다."); return; }

        var data = new SaveData
        {
            nextDay = stage.currentDay + 1,
            savedAt = DateTime.Now.ToString("yyyy.MM.dd HH:mm"),
            playerName = PlayerPrefs.GetString(PlayerPrefsKeys.PlayerName, ""),
            hasExploredDG = EndingManager.Instance != null && EndingManager.Instance.HasExploredDG,
        };

        var inv = InventorySystem.Instance;
        if (inv != null)
        {
            foreach (var item in inv.acquiredItems) if (item != null) data.itemIds.Add(item.itemId);
            data.collectedIds.AddRange(inv.collectedItemIds);
        }

        foreach (var c in Resources.LoadAll<CharacterData>(CharacterData.ResourcesFolder))
        {
            data.characterNames.Add(c.characterName);
            data.affections.Add(c.AffectionScore);
        }

        try
        {
            var list = ReadList();
            list.saves.Insert(0, data);
            if (list.saves.Count > MaxSlots) list.saves.RemoveRange(MaxSlots, list.saves.Count - MaxSlots);
            WriteList(list);
            Debug.Log($"[SaveSystem] 자동 저장 완료 (다음 시작: Day {data.nextDay}) → {FilePath}");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SaveSystem] 저장 실패: " + e.Message);
        }
    }

    // ---------------------------------------------------------------- 불러오기
    /// <summary>저장 기록 전체 (최신이 맨 앞). 없으면 빈 목록</summary>
    public static List<SaveData> LoadAll() => ReadList().saves;

    /// <summary>가장 최근 저장 기록 (없으면 null)</summary>
    public static SaveData Load()
    {
        var all = LoadAll();
        return all.Count > 0 ? all[0] : null;
    }

    public static void Delete()
    {
        if (HasSave) File.Delete(FilePath);
        string old = Path.Combine(Application.persistentDataPath, OldFileName);
        if (File.Exists(old)) File.Delete(old);
    }

    private static SaveList ReadList()
    {
        var list = new SaveList();
        try
        {
            if (HasSave)
            {
                list = JsonUtility.FromJson<SaveList>(File.ReadAllText(FilePath)) ?? new SaveList();
            }
            else
            {
                // 예전 버전의 1칸 저장 파일이 있으면 목록 첫 칸으로 옮김
                string old = Path.Combine(Application.persistentDataPath, OldFileName);
                if (File.Exists(old))
                {
                    var single = JsonUtility.FromJson<SaveData>(File.ReadAllText(old));
                    if (single != null) list.saves.Add(single);
                    WriteList(list);
                    File.Delete(old);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SaveSystem] 저장 파일을 읽지 못했습니다: " + e.Message);
        }
        list.saves.RemoveAll(s => s == null || s.nextDay <= 0);
        return list;
    }

    private static void WriteList(SaveList list) => File.WriteAllText(FilePath, JsonUtility.ToJson(list, true));
    /// <summary>저장 기록을 현재 게임에 적용 (매니저들이 있는 타이틀 씬에서 호출)</summary>
    public static bool Apply(SaveData data)
    {
        if (data == null) return false;

        GameSession.ResetAll(); // 깨끗한 상태에서 시작 (이름/튜토리얼 기록도 지워짐 → 아래에서 복원)

        // 이름 입력, DG 튜토리얼은 이미 본 것으로
        PlayerPrefs.SetString(PlayerPrefsKeys.PlayerName, string.IsNullOrEmpty(data.playerName) ? "주인공" : data.playerName);
        PlayerPrefs.SetInt(PlayerPrefsKeys.HasSetPlayerName, 1);
        PlayerPrefs.SetInt(PlayerPrefsKeys.HasSeenDGTutorial, 1);
        PlayerPrefs.Save();

        if (StageManager.Instance != null) StageManager.Instance.currentDay = data.nextDay;

        var inv = InventorySystem.Instance;
        if (inv != null)
        {
            var db = Resources.Load<ItemDatabase>(ItemDatabasePath);
            foreach (var id in data.itemIds)
            {
                var item = db != null ? db.Find(id) : null;
                if (item != null) inv.acquiredItems.Add(item);
                else Debug.LogWarning($"[SaveSystem] 아이템 '{id}'을(를) ItemDatabase에서 찾지 못했습니다.");
            }
            foreach (var id in data.collectedIds) inv.AddCollectedItem(id);
        }

        var characters = Resources.LoadAll<CharacterData>(CharacterData.ResourcesFolder);
        for (int i = 0; i < data.characterNames.Count && i < data.affections.Count; i++)
        {
            foreach (var c in characters)
                if (c.characterName == data.characterNames[i]) c.SetAffection(data.affections[i]);
        }

        if (EndingManager.Instance != null) EndingManager.Instance.RestoreExploredDG(data.hasExploredDG);

        Debug.Log($"[SaveSystem] 이어하기: Day {data.nextDay}부터 시작");
        return true;
    }

    /// <summary>[이어하기]: 고른 저장 기록(없으면 최신)을 적용하고 VN 씬(다음 날)으로</summary>
    public static bool Continue(string vnSceneName = "VN", SaveData data = null)
    {
        if (!Apply(data ?? Load())) return false;
        SceneManager.LoadScene(vnSceneName);
        return true;
    }
}
