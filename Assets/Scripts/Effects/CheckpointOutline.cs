using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 오브젝트에 은은하게 숨 쉬듯 빛나는 외곽선을 붙인다. (셰이더: Resources/SerenityGlowOutline)
/// 체크포인트 침대처럼 "여기를 눌러야 끝난다"를 알려야 하는 오브젝트용.
///
/// CheckpointBookTrigger가 있으면 자동으로 붙는다. 값을 바꾸고 싶으면 이 컴포넌트를 직접 추가해 조절.
///
/// 렌더러마다 외곽선 전용 자식 오브젝트를 만들고, 메쉬 복사본의 UV3에 "부드러운 법선"
/// (같은 위치 정점들의 법선 평균)을 넣는다. 각진 모델도 모서리에서 외곽선이 끊기지 않는다.
/// </summary>
[DisallowMultipleComponent]
public class CheckpointOutline : MonoBehaviour
{
    [ColorUsage(true, true)]
    [SerializeField] private Color color = new Color(1f, 0.8f, 0.5f, 0.75f);
    [Tooltip("두께 (화면 기준, 거리와 상관없이 비슷하게 보임)")]
    [Range(0f, 0.01f)] [SerializeField] private float width = 0.0025f;
    [Range(0f, 3f)] [SerializeField] private float intensity = 1.1f;
    [Tooltip("1초에 몇 번 밝아졌다 어두워지는지")]
    [Range(0f, 3f)] [SerializeField] private float pulseSpeed = 0.6f;
    [Tooltip("가장 어두울 때의 밝기 (0~1)")]
    [Range(0f, 1f)] [SerializeField] private float pulseMin = 0.3f;

    /// <summary>CheckpointBookTrigger가 자동으로 붙인 것인지 (직접 붙인 컴포넌트가 있으면 이건 지워짐)</summary>
    [System.NonSerialized] public bool autoAdded;

    private const string ShaderPath = "SerenityGlowOutline";
    private static readonly Dictionary<Mesh, Mesh> smoothCache = new Dictionary<Mesh, Mesh>();

    private Material material;
    private readonly List<GameObject> outlines = new List<GameObject>();

    private void Start()
    {
        // 직접 붙인 외곽선이 같은 오브젝트 묶음에 있으면 자동으로 붙은 쪽은 없앰 (두 겹으로 두꺼워지지 않게)
        foreach (var other in transform.root.GetComponentsInChildren<CheckpointOutline>(true))
        {
            if (other == this) continue;
            if (autoAdded && !other.autoAdded) { Destroy(this); return; }
            if (!autoAdded && other.autoAdded) Destroy(other);
        }

        var shader = Resources.Load<Shader>(ShaderPath);
        if (shader == null) { Debug.LogWarning("[CheckpointOutline] 외곽선 셰이더를 찾을 수 없습니다: Resources/" + ShaderPath); return; }

        material = new Material(shader) { name = "GlowOutline (runtime)" };
        ApplySettings();

        foreach (var mf in GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null || !mf.TryGetComponent<MeshRenderer>(out var src) || !src.enabled) continue;
            CreateOutline(mf.transform, mf.sharedMesh);
        }
    }

    private void OnValidate()
    {
        if (material != null) ApplySettings();
    }

#if UNITY_EDITOR
    // 플레이 중 인스펙터에서 값을 바꾸면 바로 보이게 (빌드에는 포함 안 됨)
    private void Update()
    {
        if (material != null) ApplySettings();
    }
#endif

    private void ApplySettings()
    {
        material.SetColor("_Color", color);
        material.SetFloat("_Width", width);
        material.SetFloat("_Intensity", intensity);
        material.SetFloat("_PulseSpeed", pulseSpeed);
        material.SetFloat("_PulseMin", pulseMin);
    }

    private void CreateOutline(Transform parent, Mesh mesh)
    {
        var go = new GameObject("GlowOutline");
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);

        var outlineMesh = GetSmoothMesh(mesh);
        go.AddComponent<MeshFilter>().sharedMesh = outlineMesh;
        var r = go.AddComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        var mats = new Material[outlineMesh.subMeshCount];
        for (int i = 0; i < mats.Length; i++) mats[i] = material;
        r.sharedMaterials = mats;
        outlines.Add(go);
    }

    /// <summary>부드러운 법선을 UV3에 넣은 메쉬 복사본. 읽기 불가 메쉬는 원본 그대로 (원래 법선으로 부풀림)</summary>
    private static Mesh GetSmoothMesh(Mesh mesh)
    {
        if (!mesh.isReadable) return mesh;
        if (smoothCache.TryGetValue(mesh, out var cached) && cached != null) return cached;

        var copy = Instantiate(mesh);
        copy.name = mesh.name + " (outline)";
        var verts = mesh.vertices;
        var normals = mesh.normals;
        if (normals == null || normals.Length != verts.Length) { smoothCache[mesh] = copy; return copy; }

        // 같은 위치(0.1mm 단위)의 정점끼리 법선을 더해 평균
        var sum = new Dictionary<Vector3Int, Vector3>();
        Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.y * 10000f), Mathf.RoundToInt(p.z * 10000f));
        for (int i = 0; i < verts.Length; i++)
        {
            var k = Key(verts[i]);
            sum[k] = sum.TryGetValue(k, out var s) ? s + normals[i] : normals[i];
        }
        var smooth = new List<Vector3>(verts.Length);
        for (int i = 0; i < verts.Length; i++)
        {
            var n = sum[Key(verts[i])];
            smooth.Add(n.sqrMagnitude > 1e-8f ? n.normalized : normals[i]);
        }
        copy.SetUVs(3, smooth);
        smoothCache[mesh] = copy;
        return copy;
    }

    private void OnEnable()
    {
        foreach (var o in outlines) if (o != null) o.SetActive(true);
    }

    private void OnDisable()
    {
        foreach (var o in outlines) if (o != null) o.SetActive(false);
    }

    private void OnDestroy()
    {
        foreach (var o in outlines) if (o != null) Destroy(o);
        if (material != null) Destroy(material);
    }
}
