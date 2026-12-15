using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Demo controller: number keys pick an effect, left click spawns it at the mouse,
/// Space spawns it at the center, C clears everything.
/// </summary>
public class FXDemoSpawner : MonoBehaviour
{
    public GameObject[] effects;
    public int current;

    readonly List<GameObject> _spawned = new List<GameObject>();
    Camera _cam;
    GUIStyle _style;

    void Start()
    {
        _cam = Camera.main;
    }

    void Update()
    {
        if (effects == null || effects.Length == 0) return;

        var kb = Keyboard.current;
        if (kb != null)
        {
            int count = Mathf.Min(9, effects.Length);
            for (int i = 0; i < count; i++)
            {
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
                {
                    current = i;
                    Spawn(Vector3.zero);
                }
            }
            if (kb.spaceKey.wasPressedThisFrame) Spawn(Vector3.zero);
            if (kb.cKey.wasPressedThisFrame) ClearAll();
        }

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && _cam != null)
        {
            Ray ray = _cam.ScreenPointToRay(mouse.position.ReadValue());
            if (new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out float d))
                Spawn(ray.GetPoint(d));
        }
    }

    public void Spawn(Vector3 position)
    {
        var prefab = effects[Mathf.Clamp(current, 0, effects.Length - 1)];
        if (prefab == null) return;
        _spawned.RemoveAll(g => g == null);
        _spawned.Add(Instantiate(prefab, position, Quaternion.identity));
    }

    public void ClearAll()
    {
        foreach (var g in _spawned) if (g != null) Destroy(g);
        _spawned.Clear();
    }

    void OnGUI()
    {
        if (effects == null) return;
        if (_style == null)
        {
            _style = new GUIStyle(GUI.skin.label) { fontSize = 18, richText = true };
        }
        GUILayout.BeginArea(new Rect(16, 16, 520, 400));
        GUILayout.Label("<b>숫자키</b>: 이펙트 선택+재생   <b>클릭</b>: 마우스 위치에 재생   <b>Space</b>: 중앙 재생   <b>C</b>: 지우기", _style);
        for (int i = 0; i < effects.Length; i++)
        {
            if (effects[i] == null) continue;
            string label = $"{i + 1}. {effects[i].name}";
            GUILayout.Label(i == current ? $"<color=#FFD54A>▶ {label}</color>" : $"   {label}", _style);
        }
        GUILayout.EndArea();
    }
}
