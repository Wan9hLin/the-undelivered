// Builds an outline mesh for ImPossible/Outline from a character's skinned mesh (docs/18 decision 5, 2026-11-06), the
// way the user's previous outline meshes were made (measured on Felix_Female_Coat_Toggle_OutlineMesh.asset): a copy of
// the mesh (same vertices, bone weights, bind poses and blend shapes, so CharacterOutlineFollow can copy the weights by
// index) with
// - normals averaged over the vertices at one place (the hull does not crack at hard edges or UV seams);
// - colour rgb = the rest position in the character's 1 m source frame: r = x + 0.5, g = height, b = depth + 0.5 with
//   depth > 0 in front (`toFrame` maps the mesh's own axes and real size into that frame);
// - colour alpha = the outline width factor, taken from a reference outline mesh (the user's previous one of the same
//   character) at the nearest vertex of the same material kind (Clothing, Hair, Neck, Skin) within maxDistance in that
//   frame, else 1; without a reference every alpha is 1.
// Call from an editor script or UnityMCP execute_code; an existing asset is refilled in place (its GUID kept).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class CharacterOutlineBuilder
{
    static readonly string[] Kinds = { "Clothing", "Hair", "Neck", "Skin", "Bag" };

    static string KindOf(Material m)
    {
        if (!m) return "";
        if (m.name.Contains("Wig")) return "Hair";             // an NPC's wig (docs/20 §00-7) takes the hair's widths
        foreach (var k in Kinds) if (m.name.Contains(k)) return k;
        return m.name;
    }

    static string[] VertexKinds(Mesh mesh, Material[] mats)
    {
        var kinds = new string[mesh.vertexCount];
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            string k = s < mats.Length ? KindOf(mats[s]) : "";
            foreach (int v in mesh.GetTriangles(s)) kinds[v] = k;
        }
        return kinds;
    }

    // every vertex attribute, the bones and the blend shapes of `from` into `to` (2026-11-06: EditorUtility.CopySerialized
    // into an existing asset left it without readable colours and normals, and a renderer stopped drawing when the vertex
    // count changed; filling the existing asset through the Mesh API keeps its GUID and its data whole)
    static void Fill(Mesh to, Mesh from, Vector3[] normals, Color[] colors)
    {
        to.Clear();
        to.indexFormat = from.indexFormat;
        to.vertices = from.vertices;
        to.normals = normals;
        if (from.tangents.Length == from.vertexCount) to.tangents = from.tangents;
        to.colors = colors;
        for (int ch = 0; ch < 8; ch++) { var uv = new List<Vector2>(); from.GetUVs(ch, uv); if (uv.Count == from.vertexCount) to.SetUVs(ch, uv); }
        to.bindposes = from.bindposes;
        to.SetBoneWeights(from.GetBonesPerVertex(), from.GetAllBoneWeights());
        to.subMeshCount = from.subMeshCount;
        for (int s = 0; s < from.subMeshCount; s++) to.SetIndices(from.GetIndices(s), from.GetTopology(s), s);
        var dv = new Vector3[from.vertexCount]; var dn = new Vector3[from.vertexCount]; var dt = new Vector3[from.vertexCount];
        for (int i = 0; i < from.blendShapeCount; i++)
            for (int j = 0; j < from.GetBlendShapeFrameCount(i); j++)
            {
                from.GetBlendShapeFrameVertices(i, j, dv, dn, dt);
                to.AddBlendShapeFrame(from.GetBlendShapeName(i), from.GetBlendShapeFrameWeight(i, j), dv, dn, dt);
            }
        to.RecalculateBounds();
    }

    public static string Build(SkinnedMeshRenderer source, Matrix4x4 toFrame, Mesh reference, Material[] referenceMaterials,
                               Matrix4x4 referenceToFrame, float maxDistance, string path)
    {
        var src = source.sharedMesh;
        var v = src.vertices;
        // normals: one per place
        var n = src.normals;
        var groups = new Dictionary<Vector3Int, Vector3>();
        System.Func<Vector3, Vector3Int> key = p => new Vector3Int(Mathf.RoundToInt(p.x * 1e5f), Mathf.RoundToInt(p.y * 1e5f), Mathf.RoundToInt(p.z * 1e5f));
        for (int i = 0; i < v.Length; i++) { var k = key(v[i]); Vector3 s; groups.TryGetValue(k, out s); groups[k] = s + n[i]; }
        var nn = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++) nn[i] = groups[key(v[i])].normalized;
        // colours: rest position in the 1 m frame, alpha from the reference
        var kinds = VertexKinds(src, source.sharedMaterials);
        Vector3[] rv = null; string[] rk = null; Color[] rc = null;
        if (reference)
        {
            var r0 = reference.vertices; rv = new Vector3[r0.Length];
            for (int i = 0; i < r0.Length; i++) rv[i] = referenceToFrame.MultiplyPoint3x4(r0[i]);
            rk = VertexKinds(reference, referenceMaterials); rc = reference.colors;
        }
        var col = new Color[v.Length];
        int fromRef = 0, sameKind = 0, zero = 0;
        float d2max = maxDistance * maxDistance;
        for (int i = 0; i < v.Length; i++)
        {
            var f = toFrame.MultiplyPoint3x4(v[i]);
            float a = 1f;
            if (rv != null)
            {
                int best = -1, bestAny = -1; float bd = d2max, ba = d2max;
                for (int j = 0; j < rv.Length; j++)
                {
                    float d = (rv[j] - f).sqrMagnitude;
                    if (d < ba) { ba = d; bestAny = j; }
                    if (d < bd && rk[j] == kinds[i]) { bd = d; best = j; }
                }
                int use = best >= 0 ? best : bestAny;
                if (use >= 0) { a = rc[use].a; fromRef++; if (best >= 0) sameKind++; }
            }
            if (a < 0.01f) zero++;
            col[i] = new Color(f.x + 0.5f, f.y, f.z + 0.5f, a);
        }
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool fresh = mesh == null;
        if (fresh) mesh = new Mesh();
        mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
        Fill(mesh, src, nn, col);
        if (fresh) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();
        return path + ": verts " + v.Length + ", blend shapes " + src.blendShapeCount + ", alpha from the reference " + fromRef +
               " (same material kind " + sameKind + "), alpha 0 " + zero;
    }
}
