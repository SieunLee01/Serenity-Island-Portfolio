using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Places every MyFX effect prefab as a prefab instance under an "FX Showcase" object, so each
/// effect can be selected in the Hierarchy and tuned in the Inspector (then Overrides > Apply All).
/// Menu: Tools > MyFX > Place Effects In Current Scene. Runs once on FX_Demo automatically.
/// </summary>
public static class MyFXShowcase
{
    const string PrefabDir = "Assets/MyFX/Prefabs";
    const string DemoScene = "Assets/MyFX/Scenes/FX_Demo.unity";
    const string ShowcaseName = "FX Showcase";

    static readonly string[] Order =
    {
        "FX_CartoonExplosion", "FX_FireExplosion", "FX_GoldReward", "FX_SparkleBurst",
        "FX_Shockwave", "FX_DashSmoke", "FX_TwinkleLoop", "FX_EmberLoop", "FX_FireShader", "FX_Fire2",
    };

    [InitializeOnLoadMethod]
    static void AutoPlaceOnce()
    {
        if (!File.Exists(DemoScene) || File.ReadAllText(DemoScene).Contains(ShowcaseName)) return;
        EditorApplication.delayCall += TryAutoPlace;
    }

    static void TryAutoPlace()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryAutoPlace;
            return;
        }
        if (!File.Exists(DemoScene) || File.ReadAllText(DemoScene).Contains(ShowcaseName)) return;

        var scene = SceneManager.GetSceneByPath(DemoScene);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(DemoScene, OpenSceneMode.Additive);

        Place(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log($"[MyFX] Added '{ShowcaseName}' with all effects to {DemoScene}.");
    }

    [MenuItem("Tools/MyFX/Place Effects In Current Scene")]
    static void PlaceInActiveScene()
    {
        var scene = SceneManager.GetActiveScene();
        var root = Place(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        EditorGUIUtility.PingObject(root);
    }

    static GameObject Place(Scene scene)
    {
        // Replace a previous showcase in this scene.
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == ShowcaseName) Undo.DestroyObjectImmediate(go);

        var root = new GameObject(ShowcaseName);
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<FXShowcase>();
        Undo.RegisterCreatedObjectUndo(root, "Place MyFX Showcase");

        const int columns = 4;
        const float spacingX = 4.6f, spacingY = 4.6f;
        int index = 0;
        foreach (var name in Order)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab");
            if (prefab == null)
            {
                Debug.LogWarning($"[MyFX] Missing prefab {name}. Run Tools > MyFX > Build All Effects first.");
                continue;
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            inst.transform.SetParent(root.transform, false);
            int col = index % columns, row = index / columns;
            inst.transform.localPosition = new Vector3((col - (columns - 1) * 0.5f) * spacingX,
                                                       (0.5f - row) * spacingY, 0f);
            index++;
        }
        return root;
    }
}
