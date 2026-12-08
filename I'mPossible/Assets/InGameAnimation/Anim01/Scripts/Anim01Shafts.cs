// Anim01 (docs/shots/anim01.md §14, 2026-11-13): soft light shafts through the office's two arched windows, along the
// sun. Each window gets crossed sheets (three spanned by the window's width and the light, three by its height and the
// light), drawn with Anim01/LightShaft. Anim01Look calls Set() with the sun's direction, colour and the keyed strength;
// the meshes are rebuilt only when the direction changes and are not saved with the scene.
using UnityEngine;

[ExecuteAlways]
public sealed class Anim01Shafts : MonoBehaviour
{
    [System.Serializable]
    public struct Opening
    {
        public Vector3 centre;                // the middle of the opening, just inside the room
        public Vector3 across, up;            // unit axes of the opening (width, height)
        public float halfAcross, halfUp;      // half sizes (m)
    }

    public Opening[] openings = new Opening[0];
    public Material material;
    [Tooltip("Longest a sheet gets along the light (m); a sheet also stops a little past the floor.")] public float maxLength = 9f;
    [Tooltip("Where the sheets sit across an opening, as a fraction of the half size.")] public float[] spread = { -0.55f, 0f, 0.55f };
    [SerializeField] MeshRenderer[] renderers = new MeshRenderer[0];
    [SerializeField] MeshFilter[] filters = new MeshFilter[0];

    Vector3 lastDir;
    MaterialPropertyBlock block;
    static readonly int ColorId = Shader.PropertyToID("_Color");

    /// <summary>Makes one child renderer per opening (the build script calls this once).</summary>
    public void Build()
    {
        for (int i = transform.childCount - 1; i >= 0; i--) DestroyImmediate(transform.GetChild(i).gameObject);
        renderers = new MeshRenderer[openings.Length]; filters = new MeshFilter[openings.Length];
        for (int i = 0; i < openings.Length; i++)
        {
            var go = new GameObject("Shaft_" + (i + 1));
            go.transform.SetParent(transform, false);
            filters[i] = go.AddComponent<MeshFilter>();
            renderers[i] = go.AddComponent<MeshRenderer>();
            renderers[i].sharedMaterial = material;
            renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderers[i].receiveShadows = false;
            renderers[i].lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderers[i].reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            renderers[i].enabled = false;
        }
        lastDir = Vector3.zero;
    }

    /// <summary>dir: the sun's forward (world); colour: the sun's colour; strength 0 hides the shafts.</summary>
    public void Set(Vector3 dir, Color colour, float strength)
    {
        bool on = strength > 0.002f && dir.y < -0.05f && material != null;
        for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = on;
        if (!on) return;
        dir.Normalize();
        if ((dir - lastDir).sqrMagnitude > 1e-10f || NeedsMesh()) { for (int i = 0; i < openings.Length && i < filters.Length; i++) Rebuild(i, dir); lastDir = dir; }
        if (block == null) block = new MaterialPropertyBlock();
        block.SetColor(ColorId, new Color(colour.r, colour.g, colour.b, strength));
        for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].SetPropertyBlock(block);
    }

    bool NeedsMesh()
    {
        for (int i = 0; i < filters.Length; i++) if (filters[i] != null && filters[i].sharedMesh == null) return true;
        return false;
    }

    void Rebuild(int k, Vector3 dir)
    {
        var o = openings[k]; var f = filters[k]; if (f == null) return;
        var mesh = f.sharedMesh;
        if (mesh == null) { mesh = new Mesh { name = "Anim01_Shaft_" + (k + 1), hideFlags = HideFlags.DontSave }; f.sharedMesh = mesh; }
        int sheets = spread.Length * 2;
        var v = new Vector3[sheets * 4]; var n = new Vector3[sheets * 4]; var uv = new Vector2[sheets * 4]; var tri = new int[sheets * 6];
        var toLocal = transform.worldToLocalMatrix;
        int s = 0;
        for (int pass = 0; pass < 2; pass++)
            foreach (float t in spread)
            {
                // pass 0: sheets spanned by the width and the light, stacked over the height; pass 1: by the height, side by side
                Vector3 axis = pass == 0 ? o.across : o.up; float half = pass == 0 ? o.halfAcross : o.halfUp;
                Vector3 offset = pass == 0 ? o.up * (t * o.halfUp) : o.across * (t * o.halfAcross);
                Vector3 a = o.centre + offset - axis * half, b = o.centre + offset + axis * half;
                float top = Mathf.Max(a.y, b.y);
                float len = Mathf.Min(maxLength, top / Mathf.Max(0.05f, -dir.y) + 0.3f);
                Vector3 nrm = Vector3.Cross(axis, dir).normalized;
                int i0 = s * 4;
                v[i0] = toLocal.MultiplyPoint3x4(a); v[i0 + 1] = toLocal.MultiplyPoint3x4(b);
                v[i0 + 2] = toLocal.MultiplyPoint3x4(b + dir * len); v[i0 + 3] = toLocal.MultiplyPoint3x4(a + dir * len);
                var nl = toLocal.MultiplyVector(nrm).normalized; n[i0] = n[i0 + 1] = n[i0 + 2] = n[i0 + 3] = nl;
                uv[i0] = new Vector2(0, 0); uv[i0 + 1] = new Vector2(1, 0); uv[i0 + 2] = new Vector2(1, 1); uv[i0 + 3] = new Vector2(0, 1);
                int j = s * 6; tri[j] = i0; tri[j + 1] = i0 + 1; tri[j + 2] = i0 + 2; tri[j + 3] = i0; tri[j + 4] = i0 + 2; tri[j + 5] = i0 + 3;
                s++;
            }
        mesh.Clear(); mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.triangles = tri; mesh.RecalculateBounds();
    }

    void OnDisable() { for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = false; }
}
