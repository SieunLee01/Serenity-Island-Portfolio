using UnityEngine;

/// <summary>
/// Load/Gallery/Settings처럼 프리팹으로 띄우는 패널을 "한 번에 하나만" 열어주는 헬퍼.
/// TitleMenuController(타이틀)와 GameController(인게임)가 공통으로 사용한다.
/// </summary>
public class PanelSpawner
{
    private GameObject currentPanel;

    /// <summary>
    /// 이미 열린 패널이 있으면 닫고, 씬의 Canvas 최상단에 새 패널을 생성한다.
    /// </summary>
    public GameObject Open(GameObject panelPrefab)
    {
        if (panelPrefab == null)
        {
            Debug.LogWarning("[PanelSpawner] 패널 프리팹이 연결되지 않았습니다.");
            return null;
        }

        Close();

        Canvas canvas = FindSceneCanvas();
        if (canvas == null)
        {
            Debug.LogError("[PanelSpawner] 씬에서 Canvas를 찾을 수 없습니다.");
            return null;
        }

        currentPanel = Object.Instantiate(panelPrefab, canvas.transform);
        currentPanel.transform.SetAsLastSibling();
        return currentPanel;
    }

    /// <summary>
    /// 현재 씬에 속한 최상위 Canvas. (FindFirstObjectByType은 씬이 바뀌어도 남는
    /// SceneFader 등의 Canvas를 고를 수 있어서, 거기에 붙은 패널이 다음 씬까지 따라갔다.)
    /// </summary>
    private static Canvas FindSceneCanvas()
    {
        var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        Canvas best = null;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas || c.gameObject.scene != active) continue;
            if (best == null || c.sortingOrder > best.sortingOrder) best = c;
        }
        return best != null ? best : Object.FindFirstObjectByType<Canvas>();
    }

    public void Close()
    {
        if (currentPanel != null)
        {
            Object.Destroy(currentPanel);
            currentPanel = null;
        }
    }
}
