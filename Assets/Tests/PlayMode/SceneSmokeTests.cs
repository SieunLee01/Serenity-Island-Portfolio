using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// 스모크 테스트: 빌드에 포함된 각 씬이 "일단 문제없이 켜지는지" 확인한다.
/// - 씬 로드 후 일정 시간 동안 Error/Exception 로그가 찍히면 실패 (Unity Test Framework 기본 동작)
/// - 씬 안에 Missing Script(연결 끊긴 컴포넌트)가 있으면 실패
///
/// 리팩터링(스크립트 이름 변경/삭제) 후 연결이 끊기지 않았는지 확인하는 안전망 용도.
/// 주의: 게임 코드가 PlayerPrefs(튜토리얼/이름 입력 기록)를 읽고 쓰므로, 테스트 실행 시 로컬 PlayerPrefs 값이 바뀔 수 있다.
/// </summary>
public class SceneSmokeTests
{
    // 씬 로드 후 Start/코루틴 초기화가 돌아갈 때까지 기다리는 시간 (초)
    private const float SettleSeconds = 3f;

    private static readonly string[] BuildScenes =
    {
        "Title",
        "VN",
        "DG-Room",
        "DG-Beach",
        "DG-Hause",
        "UI-Tablet",
        "Ending",
    };

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;
        DestroyDontDestroyOnLoadObjects();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.timeScale = 1f;
        DestroyDontDestroyOnLoadObjects();
        yield return null;
    }

    [UnityTest]
    public IEnumerator Scene_LoadsWithoutErrorsOrMissingScripts([ValueSource(nameof(BuildScenes))] string sceneName)
    {
        Assert.IsTrue(Application.CanStreamedLevelBeLoaded(sceneName),
            $"'{sceneName}' 씬이 Build Settings에 없습니다.");

        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        while (!load.isDone) yield return null;

        // 실시간 기준으로 대기 (게임 코드가 timeScale을 0으로 바꿔도 멈추지 않도록)
        float end = Time.realtimeSinceStartup + SettleSeconds;
        while (Time.realtimeSinceStartup < end) yield return null;

        List<string> missing = FindMissingScripts();
        Assert.IsEmpty(missing, $"'{sceneName}' 씬에 Missing Script가 있습니다:\n" + string.Join("\n", missing));

        List<string> broken = FindBrokenUIEvents();
        Assert.IsEmpty(broken, $"'{sceneName}' 씬에 연결이 끊긴 UI 이벤트(OnClick 등)가 있습니다:\n" + string.Join("\n", broken));
    }

    /// <summary>
    /// Button/Toggle/Slider에 인스펙터로 연결된 이벤트의 대상 오브젝트와 메서드가 실제로 존재하는지 검사한다.
    /// (스크립트 이름 변경/메서드 삭제 시 클릭해야만 드러나는 연결 끊김을 미리 잡기 위함)
    /// </summary>
    private static List<string> FindBrokenUIEvents()
    {
        var result = new List<string>();
        var roots = new List<GameObject>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.isLoaded) roots.AddRange(s.GetRootGameObjects());
        }
        roots.AddRange(GetDontDestroyOnLoadRoots());

        foreach (GameObject root in roots)
        {
            foreach (Button b in root.GetComponentsInChildren<Button>(true)) CheckEvent(b, "onClick", b.onClick, result);
            foreach (Toggle t in root.GetComponentsInChildren<Toggle>(true)) CheckEvent(t, "onValueChanged", t.onValueChanged, result);
            foreach (Slider s in root.GetComponentsInChildren<Slider>(true)) CheckEvent(s, "onValueChanged", s.onValueChanged, result);
        }
        return result;
    }

    private static void CheckEvent(Component owner, string eventName, UnityEventBase evt, List<string> result)
    {
        for (int i = 0; i < evt.GetPersistentEventCount(); i++)
        {
            Object target = evt.GetPersistentTarget(i);
            string method = evt.GetPersistentMethodName(i);
            string where = $"{owner.gameObject.scene.name}: {GetPath(owner.transform)}.{eventName}[{i}]";

            if (target == null)
            {
                result.Add($"{where} -> 대상 오브젝트 없음 (메서드 '{method}')");
                continue;
            }
            if (string.IsNullOrEmpty(method))
            {
                result.Add($"{where} -> 메서드 미지정 (대상 '{target.name}')");
                continue;
            }

            bool exists = false;
            foreach (MethodInfo m in target.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (m.Name == method) { exists = true; break; }
            }
            // 프로퍼티 setter 연결(예: GameObject.SetActive가 아닌 enabled 등)
            if (!exists && method.StartsWith("set_")) exists = target.GetType().GetProperty(method.Substring(4)) != null;

            if (!exists)
                result.Add($"{where} -> {target.GetType().Name}.{method}() 메서드가 존재하지 않음");
        }
    }

    /// <summary>
    /// 로드된 모든 씬(Additive 서브 씬, DontDestroyOnLoad 포함)에서 null 컴포넌트를 가진 오브젝트 경로를 수집한다.
    /// </summary>
    private static List<string> FindMissingScripts()
    {
        var result = new List<string>();
        var roots = new List<GameObject>();

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.isLoaded) roots.AddRange(s.GetRootGameObjects());
        }
        roots.AddRange(GetDontDestroyOnLoadRoots());

        foreach (GameObject root in roots)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                foreach (Component c in t.GetComponents<Component>())
                {
                    if (c == null)
                    {
                        result.Add($"{t.gameObject.scene.name}: {GetPath(t)}");
                        break;
                    }
                }
            }
        }
        return result;
    }

    private static GameObject[] GetDontDestroyOnLoadRoots()
    {
        var probe = new GameObject("__SmokeTestProbe");
        Object.DontDestroyOnLoad(probe);
        Scene ddol = probe.scene;
        Object.DestroyImmediate(probe);
        return ddol.IsValid() ? ddol.GetRootGameObjects() : new GameObject[0];
    }

    // 싱글톤(DontDestroyOnLoad)이 이전 테스트에서 남아 다음 씬 테스트에 영향을 주지 않도록 정리
    private static void DestroyDontDestroyOnLoadObjects()
    {
        foreach (GameObject go in GetDontDestroyOnLoadRoots())
        {
            // 테스트 러너 자체 오브젝트는 건드리지 않는다
            if (go.name.Contains("TestRunner") || go.name.Contains("Code-based tests runner")) continue;
            Object.Destroy(go);
        }
    }

    private static string GetPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}
