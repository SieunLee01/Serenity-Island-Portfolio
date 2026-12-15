using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using PSMinMax = UnityEngine.ParticleSystem.MinMaxCurve;

/// <summary>
/// Builds materials, effect prefabs and a demo scene from the flipbook sheets in Assets/MyFX/Textures.
/// Menu: Tools > MyFX > Build All Effects. Runs once automatically if the demo scene is missing.
/// </summary>
public static partial class MyFXBuilder
{
    const string Root = "Assets/MyFX";
    const string TexDir = Root + "/Textures";
    const string MatDir = Root + "/Materials";
    const string PrefabDir = Root + "/Prefabs";
    const string ScenePath = Root + "/Scenes/FX_Demo.unity";

    static readonly Color Gold = new Color(1f, 0.85f, 0.45f);
    static readonly Color Orange = new Color(1f, 0.55f, 0.2f);

    [InitializeOnLoadMethod]
    static void AutoBuildOnce()
    {
        if (File.Exists(ScenePath)) return;
        EditorApplication.delayCall += TryAutoBuild;
    }

    static void TryAutoBuild()
    {
        if (File.Exists(ScenePath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryAutoBuild;
            return;
        }
        BuildAll();
    }

    [MenuItem("Tools/MyFX/Build All Effects")]
    static void BuildAllFromMenu()
    {
        if (Directory.Exists(PrefabDir) && Directory.GetFiles(PrefabDir, "*.prefab").Length > 0 &&
            !EditorUtility.DisplayDialog("MyFX",
                "이펙트 프리팹을 처음 상태로 다시 만듭니다.\n인스펙터에서 조절한 값은 모두 덮어써집니다. 계속할까요?",
                "다시 만들기", "취소"))
            return;
        BuildAll();
    }

    public static void BuildAll()
    {
        try
        {
            FixTextureImports();

            // ---- materials ----
            var mSparkle   = Mat("M_SparkleBurst",      "T_SparkleBurst_4x4",      true);
            var mEmber     = Mat("M_EmberTrail",        "T_EmberTrail_8x4",        true);
            var mSmoke     = Mat("M_DashSmoke",         "T_DashSmoke_2x8",         false);
            var mCartoon   = Mat("M_CartoonExplosion",  "T_CartoonExplosion_3x2",  false);
            var mGlowBurst = Mat("M_GlowBurst",         "T_GlowBurst_3x2",         true);
            var mGlowLoop  = Mat("M_GlowLoop",          "T_GlowLoop_4x4",          true);
            var mRing      = Mat("M_RingShockwave",     "T_RingShockwave_4x4",     true);
            var mFire      = Mat("M_FireBurst",         "T_FireBurst_4x4",         true);
            var mStar      = Mat("M_StarPop",           "T_StarPop_4x2",           true);
            var mTwinkle   = Mat("M_Twinkle",           "T_Twinkle_8x4",           true);

            var prefabs = new[]
            {
                CartoonExplosion(mCartoon, mRing, mStar),
                FireExplosion(mFire, mGlowBurst, mRing, mEmber),
                GoldReward(mGlowBurst, mGlowLoop, mStar, mTwinkle, mRing),
                SparkleBurst(mSparkle, mTwinkle),
                Shockwave(mRing, mSparkle),
                DashSmoke(mSmoke),
                TwinkleLoop(mTwinkle, mStar),
                EmberLoop(mEmber),
            };

            BuildDemoScene(prefabs);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MyFX] Built {prefabs.Length} effect prefabs in {PrefabDir} and demo scene {ScenePath}.");
        }
        catch (Exception e)
        {
            Debug.LogError("[MyFX] Build failed: " + e);
        }
    }

    // =====================================================================
    // Effects
    // =====================================================================

    static GameObject CartoonExplosion(Material main, Material ring, Material star)
    {
        var root = NewRoot("FX_CartoonExplosion", 1f, false);

        var r = Child(root, "Ring", ring, 4, 4, 0.5f, 4.5f, 0);
        { var mm = r.main; mm.startColor = new Color(1f, 0.8f, 0.35f); }

        var m = Child(root, "Explosion", main, 3, 2, 0.6f, 3.2f, 2);
        RandomRotation(m);

        var s = Child(root, "Stars", star, 4, 2, 0.55f, 0.7f, 3);
        Burst(s, 0.05f, 6);
        { var mm = s.main; mm.startSize = new PSMinMax(0.45f, 0.9f); }
        { var mm = s.main; mm.startSpeed = new PSMinMax(4f, 6f); }
        Circle(s, 0.3f);
        Dampen(s, 0.2f);

        return SavePrefab(root);
    }

    static GameObject FireExplosion(Material fire, Material flash, Material ring, Material ember)
    {
        var root = NewRoot("FX_FireExplosion", 1.5f, false);

        var f = Child(root, "Flash", flash, 3, 2, 0.35f, 4f, 0);
        { var mm = f.main; mm.startColor = Orange; }

        var r = Child(root, "Shockwave", ring, 4, 4, 0.6f, 5.5f, 1);
        { var mm = r.main; mm.startColor = Orange; }

        var m = Child(root, "Fire", fire, 4, 4, 0.9f, 4.2f, 2);
        RandomRotation(m);

        var e = Child(root, "Embers", ember, 8, 4, 1.2f, 1f, 3);
        Burst(e, 0.1f, 4);
        Size3D(e, 1.3f, 2.6f);
        Circle(e, 0.8f);
        { var mm = e.main; mm.startSpeed = new PSMinMax(0.3f, 0.8f); }
        Fade(e, 0.05f, 0.75f);

        return SavePrefab(root);
    }

    static GameObject GoldReward(Material burst, Material loop, Material star, Material twinkle, Material ring)
    {
        var root = NewRoot("FX_GoldReward", 2.6f, false);

        var r = Child(root, "Ring", ring, 4, 4, 0.6f, 5.5f, 0);
        { var mm = r.main; mm.startColor = Gold; }

        var b = Child(root, "Burst", burst, 3, 2, 0.55f, 4.5f, 1);

        var l = Child(root, "GlowLoop", loop, 4, 4, 2.0f, 4.5f, 1);
        { var mm = l.main; mm.startDelay = 0.45f; }
        var lts = l.textureSheetAnimation; lts.cycleCount = 2;
        Fade(l, 0.1f, 0.8f);

        var s = Child(root, "Stars", star, 4, 2, 0.6f, 0.8f, 2);
        Burst(s, 0.3f, 7, 1.0f, 5);
        { var mm = s.main; mm.startSize = new PSMinMax(0.55f, 1.1f); }
        Circle(s, 1.7f);

        var t = Child(root, "Twinkles", twinkle, 8, 4, 0.8f, 0.6f, 3);
        { var mm = t.main; mm.duration = 2.2f; }
        { var mm = t.main; mm.startSize = new PSMinMax(0.35f, 0.9f); }
        { var mm = t.main; mm.startColor = new Color(1f, 0.93f, 0.7f); }
        var em = t.emission; em.rateOverTime = 7f; em.SetBursts(new ParticleSystem.Burst[0]);
        Circle(t, 2.1f);

        return SavePrefab(root);
    }

    static GameObject SparkleBurst(Material sparkle, Material twinkle)
    {
        var root = NewRoot("FX_SparkleBurst", 1.4f, false);

        Child(root, "Sparkle", sparkle, 4, 4, 1.0f, 4f, 1);

        var t = Child(root, "Twinkles", twinkle, 8, 4, 1.0f, 0.5f, 2);
        Burst(t, 0f, 10);
        { var mm = t.main; mm.startLifetime = new PSMinMax(0.7f, 1.2f); }
        { var mm = t.main; mm.startSize = new PSMinMax(0.3f, 0.75f); }
        { var mm = t.main; mm.startSpeed = new PSMinMax(1.5f, 3.2f); }
        var sh = t.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.4f;
        Dampen(t, 0.15f);

        return SavePrefab(root);
    }

    static GameObject Shockwave(Material ring, Material sparkle)
    {
        var root = NewRoot("FX_Shockwave", 0.8f, false);
        Child(root, "Ring", ring, 4, 4, 0.6f, 5.5f, 0);
        Child(root, "Core", sparkle, 4, 4, 0.6f, 2.5f, 1);
        return SavePrefab(root);
    }

    static GameObject DashSmoke(Material smoke)
    {
        var root = NewRoot("FX_DashSmoke", 1f, false);
        var s = Child(root, "Smoke", smoke, 2, 8, 0.8f, 1f, 0);
        Size3D(s, 4f, 2f);
        { var mm = s.main; mm.startColor = new Color(0.85f, 0.85f, 0.85f, 1f); }
        // first cell of the sheet is empty, start from the second one
        var ts = s.textureSheetAnimation;
        ts.frameOverTime = new PSMinMax(1f, AnimationCurve.Linear(0f, 1f / 16f, 1f, 1f));
        return SavePrefab(root);
    }

    static GameObject TwinkleLoop(Material twinkle, Material star)
    {
        var root = NewRoot("FX_TwinkleLoop", 2f, true);

        var t = Child(root, "Twinkles", twinkle, 8, 4, 1.1f, 0.6f, 0);
        Loop(t, 2f);
        var em = t.emission; em.rateOverTime = 6f; em.SetBursts(new ParticleSystem.Burst[0]);
        { var mm = t.main; mm.startSize = new PSMinMax(0.25f, 0.9f); }
        { var mm = t.main; mm.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(1f, 0.9f, 0.6f)); }
        Box(t, 6f, 3.5f);

        var s = Child(root, "Stars", star, 4, 2, 0.7f, 0.7f, 1);
        Loop(s, 2f);
        var em2 = s.emission; em2.rateOverTime = 1.5f; em2.SetBursts(new ParticleSystem.Burst[0]);
        { var mm = s.main; mm.startSize = new PSMinMax(0.4f, 0.8f); }
        Box(s, 6f, 3.5f);

        return SavePrefab(root);
    }

    static GameObject EmberLoop(Material ember)
    {
        var root = NewRoot("FX_EmberLoop", 1f, true);
        var e = Child(root, "Embers", ember, 8, 4, 1.0f, 1f, 0);
        Loop(e, 1f);
        var em = e.emission; em.rateOverTime = 4f; em.SetBursts(new ParticleSystem.Burst[0]);
        Size3D(e, 1.4f, 2.8f);
        Box(e, 2.5f, 0.3f);
        { var mm = e.main; mm.startSpeed = 0f; }
        var vel = e.velocityOverLifetime; vel.enabled = true;
        vel.x = 0f; vel.y = 0.6f; vel.z = 0f;
        Fade(e, 0.1f, 0.75f);
        return SavePrefab(root);
    }

    // =====================================================================
    // Helpers
    // =====================================================================

    static GameObject NewRoot(string name, float duration, bool loop)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = duration;
        main.loop = loop;
        main.playOnAwake = true;
        main.startLifetime = 0.1f;
        main.maxParticles = 1;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.enabled = false;
        go.GetComponent<ParticleSystemRenderer>().enabled = false;
        go.AddComponent<FXAutoDestroy>().destroyWhenFinished = !loop;
        return go;
    }

    static ParticleSystem Child(GameObject root, string name, Material mat, int tilesX, int tilesY,
                                float lifetime, float size, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        var ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = size;
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 200;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)1) });

        var sh = ps.shape; sh.enabled = false;

        var ts = ps.textureSheetAnimation;
        ts.enabled = true;
        ts.mode = ParticleSystemAnimationMode.Grid;
        ts.numTilesX = tilesX;
        ts.numTilesY = tilesY;
        ts.animation = ParticleSystemAnimationType.WholeSheet;
        ts.frameOverTime = new PSMinMax(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
        ts.cycleCount = 1;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.alignment = ParticleSystemRenderSpace.View;
        r.sortingOrder = sortingOrder;
        r.maxParticleSize = 5f;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    static void Burst(ParticleSystem ps, float time, int count, float time2 = -1f, int count2 = 0)
    {
        var em = ps.emission;
        em.SetBursts(time2 < 0f
            ? new[] { new ParticleSystem.Burst(time, (short)count) }
            : new[] { new ParticleSystem.Burst(time, (short)count), new ParticleSystem.Burst(time2, (short)count2) });
    }

    static void Loop(ParticleSystem ps, float duration)
    {
        var main = ps.main;
        main.duration = duration;
        main.loop = true;
        main.prewarm = false;
    }

    static void RandomRotation(ParticleSystem ps)
    {
        var main = ps.main;
        main.startRotation = new PSMinMax(0f, Mathf.PI * 2f);
    }

    static void Size3D(ParticleSystem ps, float x, float y)
    {
        var main = ps.main;
        main.startSize3D = true;
        main.startSizeX = x;
        main.startSizeY = y;
        main.startSizeZ = 1f;
    }

    static void Circle(ParticleSystem ps, float radius)
    {
        var sh = ps.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = radius;
        sh.radiusThickness = 1f;
    }

    static void Box(ParticleSystem ps, float x, float y)
    {
        var sh = ps.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(x, y, 0.1f);
    }

    static void Dampen(ParticleSystem ps, float dampen)
    {
        var lv = ps.limitVelocityOverLifetime;
        lv.enabled = true;
        lv.limit = 0.3f;
        lv.dampen = dampen;
    }

    static void Fade(ParticleSystem ps, float fadeInEnd, float fadeOutStart)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeInEnd),
                new GradientAlphaKey(1f, fadeOutStart), new GradientAlphaKey(0f, 1f)
            });
        col.color = g;
    }

    static GameObject SavePrefab(GameObject root)
    {
        var path = $"{PrefabDir}/{root.name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    static void FixTextureImports()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti && MyFXTexturePostprocessor.Apply(ti))
                ti.SaveAndReimport();
        }
    }

    static Material Mat(string name, string texture, bool additive)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{texture}.png");
        if (tex == null) throw new FileNotFoundException($"Missing texture {TexDir}/{texture}.png");

        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) throw new Exception("URP Particles/Unlit shader not found.");

        var path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else m.shader = shader;

        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);                  // Transparent
        m.SetFloat("_Blend", additive ? 2f : 0f);    // 2 = Additive, 0 = Alpha
        m.SetFloat("_ColorMode", 0f);                // Multiply vertex color
        m.SetFloat("_Cull", 0f);                     // Two sided
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
        TryUrpKeywordSetup(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Lets URP's own material GUI code finish keyword setup when available.</summary>
    static void TryUrpKeywordSetup(Material m)
    {
        try
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("UnityEditor.BaseShaderGUI", false))
                .FirstOrDefault(t => t != null);
            var method = type?.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .FirstOrDefault(x => x.Name == "SetMaterialKeywords" && x.GetParameters().Length == 3);
            method?.Invoke(null, new object[] { m, null, null });
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MyFX] URP keyword setup skipped: " + e.Message);
        }
    }

    static void BuildDemoScene(GameObject[] prefabs)
    {
        var previousActive = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.07f, 0.11f);
            cam.fieldOfView = 50f;
            camGo.transform.position = new Vector3(0f, 0f, -12f);

            var spawnerGo = new GameObject("FX Demo Spawner");
            var spawner = spawnerGo.AddComponent<FXDemoSpawner>();
            spawner.effects = prefabs;

            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        finally
        {
            if (previousActive.IsValid()) SceneManager.SetActiveScene(previousActive);
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
