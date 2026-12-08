// The new characters' face normals at import (docs/18 decision 5, 2026-11-06): the user's previous
// FelixOldStableFaceNormals / FelixStableFaceNormals, for our FBX names instead of Felix_Rigged.fbx: for
// Assets/02_Characters/<Name>/Models/SK_<Name>.fbx (an NPC: Assets/02_Characters/NPC/<ID>/Models/SK_<ID>.fbx, docs/20,
// 2026-11-09) and its <Name>_Body renderer, the blend shapes keep their vertex deltas but lose their normal and tangent
// deltas on the skin and neck faces (materials named *Skin* or *Neck*), except Face Off, so expressions do not change
// the toon shading of the face. Import with Blend Shape Normals = Calculate. The team game project keeps the same
// files under Assets/InGameAnimation/Characters/<Name>/ (docs/26, 2026-11-12).
// 2026-11-26 (game project copy 261125, Anim02 r3): the NPCs there live under Characters/NPCs/ (with an s), which the
// old pattern missed, so their blend shapes kept Unity's calculated normal deltas on every vertex: one eyeBlinkLeft
// turned OfficeWorker_1's clothing normals by 48 deg on average, and with CharacterFaceDriver holding an expression his
// shirt and hands looked shiny. For NPC models every skinned mesh now also loses the normal and tangent deltas of the
// vertices a blend shape does not move (Emilia is unchanged).
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
public class CharacterStableFaceNormals : AssetPostprocessor
{
    static readonly Regex Model = new Regex(@"^Assets/(?:02_Characters|InGameAnimation/Characters)/(?:NPCs?/)?(\w+)/Models/SK_\1\.fbx$");
    const float Still = 1e-12f;   // squared metres: a vertex the blend shape does not move
    // Bump when the processing changes, so Unity reimports the models on every machine after a sync
    // (1: 2026-11-26, NPCs/ pattern and still-vertex normals).
    public override uint GetVersion() => 1;
    void OnPostprocessModel(GameObject root)
    {
        var m0 = Model.Match(assetPath);
        if (!m0.Success) return;
        string body = m0.Groups[1].Value + "_Body";
        bool npc = assetPath.Contains("/NPC/") || assetPath.Contains("/NPCs/");
        foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            bool isBody = r.name == body;
            if (!isBody && !npc) continue;
            var m = r.sharedMesh; var skin = new HashSet<int>();
            if (m == null || m.blendShapeCount == 0) continue;
            if (isBody)
            for (int s = 0; s < m.subMeshCount; s++)
                if (s < r.sharedMaterials.Length && r.sharedMaterials[s] && (r.sharedMaterials[s].name.Contains("Skin") || r.sharedMaterials[s].name.Contains("Neck")))
                    foreach (int v in m.GetTriangles(s)) skin.Add(v);
            var names = new List<string>(); var ws = new List<float>(); var vs = new List<Vector3[]>(); var ns = new List<Vector3[]>(); var ts = new List<Vector3[]>();
            for (int i = 0; i < m.blendShapeCount; i++)
                for (int j = 0; j < m.GetBlendShapeFrameCount(i); j++)
                {
                    string n = m.GetBlendShapeName(i); var v = new Vector3[m.vertexCount]; var dn = new Vector3[m.vertexCount]; var dt = new Vector3[m.vertexCount];
                    m.GetBlendShapeFrameVertices(i, j, v, dn, dt);
                    if (n != "Face Off") foreach (int k in skin) { dn[k] = Vector3.zero; dt[k] = Vector3.zero; }
                    if (npc) for (int k = 0; k < v.Length; k++) if (v[k].sqrMagnitude <= Still) { dn[k] = Vector3.zero; dt[k] = Vector3.zero; }
                    names.Add(n); ws.Add(m.GetBlendShapeFrameWeight(i, j)); vs.Add(v); ns.Add(dn); ts.Add(dt);
                }
            m.ClearBlendShapes();
            for (int i = 0; i < names.Count; i++) m.AddBlendShapeFrame(names[i], ws[i], vs[i], ns[i], ts[i]);
        }
    }
}
