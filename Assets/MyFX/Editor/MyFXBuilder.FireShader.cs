using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using PSMinMax = UnityEngine.ParticleSystem.MinMaxCurve;

/// <summary>
/// Fire built on Fire-SG.shadergraph (HDR glow + UV-scrolled noise distortion):
/// material M_FireShader and particle prefab FX_FireShader, added to the FX_Demo showcase and spawner.
/// Menu: Tools > MyFX > Build Fire Shader Effect. Runs once automatically if the prefab is missing.
/// </summary>
public static partial class MyFXBuilder
{
    const string FireGraphPath = Root + "/Fire-SG.shadergraph";
    const string FireTexPath = TexDir + "/Fire 1.png";
    const string FireMatPath = MatDir + "/M_FireShader.mat";
    const string FirePrefabPath = PrefabDir + "/FX_FireShader.prefab";

    const string Fire2GraphPath = Root + "/Fire-2.shadergraph";
    const string Fire2MatPath = MatDir + "/M_Fire2.mat";
    const string Fire2PrefabPath = PrefabDir + "/FX_Fire2.prefab";

    [InitializeOnLoadMethod]
    static void AutoBuildFireOnce()
    {
        if (File.Exists(FirePrefabPath) && File.Exists(Fire2PrefabPath)) return;
        EditorApplication.delayCall += TryAutoBuildFire;
    }

    static void TryAutoBuildFire()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(ScenePath))
        {
            EditorApplication.delayCall += TryAutoBuildFire;
            return;
        }
        if (!File.Exists(FirePrefabPath)) BuildFireShaderEffect();
        if (!File.Exists(Fire2PrefabPath)) BuildFire2Effect();
    }

    [MenuItem("Tools/MyFX/Build Fire Shader Effect")]
    public static void BuildFireShaderEffect()
    {
        BuildFireEffect(FireGraphPath, FireMatPath, "FX_FireShader", new Vector3(0f, -6.9f, 0f));
    }

    [MenuItem("Tools/MyFX/Build Fire-2 Effect")]
    public static void BuildFire2Effect()
    {
        BuildFireEffect(Fire2GraphPath, Fire2MatPath, "FX_Fire2", new Vector3(4.6f, -6.9f, 0f));
    }

    static void BuildFireEffect(string graphPath, string matPath, string prefabName, Vector3 showcasePos)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(graphPath);
        if (shader == null)
        {
            Debug.LogError($"[MyFX] Could not load shader from {graphPath}.");
            return;
        }
        if (ShaderUtil.ShaderHasError(shader))
        {
            Debug.LogError($"[MyFX] {graphPath} has compile errors. Open it in Shader Graph to see them.");
            return;
        }

        // ---- material ----
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else mat.shader = shader;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(FireTexPath);
        if (tex != null && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        EditorUtility.SetDirty(mat);

        // ---- prefab ----
        var root = NewRoot(prefabName, 2f, true);

        var flames = Child(root, "Flames", mat, 1, 1, 1.1f, 2.6f, 1);
        var ts = flames.textureSheetAnimation; ts.enabled = false; // single image, not a flipbook
        Loop(flames, 2f);
        {
            var m = flames.main;
            m.startLifetime = new PSMinMax(0.9f, 1.3f);
            m.startSize = new PSMinMax(2.2f, 3f);
            m.startRotation = new PSMinMax(-8f * Mathf.Deg2Rad, 8f * Mathf.Deg2Rad);
            m.maxParticles = 50;
        }
        { var em = flames.emission; em.rateOverTime = 7f; em.SetBursts(new ParticleSystem.Burst[0]); }
        Box(flames, 0.4f, 0.1f);
        { var vel = flames.velocityOverLifetime; vel.enabled = true; vel.x = 0f; vel.y = 0.4f; vel.z = 0f; }
        Fade(flames, 0.15f, 0.6f);
        {
            var sol = flames.sizeOverLifetime; sol.enabled = true;
            var curve = new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.4f, 1.1f), new Keyframe(1f, 0.7f));
            sol.size = new PSMinMax(1f, curve);
        }

        var emberMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/M_EmberTrail.mat");
        if (emberMat != null)
        {
            var e = Child(root, "Embers", emberMat, 8, 4, 1.0f, 1f, 2);
            Loop(e, 2f);
            { var em = e.emission; em.rateOverTime = 2f; em.SetBursts(new ParticleSystem.Burst[0]); }
            Size3D(e, 1.1f, 2.2f);
            Box(e, 1f, 0.2f);
            e.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            { var vel = e.velocityOverLifetime; vel.enabled = true; vel.x = 0f; vel.y = 0.8f; vel.z = 0f; }
            Fade(e, 0.1f, 0.7f);
        }

        var prefab = SavePrefab(root);
        AddToDemoScene(prefab, showcasePos);
        AssetDatabase.SaveAssets();
        Debug.Log($"[MyFX] Built {matPath} ({Path.GetFileNameWithoutExtension(graphPath)}) and {PrefabDir}/{prefabName}.prefab.");
    }

    /// <summary>Adds the prefab to the FX_Demo showcase (below the grid) and to the spawner list.</summary>
    static void AddToDemoScene(GameObject prefab, Vector3 showcasePos)
    {
        if (!File.Exists(ScenePath)) return;
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        foreach (var go in scene.GetRootGameObjects())
        {
            if (go.name == "FX Showcase" && go.transform.Find(prefab.name) == null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                inst.transform.SetParent(go.transform, false);
                inst.transform.localPosition = showcasePos;
            }

            var spawner = go.GetComponent<FXDemoSpawner>();
            if (spawner != null && (spawner.effects == null || System.Array.IndexOf(spawner.effects, prefab) < 0))
            {
                var list = new System.Collections.Generic.List<GameObject>(spawner.effects ?? new GameObject[0]) { prefab };
                spawner.effects = list.ToArray();
                EditorUtility.SetDirty(spawner);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
    }
}
