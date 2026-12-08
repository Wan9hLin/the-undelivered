// V02 in the real room: what the game scene does to the cutscene made in CharacterTest on stand-in boxes (docs/shots/v02.md),
// over the whole cutscene at 30 fps in Edit mode (V02GameBuild.PoseAt). Written to docs/checks/ingame/v02_game_unity.json:
//   build     the clip's paths found in the scene
//   cuts      the camera's cut frames (CharacterTest's), and her body's jumps (the insert cheat) on them
//   door      the team's leaf follows the baked turn; fully open it is where the team's PostOfficeDoorPresentation.Open()
//             puts it; r3: it swings shut once she is out of the picture and ends closed (the leaf as it is in the scene)
//   push      her left hand against the real leaf around the push (from 0.23 s before the leaf starts to turn), within 3 cm
//   r3        user 11-14 05:15 and 06:40: 01 never looks at Bodhi's side and nothing stands between its camera and the letter
//             in her hand; the closed smile eyes in 05 (arcs on, lashes off); Bodhi's two twitches in 07 (his finger tips
//             against the resting pose); her right hand against Bodhi's skin in 09; she is upright through 10 until she
//             turns; nothing of her is in the door view's picture any more when the leaf starts to swing shut (rays against
//             the room's meshes)
//   r4        user 11-14 (r4, r4b): 01 is Bodhi's point of view in one take: the camera stays on his eyes, she is not seen
//             before the door opens (rays against the room's meshes and the leaf), the leaf swings INTO the room without
//             touching the room's meshes, the glance is on the middle of the real clock's face, and his hands (01) are out
//             of the picture once his eyes are up
//   meshes    every team mesh her skin (Emilia_Body, Emilia_Bag) or the hand letter comes within 3 cm of: the deepest point
//             (signed by the nearest triangle's face: negative = inside), its time, shot and part
//   feet      her lowest point against the real floor (the floor and anything thin lying on it, such as the rugs), standing,
//             walking and in the inserts apart, with V02Ground's lift
//   letter    the desk letter on the real green blotter
//   clock     the desk clock's hands in shot 06
//   switched  the front row off only in 03 and 09, the hidden team objects off, and after Reload() everything back
//   bodhi     his hands (hands chat's prefabs) on only in their shots, the team's top letter and Return stamp not drawn,
//             where those would come into the picture if drawn (per shot), and his skin against the team's meshes
// Team meshes are read with Mesh.AcquireReadOnlyMeshData (their Read/Write is off; the editor still has the data).
// Run: Begin(); Run(0, 450); Run(450, 900); Run(900, -1); Finish().
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;

public static class V02GameCheck
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    const float NEAR = 0.03f, BLOTTER_TOP = 0.8115f;
    const string LEAF = "PostalOffice_MODELS/Staff_Only_Door/Staff_Door_Model/Staff_Door_ROOT/Wooden_Door";
    static readonly string[] FRONT_ROW = { "box2/boxempty (1)", "box2/boxempty (2)", "box2/boxempty (3)", "box2/Mail_Stack_3 (1)", "box2/Mail_Stack_3 (2)", "box2/Mail_Stack_3 (3)" };

    sealed class Tri { public Vector3 a, b, c, n, lo, hi; }
    sealed class Hit { public float d = 9f; public double t; public string part = ""; public int frames; public Vector3 p; }
    sealed class Rest { public Vector3 leafPos; public Quaternion leafRot, sunRot, hour, minute, second; public float sunI, lampI; public Color sunC, lampC, paintC; public Material bulb; public Dictionary<string, bool> active = new Dictionary<string, bool>(); }

    static Dictionary<Renderer, List<Tri>> cache; static Dictionary<string, Hit> hits; static List<Renderer> obstacles; static List<Tri> floor;
    static Vector3 prevRoot; static int prevShot = -1; static List<string> jumps; static int jumpsOff;
    static List<float> lowest, lowStand, lowWalk, lowIns; static Hit sink, sinkStand, sinkWalk, sinkIns; static float liftLo, liftHi; static float letterMin, letterMax; static int letterFrames; static Vector3 letterXZMin, letterXZMax;
    static float doorErrMm, doorErrDeg; static float endAngle; static float endVsOpenMm, endVsOpenDeg;
    static List<string> pushRows; static float pushMin = 9f; static double pushMinT;
    static List<string> clockRows; static int frontWrong, frontFrames, hideWrong; static int done;
    static Rest rest; static bool[] leftHand; static int frames;
    static int armWrong, armFrames, propsShown; static Dictionary<string, Hit> bodhiHits; static Dictionary<int, int> propsInFrame; static List<Renderer> teamProps; static Dictionary<int, int> armVerts;
    // r3
    static float pushT, openT, closeT0, closeT1, hingeMaxDeg;                      // from the baked hinge: first turn, fully open, starts to close, shut
    static float openVsTeamMm, openVsTeamDeg, endVsClosedMm, endVsClosedDeg; static bool openSeen;
    static int bodhi01; static float bodhiOff01; static int letter01Frames, letter01Blocked; static string letter01By;
    static int smileOn, smileLashShown, smileOffLashHidden; static float smileFrom, smileTo;
    static List<Vector3> tipRest; static List<string> twitchRows; static float tipMaxMm; static float[] twitchPeakMm, twitchPeakT; static int twitchStillFrames; static float twitchStillMaxMm;
    static float hand09Min; static double hand09T; static string hand09Part;
    static float[] upLo, upHi; static float upPitch09;
    static int goneChecked, goneSeenFrames, goneSeenWhileClosing, goneSeenMax; static float goneLastSeenT; static Renderer lastBlocker;
    static readonly Vector3 BODHI_EYE = new Vector3(-1.42f, 1.58f, 3.28f);
    // r4
    static float inT0, inT1, inMinDeg, inMinT;                                      // the entry swing from the baked hinge (negative = into the room)
    static float povOff01, pitch01First, seenFirst01, seenFirstDoor01; static int seenFrames01, seenDoorShut01, seenMax01;
    static float clockOff01, clockOffT01, clockFovAt01, clockFovMin01; static int clockNear01, clockWhole01, clockBlocked01; static string clockBy01;
    static int armPic01; static float armPicLast01; static Dictionary<string, Hit> leafHits; static Dictionary<string, float> leafClosed;

    static string PathOf(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }
    static string F(float v, string f = "F1") { return v.ToString(f, Inv); }
    static string J(Vector3 v, string f = "F3") { return "[" + v.x.ToString(f, Inv) + ", " + v.y.ToString(f, Inv) + ", " + v.z.ToString(f, Inv) + "]"; }

    static List<Tri> TrisOf(MeshFilter mf)
    {
        var list = new List<Tri>(); var m = mf != null ? mf.sharedMesh : null; if (m == null) return list;
        var M = mf.transform.localToWorldMatrix; bool flip = M.determinant < 0f;
        using (var arr = Mesh.AcquireReadOnlyMeshData(m))
        {
            var md = arr[0]; var v = new NativeArray<Vector3>(md.vertexCount, Allocator.Temp); md.GetVertices(v);
            for (int s = 0; s < md.subMeshCount; s++)
            {
                var sm = md.GetSubMesh(s); if (sm.topology != MeshTopology.Triangles) continue;
                var idx = new NativeArray<int>(sm.indexCount, Allocator.Temp); md.GetIndices(idx, s);
                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(v[idx[i]]), b = M.MultiplyPoint3x4(v[idx[i + 1]]), c = M.MultiplyPoint3x4(v[idx[i + 2]]);
                    var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-14f) continue; n.Normalize(); if (flip) n = -n;
                    list.Add(new Tri { a = a, b = b, c = c, n = n, lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c)) });
                }
                idx.Dispose();
            }
            v.Dispose();
        }
        return list;
    }

    static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0f && d2 <= 0f) return a;
        Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0f && d4 <= d3) return b;
        float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) { float v = d1 / (d1 - d3); return a + v * ab; }
        Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0f && d5 <= d6) return c;
        float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) { float w = d2 / (d2 - d6); return a + w * ac; }
        float va = d3 * d6 - d5 * d4; if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) { float w = (d4 - d3) / ((d4 - d3) + (d5 - d6)); return b + w * (c - b); }
        float denom = 1f / (va + vb + vc); float vv = vb * denom, ww = vc * denom; return a + ab * vv + ac * ww;
    }

    /// <summary>Signed distance from p to the mesh (nearest triangle's face decides the side), looking only within maxD.</summary>
    static float Signed(Vector3 p, List<Tri> tris, float maxD)
    {
        float best = maxD * maxD, sign = 1f; bool any = false;
        foreach (var t in tris)
        {
            if (p.x < t.lo.x - maxD || p.x > t.hi.x + maxD || p.y < t.lo.y - maxD || p.y > t.hi.y + maxD || p.z < t.lo.z - maxD || p.z > t.hi.z + maxD) continue;
            var q = Closest(p, t.a, t.b, t.c); float d2 = (p - q).sqrMagnitude;
            if (d2 < best) { best = d2; sign = Vector3.Dot(p - q, t.n) >= 0f ? 1f : -1f; any = true; }
        }
        return any ? sign * Mathf.Sqrt(best) : 9f;
    }

    static List<Tri> TrisOf(Renderer r, bool moving)
    {
        List<Tri> l; if (!moving && cache.TryGetValue(r, out l)) return l;
        l = TrisOf(r.GetComponent<MeshFilter>()); if (!moving) cache[r] = l; return l;
    }

    /// <summary>Does a team mesh stand between a and b (the last 3 cm before b left out)? The leaf's triangles are read
    /// fresh (it moves); the mesh that blocked last is tried first.</summary>
    static bool Blocked(Vector3 a, Vector3 b, List<Renderer> moving, out Renderer by)
    {
        by = null; Vector3 dir = b - a; float len = dir.magnitude; if (len < 0.05f) return false; dir /= len; float max = len - 0.03f; var ray = new Ray(a, dir);
        if (lastBlocker != null && lastBlocker.enabled && !lastBlocker.forceRenderingOff && lastBlocker.gameObject.activeInHierarchy && RayHits(ray, max, TrisOf(lastBlocker, moving.Contains(lastBlocker)))) { by = lastBlocker; return true; }
        foreach (var r in obstacles)
        {
            if (r == null || r == lastBlocker || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
            float bd; if (!r.bounds.IntersectRay(ray, out bd) || bd > max) continue;
            if (RayHits(ray, max, TrisOf(r, moving.Contains(r)))) { lastBlocker = r; by = r; return true; }
        }
        return false;
    }

    static bool RayHits(Ray ray, float max, List<Tri> tris)
    {
        Vector3 o = ray.origin, dr = ray.direction, end = o + dr * max, lo = Vector3.Min(o, end), hi = Vector3.Max(o, end);
        foreach (var t in tris)
        {
            if (t.hi.x < lo.x || t.lo.x > hi.x || t.hi.y < lo.y || t.lo.y > hi.y || t.hi.z < lo.z || t.lo.z > hi.z) continue;
            Vector3 e1 = t.b - t.a, e2 = t.c - t.a, pv = Vector3.Cross(dr, e2); float det = Vector3.Dot(e1, pv); if (det > -1e-9f && det < 1e-9f) continue;
            float inv = 1f / det; Vector3 tv = o - t.a; float u = Vector3.Dot(tv, pv) * inv; if (u < 0f || u > 1f) continue;
            Vector3 qv = Vector3.Cross(tv, e1); float v = Vector3.Dot(dr, qv) * inv; if (v < 0f || u + v > 1f) continue;
            float dist = Vector3.Dot(e2, qv) * inv; if (dist > 0.02f && dist < max) return true;
        }
        return false;
    }

    static Rest Capture()
    {
        var x = new Rest();
        var leaf = V02GameBuild.Path(LEAF); x.leafPos = leaf.position; x.leafRot = leaf.rotation;
        Light sun = null, lamp = null;
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { if (l.name == "Directional Light") sun = l; if (l.name == "Point Light") lamp = l; }
        x.sunRot = sun.transform.rotation; x.sunI = sun.intensity; x.sunC = sun.color; x.lampI = lamp.intensity; x.lampC = lamp.color;
        var paint = V02GameBuild.Path("PostalOffice_MODELS/Golden Sunset Over a Tuscan Town_0"); x.paintC = paint.GetComponent<SpriteRenderer>().color;
        const string CL = "H3 Chapter Flow/Clock/QuartzClock_FBX/";
        x.hour = V02GameBuild.Path(CL + "HourArm").localRotation; x.minute = V02GameBuild.Path(CL + "MinuteArm").localRotation; x.second = V02GameBuild.Path(CL + "SeecondArm").localRotation;
        var lampR = V02GameBuild.Path("PostalOffice_MODELS/Desk_lamp_01/default").GetComponent<Renderer>(); foreach (var m in lampR.sharedMaterials) if (m != null && (m.name.StartsWith("FFEB3B") || m.name.Contains("Bulb"))) x.bulb = m;
        foreach (var h in V02GameBuild.HIDE) { var t = V02GameBuild.Path(h); if (t != null) x.active[h] = t.gameObject.activeSelf; }
        foreach (var h in FRONT_ROW) { var t = V02GameBuild.Path(h); if (t != null) x.active[h] = t.gameObject.activeSelf; }
        foreach (var h in new[] { "Anim01", "V01", "V02" }) { var t = V02GameBuild.Path(h); if (t != null) x.active[h] = t.gameObject.activeSelf; }
        return x;
    }

    public static string Begin()
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        V02GameBuild.Reload(); rest = Capture();
        cache = new Dictionary<Renderer, List<Tri>>(); hits = new Dictionary<string, Hit>(); lowest = new List<float>(); sink = new Hit();
        lowStand = new List<float>(); lowWalk = new List<float>(); lowIns = new List<float>(); sinkStand = new Hit(); sinkWalk = new Hit(); sinkIns = new Hit(); liftLo = 9f; liftHi = -9f;
        prevShot = -1; jumps = new List<string>(); jumpsOff = 0;
        letterMin = 9f; letterMax = -9f; letterFrames = 0; letterXZMin = Vector3.one * 99f; letterXZMax = -Vector3.one * 99f;
        doorErrMm = 0f; doorErrDeg = 0f; pushRows = new List<string>(); pushMin = 9f; clockRows = new List<string>(); frontWrong = 0; frontFrames = 0; hideWrong = 0; done = 0;
        frames = V02GameBuild.Frames;
        armWrong = 0; armFrames = 0; propsShown = 0; bodhiHits = new Dictionary<string, Hit>(); propsInFrame = new Dictionary<int, int>(); armVerts = new Dictionary<int, int>();
        teamProps = new List<Renderer>(); foreach (var p in V02GameBuild.TEAM_PROPS) { var t = V02GameBuild.Path(p); if (t != null) teamProps.AddRange(t.GetComponents<Renderer>()); }
        // r3: the door's times from the baked hinge (a turn about its local y)
        {
            inT0 = -1f; inT1 = -1f; inMinDeg = 0f; inMinT = -1f;
            povOff01 = 0f; pitch01First = 0f; seenFirst01 = -1f; seenFirstDoor01 = 0f; seenFrames01 = 0; seenDoorShut01 = 0; seenMax01 = 0;
            clockOff01 = 999f; clockOffT01 = -1f; clockFovAt01 = 0f; clockFovMin01 = 999f; clockNear01 = 0; clockWhole01 = 0; clockBlocked01 = 0; clockBy01 = "";
            armPic01 = 0; armPicLast01 = -1f; leafHits = new Dictionary<string, Hit>(); leafClosed = new Dictionary<string, float>();
            pushT = -1f; openT = -1f; closeT0 = -1f; closeT1 = -1f; hingeMaxDeg = 0f; openSeen = false; openVsTeamMm = -1f; openVsTeamDeg = -1f; endVsClosedMm = -1f; endVsClosedDeg = -1f;
            var bclip = AssetDatabase.LoadAssetAtPath<AnimationClip>(V02GameBuild.BAKE); AnimationCurve hy = null, hw = null;
            foreach (var b in AnimationUtility.GetCurveBindings(bclip)) if (b.path == "Door/PR_DoorHinge") { if (b.propertyName == "m_LocalRotation.y") hy = AnimationUtility.GetEditorCurve(bclip, b); if (b.propertyName == "m_LocalRotation.w") hw = AnimationUtility.GetEditorCurve(bclip, b); }
            if (hy != null)
            {
                var ang = new float[frames + 1];
                for (int f = 0; f <= frames; f++) { float a = 2f * Mathf.Atan2(hy.Evaluate(f / 30f), hw != null ? hw.Evaluate(f / 30f) : 1f) * Mathf.Rad2Deg; while (a > 180f) a -= 360f; while (a < -180f) a += 360f; ang[f] = Mathf.Max(0f, a); hingeMaxDeg = Mathf.Max(hingeMaxDeg, ang[f]); if (a < -0.05f) { if (inT0 < 0f) inT0 = f / 30f; inT1 = (f + 1) / 30f; if (a < inMinDeg) { inMinDeg = a; inMinT = f / 30f; } } }
                for (int f = 0; f <= frames; f++)
                {
                    if (pushT < 0f && ang[f] > 0.05f) pushT = f / 30f;
                    if (openT < 0f && ang[f] > hingeMaxDeg - 0.05f) openT = f / 30f;
                    if (openT >= 0f && closeT0 < 0f && ang[f] < hingeMaxDeg - 0.05f) closeT0 = (f - 1) / 30f;
                    if (closeT0 >= 0f && closeT1 < 0f && ang[f] < 0.05f) closeT1 = f / 30f;
                }
            }
            bodhi01 = 0; bodhiOff01 = 999f; letter01Frames = 0; letter01Blocked = 0; letter01By = "";
            smileOn = 0; smileLashShown = 0; smileOffLashHidden = 0; smileFrom = -1f; smileTo = -1f;
            tipRest = null; twitchRows = new List<string>(); tipMaxMm = 0f; twitchPeakMm = new float[2]; twitchPeakT = new float[2]; twitchStillFrames = 0; twitchStillMaxMm = 0f;
            hand09Min = 9f; hand09T = 0; hand09Part = "";
            upLo = new[] { 999f, 999f, 999f, 999f }; upHi = new[] { -999f, -999f, -999f, -999f }; upPitch09 = -1f;
            goneChecked = 0; goneSeenFrames = 0; goneSeenWhileClosing = 0; goneSeenMax = 0; goneLastSeenT = -1f; lastBlocker = null;
        }
        // the scene's meshes that can stand in her way (not ours, not thin things lying on the floor: those are the floor,
        // not the team's letter and stamp V02 does not draw)
        obstacles = new List<Renderer>(); floor = new List<Tri>(); var root = V02GameBuild.Find(V02GameBuild.ROOT).transform;
        // r6: the desk things (Bodhi's cup, the crane on its lid, the landed letters: copies of Anim01's) are ours but stand in
        // the room like the team's meshes, so they count
        var deskThings = root.Find("DeskThings");
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if ((r.transform.IsChildOf(root) && !(deskThings != null && r.transform.IsChildOf(deskThings))) || r.GetComponent<MeshFilter>() == null || r.GetComponent<TMPro.TMP_Text>() != null || teamProps.Contains(r)) continue;
            var b = r.bounds; bool flat = b.max.y < 0.08f && b.size.y < 0.08f && (b.size.x > 0.4f || b.size.z > 0.4f);
            if (flat) { if (r.enabled && r.gameObject.activeInHierarchy) floor.AddRange(TrisOf(r.GetComponent<MeshFilter>())); }
            else obstacles.Add(r);
        }
        // her left hand's vertices (dominant bone under the left wrist)
        var body = root.Find("Emilia").GetComponentInChildren<SkinnedMeshRenderer>(true); foreach (var s in root.Find("Emilia").GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.name == "Emilia_Body") body = s;
        var bw = body.sharedMesh.boneWeights; leftHand = new bool[bw.Length];
        for (int i = 0; i < bw.Length; i++) { int bi = bw[i].boneIndex0; var bn = bi >= 0 && bi < body.bones.Length && body.bones[bi] != null ? body.bones[bi].name : ""; leftHand[i] = bn.StartsWith("mixamorig:LeftHand"); }
        int lh = 0; foreach (bool x in leftHand) if (x) lh++;
        return "begun: obstacles " + obstacles.Count + ", floor triangles " + floor.Count + ", left-hand vertices " + lh + ", frames " + frames + ", team props " + teamProps.Count;
    }

    public static string Run(int from, int to)
    {
        if (rest == null) return "Begin() first";
        if (to < 0 || to > frames) to = frames;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var d = V02GameBuild.D(); var root = V02GameBuild.Find(V02GameBuild.ROOT).transform; var pd = V02GameBuild.Director();
        var emi = root.Find("Emilia"); SkinnedMeshRenderer body = null, bag = null;
        Transform hipsT = null; foreach (var tt in emi.GetComponentsInChildren<Transform>(true)) if (tt.name == "mixamorig:Hips") hipsT = tt;
        foreach (var s in emi.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (s.name == "Emilia_Body") body = s; if (s.name == "Emilia_Bag") bag = s; }
        var hand = root.Find("Props/PR_Letter_Hand"); var desk = root.Find("Props/PR_Letter_Desk");
        var follow = root.GetComponentInChildren<V02DoorFollow>(true); var leaf = V02GameBuild.Path(LEAF); var hingeA = V02GameBuild.Path("H3 Chapter Flow/Anchors/Door Hinge");
        var leafRs = new List<Renderer>(leaf.GetComponentsInChildren<Renderer>(true));
        var bk = new Mesh(); var bk2 = new Mesh(); var bk3 = new Mesh();
        const string CL = "H3 Chapter Flow/Clock/QuartzClock_FBX/"; var hourT = V02GameBuild.Path(CL + "HourArm"); var minT = V02GameBuild.Path(CL + "MinuteArm"); var secT = V02GameBuild.Path(CL + "SeecondArm");
        var rowT = new List<Transform>(); foreach (var n in FRONT_ROW) { var t = V02GameBuild.Path(n); if (t != null) rowT.Add(t); }
        var pts = new List<Vector3>(8000); var part = new List<byte>(8000);   // 0 body, 1 bag, 2 hand letter
        for (int f = from; f < to; f++)
        {
            double t = f / 30.0; V02GameBuild.PoseAt(pd, t); int shot = V02GameBuild.ShotAt(t);
            // her body jumps (the cheat into the inserts 03 and 09 and back) must fall on the camera's cuts. The hips, not the
            // root: after the turn outside (43.17-43.27 s) the root catches up with her body by 0.35-0.39 m a frame while the
            // hips walk on at 5 cm a frame
            {
                var rp = hipsT != null ? hipsT.position : emi.position;
                if (prevShot >= 0 && (rp - prevRoot).magnitude > 0.3f)
                {
                    bool onCut = shot != prevShot; if (!onCut) jumpsOff++;
                    jumps.Add("{\"frame\": " + f + ", \"t\": " + F((float)t, "F3") + ", \"m\": " + F((rp - prevRoot).magnitude, "F2") + ", \"on_a_cut\": " + (onCut ? "true" : "false") + "}");
                }
                prevRoot = rp; prevShot = shot;
            }
            pts.Clear(); part.Clear();
            body.BakeMesh(bk, true); var M = Matrix4x4.TRS(body.transform.position, body.transform.rotation, Vector3.one); var V = bk.vertices;
            for (int i = 0; i < V.Length; i++) { pts.Add(M.MultiplyPoint3x4(V[i])); part.Add(0); }
            int nBody = V.Length;
            if (bag != null) { bag.BakeMesh(bk2, true); var M2 = Matrix4x4.TRS(bag.transform.position, bag.transform.rotation, Vector3.one); foreach (var v in bk2.vertices) { pts.Add(M2.MultiplyPoint3x4(v)); part.Add(1); } }
            if (hand.gameObject.activeInHierarchy && hand.GetComponent<Renderer>().enabled)
                for (int i = 0; i < 27; i++) { var u = new Vector3(i % 3 - 1, (i / 3) % 3 - 1, i / 9 - 1) * 0.5f; pts.Add(hand.TransformPoint(u)); part.Add(2); }
            Vector3 lo = Vector3.one * 1e9f, hi = -lo; foreach (var p in pts) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            var her = new Bounds((lo + hi) * 0.5f, hi - lo); her.Expand(NEAR * 2f);

            // obstacles
            foreach (var r in obstacles)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var rb = r.bounds; if (!rb.Intersects(her)) continue;
                bool moving = leafRs.Contains(r); var all = TrisOf(r, moving); if (all.Count == 0) continue;
                // only the triangles near her this frame (the room's big meshes would cost every point every triangle)
                var tris = new List<Tri>(); Vector3 slo = Vector3.one * 1e9f, shi = -slo;
                foreach (var tr in all) if (tr.hi.x >= her.min.x && tr.lo.x <= her.max.x && tr.hi.y >= her.min.y && tr.lo.y <= her.max.y && tr.hi.z >= her.min.z && tr.lo.z <= her.max.z) { tris.Add(tr); slo = Vector3.Min(slo, tr.lo); shi = Vector3.Max(shi, tr.hi); }
                if (tris.Count == 0) continue;
                var sbx = new Bounds((slo + shi) * 0.5f, shi - slo); sbx.Expand(NEAR * 2f);
                string key = PathOf(r.transform); Hit h; if (!hits.TryGetValue(key, out h)) { h = new Hit(); hits[key] = h; }
                bool near = false;
                for (int i = 0; i < pts.Count; i++)
                {
                    var p = pts[i]; if (!sbx.Contains(p)) continue;
                    float sd = Signed(p, tris, NEAR); if (sd >= NEAR) continue; near = true;
                    if (sd < h.d) { h.d = sd; h.t = t; h.p = p; h.part = (part[i] == 0 ? (i < leftHand.Length && leftHand[i] ? "left hand" : "body") : part[i] == 1 ? "bag" : "hand letter") + ", shot " + (shot + 1).ToString("00"); }
                }
                if (near) h.frames++;
            }

            // feet: her lowest point over the floor under it
            float low = 9f; Vector3 lowP = Vector3.zero;
            for (int i = 0; i < pts.Count; i++)
            {
                if (part[i] == 2) continue; var p = pts[i]; if (p.y > 0.15f) continue;
                float fy = -9f;
                foreach (var tr in floor)
                {
                    if (p.x < tr.lo.x || p.x > tr.hi.x || p.z < tr.lo.z || p.z > tr.hi.z) continue;
                    Vector2 P = new Vector2(p.x, p.z), A = new Vector2(tr.a.x, tr.a.z), B = new Vector2(tr.b.x, tr.b.z), C = new Vector2(tr.c.x, tr.c.z);
                    float den = (B.y - C.y) * (A.x - C.x) + (C.x - B.x) * (A.y - C.y); if (Mathf.Abs(den) < 1e-10f) continue;
                    float l1 = ((B.y - C.y) * (P.x - C.x) + (C.x - B.x) * (P.y - C.y)) / den, l2 = ((C.y - A.y) * (P.x - C.x) + (A.x - C.x) * (P.y - C.y)) / den, l3 = 1f - l1 - l2;
                    if (l1 < -1e-4f || l2 < -1e-4f || l3 < -1e-4f) continue; fy = Mathf.Max(fy, l1 * tr.a.y + l2 * tr.b.y + l3 * tr.c.y);
                }
                if (fy < -1f) continue; float c = p.y - fy; if (c < low) { low = c; lowP = p; }
            }
            // standing at the desk (02, 04-08), walking (01 and 10: the Synty walk's toes dip at the push-off, letter01 §5),
            // the inserts 03 and 09 apart (she is cheated 6.55 cm up there, below the picture)
            if (low < 1f)
            {
                bool ins = shot == 2 || shot == 8, walk = shot == 0 || shot == 9;
                if (!ins) lowest.Add(low);
                var L = ins ? lowIns : walk ? lowWalk : lowStand; var S = ins ? sinkIns : walk ? sinkWalk : sinkStand; L.Add(low);
                if (low < S.d) { S.d = low; S.t = t; S.p = lowP; S.part = "shot " + (shot + 1).ToString("00"); }
                if (!ins && low < sink.d) { sink.d = low; sink.t = t; sink.p = lowP; sink.part = "shot " + (shot + 1).ToString("00"); }
            }
            var gr = root.GetComponentInChildren<V02Ground>(true); if (gr != null) { liftLo = Mathf.Min(liftLo, gr.now); liftHi = Mathf.Max(liftHi, gr.now); }

            // the desk letter on the blotter
            if (desk.gameObject.activeInHierarchy && desk.GetComponent<Renderer>().enabled)
            {
                float ly = 9f; for (int i = 0; i < 8; i++) { var c = desk.TransformPoint(new Vector3((i & 1) - 0.5f, ((i >> 1) & 1) - 0.5f, ((i >> 2) & 1) - 0.5f)); ly = Mathf.Min(ly, c.y); letterXZMin = Vector3.Min(letterXZMin, c); letterXZMax = Vector3.Max(letterXZMax, c); }
                letterMin = Mathf.Min(letterMin, ly - BLOTTER_TOP); letterMax = Mathf.Max(letterMax, ly - BLOTTER_TOP); letterFrames++;
            }

            // the door: the team's leaf where the baked turn puts it
            {
                float a = follow.angle; var turn = Quaternion.AngleAxis(a, Vector3.up);
                var ep = hingeA.position + turn * (rest.leafPos - hingeA.position); var er = turn * rest.leafRot;
                doorErrMm = Mathf.Max(doorErrMm, (leaf.position - ep).magnitude * 1000f); doorErrDeg = Mathf.Max(doorErrDeg, Quaternion.Angle(leaf.rotation, er));
                if (!openSeen && openT >= 0f && t >= openT - 1e-4)
                {   // fully open: where the team's Open() puts the leaf
                    openSeen = true; var open = Quaternion.AngleAxis(90f, Vector3.up);   // PostOfficeDoorPresentation.Open(): openDegrees 90
                    openVsTeamMm = (leaf.position - (hingeA.position + open * (rest.leafPos - hingeA.position))).magnitude * 1000f; openVsTeamDeg = Quaternion.Angle(leaf.rotation, open * rest.leafRot);
                }
                if (f == frames - 1)
                {
                    endAngle = a; var open = Quaternion.AngleAxis(90f, Vector3.up);
                    endVsOpenMm = (leaf.position - (hingeA.position + open * (rest.leafPos - hingeA.position))).magnitude * 1000f; endVsOpenDeg = Quaternion.Angle(leaf.rotation, open * rest.leafRot);
                    endVsClosedMm = (leaf.position - rest.leafPos).magnitude * 1000f; endVsClosedDeg = Quaternion.Angle(leaf.rotation, rest.leafRot);
                }
                if (pushT >= 0f && t >= pushT - 0.23 - 1e-4 && t <= pushT + 0.39 + 1e-4)
                {
                    var tris = new List<Tri>(); foreach (var r in leafRs) if (r.enabled && r.gameObject.activeInHierarchy) tris.AddRange(TrisOf(r, true));
                    // within 3 cm only: farther away the nearest face can be a side face whose sign says "inside" (11-14: -105.9 mm
                    // at 41.533 s with a 0.5 m search, while no left-hand point was ever within 3 cm inside the leaf)
                    float m = 9f; for (int i = 0; i < nBody; i++) if (leftHand[i]) { float sd = Signed(pts[i], tris, NEAR); if (sd < m) m = sd; }
                    if (m > NEAR) m = NEAR;
                    pushRows.Add("{\"t\": " + F((float)t, "F3") + ", \"door_deg\": " + F(a) + ", \"left_hand_to_leaf_mm\": " + F(m * 1000f) + "}");
                    if (t >= pushT - 0.02 - 1e-4 && t <= pushT + 0.18 + 1e-4 && m < pushMin) { pushMin = m; pushMinT = t; }
                }
            }

            // the desk clock in 06
            if (shot == 5)
            {
                Func<Transform, float> cw = tr => { float ang; Vector3 ax; tr.localRotation.ToAngleAxis(out ang, out ax); return ax.x < 0f ? ang : (360f - ang) % 360f; };
                float hm = cw(hourT) / 0.5f, mm = cw(minT) / 6f, ss = cw(secT) / 6f;
                if (clockRows.Count == 0 || f % 6 == 0) clockRows.Add("{\"t\": " + F((float)t, "F2") + ", \"hour_hand_minutes\": " + F(hm) + ", \"minute_hand\": " + F(mm) + ", \"second_hand\": " + F(ss, "F0") + ", \"reads\": \"" + Mathf.FloorToInt(hm / 60f) + ":" + Mathf.RoundToInt(mm).ToString("00") + "\"}");
            }

            // switched objects
            bool insert = shot == 2 || shot == 8;
            foreach (var rt in rowT) { frontFrames++; if (rt.gameObject.activeSelf == insert) frontWrong++; }
            foreach (var h in V02GameBuild.HIDE) { var tr = V02GameBuild.Path(h); if (tr != null && tr.gameObject.activeSelf) hideWrong++; }

            // Bodhi's hands: each prefab only in its shots, his skin (not the outline) against the team's drawn meshes
            for (int k = 0; k < V02GameBuild.ARM_NAMES.Length; k++)
            {
                var arm = root.Find("BodhiHands/" + V02GameBuild.ARM_NAMES[k]); if (arm == null) continue;
                bool want = Array.IndexOf(V02GameBuild.ARM_SHOTS[k], shot) >= 0; armFrames++; if (arm.gameObject.activeInHierarchy != want) armWrong++;
                if (!arm.gameObject.activeInHierarchy) continue;
                var bp = new List<Vector3>();
                foreach (var s in arm.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                {
                    if (!s.enabled || s.sharedMaterial == null || s.sharedMaterial.name.Contains("Outline")) continue;
                    s.BakeMesh(bk3, true); var Mb = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one); foreach (var v in bk3.vertices) bp.Add(Mb.MultiplyPoint3x4(v));
                }
                armVerts[k] = bp.Count; if (bp.Count == 0) continue;
                Vector3 blo = Vector3.one * 1e9f, bhi = -blo; foreach (var p in bp) { blo = Vector3.Min(blo, p); bhi = Vector3.Max(bhi, p); }
                var his = new Bounds((blo + bhi) * 0.5f, bhi - blo); his.Expand(NEAR * 2f);
                foreach (var r in obstacles)
                {
                    if (r == null || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy || !r.bounds.Intersects(his)) continue;
                    var tris = new List<Tri>(); foreach (var tr in TrisOf(r, false)) if (tr.hi.x >= his.min.x && tr.lo.x <= his.max.x && tr.hi.y >= his.min.y && tr.lo.y <= his.max.y && tr.hi.z >= his.min.z && tr.lo.z <= his.max.z) tris.Add(tr);
                    if (tris.Count == 0) continue;
                    string key = PathOf(r.transform); Hit h; if (!bodhiHits.TryGetValue(key, out h)) { h = new Hit(); bodhiHits[key] = h; }
                    bool near = false;
                    foreach (var p in bp) { float sd = Signed(p, tris, NEAR); if (sd >= NEAR) continue; near = true; if (sd < h.d) { h.d = sd; h.t = t; h.p = p; h.part = V02GameBuild.ARM_NAMES[k] + ", shot " + (shot + 1).ToString("00"); } }
                    if (near) h.frames++;
                }
            }
            // the team's top letter and Return stamp: not drawn, and would they be in this shot's picture if drawn (their
            // bounds against the shot camera's frame between the bars, frustum only)
            foreach (var r in teamProps) if (r && !r.forceRenderingOff) propsShown++;
            {
                var cmT = root.Find("Cams/CM_" + (shot + 1).ToString("00")); var cm = cmT != null ? cmT.GetComponent<Unity.Cinemachine.CinemachineCamera>() : null;
                if (cm != null)
                {
                    var cl = cmT.GetComponent<V01CamLens>(); if (cl != null) cl.Copy();
                    float ty = Mathf.Tan(cm.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad), tx = ty * 16f / 9f; bool seen = false;
                    foreach (var r in teamProps)
                    {
                        if (r == null) continue; var b = r.bounds; float x0 = 9f, x1 = -9f, y0 = 9f, y1 = -9f; bool front = false;
                        for (int c = 0; c < 8; c++)
                        {
                            var w = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                            var q = cmT.InverseTransformPoint(w); if (q.z < 0.03f) continue; front = true;
                            float nx = q.x / (q.z * tx), ny = q.y / (q.z * ty); x0 = Mathf.Min(x0, nx); x1 = Mathf.Max(x1, nx); y0 = Mathf.Min(y0, ny); y1 = Mathf.Max(y1, ny);
                        }
                        if (front && x1 >= -1f && x0 <= 1f && y1 >= -0.84f && y0 <= 0.84f) seen = true;
                    }
                    if (seen) { int n; propsInFrame.TryGetValue(shot, out n); propsInFrame[shot] = n + 1; }
                }
            }

            // ---------------- r3 (user 11-14 05:15 and 06:40)
            {
                var cmT = root.Find("Cams/CM_" + (shot + 1).ToString("00")); var cm = cmT != null ? cmT.GetComponent<Unity.Cinemachine.CinemachineCamera>() : null;
                float ty = 1f, tx = 1f; if (cm != null) { var cl = cmT.GetComponent<V01CamLens>(); if (cl != null) cl.Copy(); ty = Mathf.Tan(cm.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad); tx = ty * 16f / 9f; }
                // in the picture between the bars (frustum only)
                Func<Vector3, bool> inPic = w => { if (cmT == null) return false; var q = cmT.InverseTransformPoint(w); if (q.z < 0.03f) return false; float nx = q.x / (q.z * tx), ny = q.y / (q.z * ty); return nx >= -1f && nx <= 1f && ny >= -0.84f && ny <= 0.84f; };
                // 01 (r4): Bodhi's point of view in one take
                if (shot == 0 && cmT != null && cm != null)
                {
                    povOff01 = Mathf.Max(povOff01, (cmT.position - BODHI_EYE).magnitude);
                    if (f == 0) pitch01First = Mathf.Asin(Mathf.Clamp(-cmT.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                    float da = follow.angle;
                    // her: every 40th point of her skin and bag inside the picture, a ray from the camera against the room's drawn
                    // meshes and the leaf. She must not be seen while the door is still shut
                    {
                        int seenPts = 0;
                        for (int i = 0; i < pts.Count; i += 40) { if (part[i] == 2 || !inPic(pts[i])) continue; Renderer by; if (!Blocked(cmT.position, pts[i], leafRs, out by)) seenPts++; }
                        if (seenPts > 0) { seenFrames01++; seenMax01 = Mathf.Max(seenMax01, seenPts); if (seenFirst01 < 0f) { seenFirst01 = (float)t; seenFirstDoor01 = da; } if (inT0 >= 0f && t < inT0 - 1e-4) seenDoorShut01++; }
                    }
                    // the red desk clock: the middle of its face (the hour hand's pivot) against the camera's axis
                    {
                        float ca = Vector3.Angle(cmT.forward, hourT.position - cmT.position), fovNow = cm.Lens.FieldOfView;
                        if (ca < clockOff01) { clockOff01 = ca; clockOffT01 = (float)t; clockFovAt01 = fovNow; }
                        if (ca < 3f)
                        {
                            clockNear01++; clockFovMin01 = Mathf.Min(clockFovMin01, fovNow);
                            var caseT = V02GameBuild.Path("H3 Chapter Flow/Clock/QuartzClock_FBX/Case"); var caseR = caseT != null ? caseT.GetComponent<Renderer>() : null;
                            if (caseR != null) { var cb = caseR.bounds; bool whole = true; for (int c = 0; c < 8; c++) if (!inPic(new Vector3((c & 1) == 0 ? cb.min.x : cb.max.x, (c & 2) == 0 ? cb.min.y : cb.max.y, (c & 4) == 0 ? cb.min.z : cb.max.z))) whole = false; if (whole) clockWhole01++; }
                            Renderer byc; if (Blocked(cmT.position, hourT.position, leafRs, out byc) && (caseT == null || !byc.transform.IsChildOf(caseT.parent))) { clockBlocked01++; string bn = PathOf(byc.transform); if (!clockBy01.Contains(bn)) clockBy01 += (clockBy01.Length > 0 ? "; " : "") + bn; }
                        }
                    }
                    // his hands of 01: skin points inside the picture (they belong there only while he looks down at his desk)
                    {
                        var arm1 = root.Find("BodhiHands/BodhiArms_01");
                        if (arm1 != null && arm1.gameObject.activeInHierarchy)
                        {
                            int inp = 0;
                            foreach (var s in arm1.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                            {
                                if (!s.enabled || s.sharedMaterial == null || s.sharedMaterial.name.Contains("Outline")) continue;
                                s.BakeMesh(bk3, true); var Mb = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one); var vv = bk3.vertices;
                                for (int i = 0; i < vv.Length; i += 5) if (inPic(Mb.MultiplyPoint3x4(vv[i]))) inp++;
                            }
                            if (inp > 0) { armPic01++; armPicLast01 = (float)t; }
                        }
                    }
                    // the leaf while it swings into the room, against the room's drawn meshes: its vertices and a 10 cm grid over
                    // both of its faces
                    bool closedRef = f == 0;   // the same test on the closed leaf: what is near it before it moves (the team's own fit)
                    if (da < -0.5f || closedRef)
                    {
                        var lp = new List<Vector3>();
                        foreach (var r in leafRs)
                        {
                            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                            foreach (var tr in TrisOf(r, true)) { lp.Add(tr.a); lp.Add(tr.b); lp.Add(tr.c); }
                            var mf = r.GetComponent<MeshFilter>(); if (r.transform != leaf || mf == null || mf.sharedMesh == null) continue;
                            var mb = mf.sharedMesh.bounds; Vector3 e = mb.extents; int thin = e.x <= e.y && e.x <= e.z ? 0 : e.y <= e.z ? 1 : 2, u = (thin + 1) % 3, v = (thin + 2) % 3;
                            float su = r.transform.lossyScale[u], sv = r.transform.lossyScale[v]; int nu = Mathf.Max(2, Mathf.CeilToInt(2f * e[u] * Mathf.Abs(su) / 0.1f)), nv = Mathf.Max(2, Mathf.CeilToInt(2f * e[v] * Mathf.Abs(sv) / 0.1f));
                            for (int a = 0; a <= nu; a++) for (int b = 0; b <= nv; b++) for (int side = -1; side <= 1; side += 2)
                            { var q = mb.center; q[u] += e[u] * (2f * a / nu - 1f); q[v] += e[v] * (2f * b / nv - 1f); q[thin] += e[thin] * side; lp.Add(r.transform.TransformPoint(q)); }
                        }
                        Vector3 llo = Vector3.one * 1e9f, lhi = -llo; foreach (var p in lp) { llo = Vector3.Min(llo, p); lhi = Vector3.Max(lhi, p); }
                        var lbx = new Bounds((llo + lhi) * 0.5f, lhi - llo); lbx.Expand(NEAR * 2f);
                        foreach (var r in obstacles)
                        {
                            if (r == null || leafRs.Contains(r) || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy || !r.bounds.Intersects(lbx)) continue;
                            var tris = new List<Tri>(); foreach (var tr in TrisOf(r, false)) if (tr.hi.x >= lbx.min.x && tr.lo.x <= lbx.max.x && tr.hi.y >= lbx.min.y && tr.lo.y <= lbx.max.y && tr.hi.z >= lbx.min.z && tr.lo.z <= lbx.max.z) tris.Add(tr);
                            if (tris.Count == 0) continue;
                            string key = PathOf(r.transform);
                            if (closedRef) { float m0 = 9f; foreach (var p in lp) { float sd = Signed(p, tris, NEAR); if (sd < m0) m0 = sd; } if (m0 < NEAR) leafClosed[key] = m0; continue; }
                            Hit h; if (!leafHits.TryGetValue(key, out h)) { h = new Hit(); leafHits[key] = h; }
                            bool near = false;
                            foreach (var p in lp) { float sd = Signed(p, tris, NEAR); if (sd >= NEAR) continue; near = true; if (sd < h.d) { h.d = sd; h.t = t; h.p = p; h.part = "door at " + F(da) + " deg"; } }
                            if (near) h.frames++;
                        }
                    }
                }
                // 05: the closed smile eyes: while the arcs show, the lashes are not drawn (V01SmileEyes)
                {
                    var sm = root.GetComponentInChildren<V01SmileEyes>(true);
                    if (sm != null && sm.arcs != null)
                    {
                        bool on = sm.arcs.enabled && sm.arcs.gameObject.activeInHierarchy; bool lashOff = true, lashAnyOff = false;
                        if (sm.hide != null) foreach (var r in sm.hide) if (r) { if (!r.forceRenderingOff) lashOff = false; else lashAnyOff = true; }
                        if (on) { smileOn++; if (smileFrom < 0f) smileFrom = (float)t; smileTo = (float)t; if (!lashOff) smileLashShown++; }
                        else if (lashAnyOff) smileOffLashHidden++;
                    }
                }
                // 07: Bodhi's right-hand finger tips against where they rest on the shot's first frame (the two twitches)
                if (shot == 6)
                {
                    var arm = root.Find("BodhiHands/" + V02GameBuild.ARM_NAMES[0]);
                    if (arm != null && arm.gameObject.activeInHierarchy)
                    {
                        var tips = new List<Vector3>();
                        foreach (var tr in arm.GetComponentsInChildren<Transform>(false)) if (tr.name.Contains("RightHand") && tr.childCount == 0) tips.Add(tr.position);
                        if (tips.Count == 0) foreach (var tr in arm.GetComponentsInChildren<Transform>(false)) if (tr.name.Contains("RightHand")) tips.Add(tr.position);
                        if (tipRest == null || tipRest.Count != tips.Count) tipRest = tips;
                        float mv = 0f; for (int i = 0; i < tips.Count; i++) mv = Mathf.Max(mv, (tips[i] - tipRest[i]).magnitude * 1000f);
                        tipMaxMm = Mathf.Max(tipMaxMm, mv);
                        double a1 = V02GameBuild.TWITCH, b1 = a1 + V02GameBuild.TWITCH_LEN, a2 = V02GameBuild.TWITCH2, b2 = a2 + V02GameBuild.TWITCH_LEN / V02GameBuild.TWITCH2_SPEED;
                        int w = t >= a1 - 1e-6 && t <= b1 + 1e-6 ? 0 : t >= a2 - 1e-6 && t <= b2 + 1e-6 ? 1 : -1;
                        if (w >= 0) { if (mv > twitchPeakMm[w]) { twitchPeakMm[w] = mv; twitchPeakT[w] = (float)t; } }
                        else { twitchStillFrames++; twitchStillMaxMm = Mathf.Max(twitchStillMaxMm, mv); }
                        if (f % 3 == 0) twitchRows.Add("{\"t\": " + F((float)t, "F2") + ", \"mm\": " + F(mv) + "}");
                    }
                }
                // 09: her right hand and forearm (and the letter in her hand) against Bodhi's resting skin
                if (shot == 8)
                {
                    var arm = root.Find("BodhiHands/" + V02GameBuild.ARM_NAMES[1]);
                    if (arm != null && arm.gameObject.activeInHierarchy)
                    {
                        var hp = new List<Vector3>(); var hn = new List<string>();
                        foreach (var tr in emi.GetComponentsInChildren<Transform>(true)) if (tr.name.StartsWith("mixamorig:RightHand") || tr.name == "mixamorig:RightForeArm") { hp.Add(tr.position); hn.Add(tr.name.Substring(10)); }
                        if (hand.gameObject.activeInHierarchy) for (int i = 0; i < 8; i++) { hp.Add(hand.TransformPoint(new Vector3((i & 1) - 0.5f, ((i >> 1) & 1) - 0.5f, ((i >> 2) & 1) - 0.5f))); hn.Add("letter corner"); }
                        foreach (var s in arm.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                        {
                            if (!s.enabled || s.sharedMaterial == null || s.sharedMaterial.name.Contains("Outline")) continue;
                            s.BakeMesh(bk3, true); var Mb = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one);
                            foreach (var v in bk3.vertices) { var wv = Mb.MultiplyPoint3x4(v); for (int i = 0; i < hp.Count; i++) { float dd = (wv - hp[i]).magnitude; if (dd < hand09Min) { hand09Min = dd; hand09T = t; hand09Part = hn[i]; } } }
                        }
                    }
                }
                // the cut to 10: upright on 09's last frame, and nothing of her comes up in 10 before she turns (0.7 s)
                {
                    Transform chest = null, rSh = null, head = null, rHa = null;
                    foreach (var tr in emi.GetComponentsInChildren<Transform>(true)) { if (tr.name == "mixamorig:Spine2") chest = tr; if (tr.name == "mixamorig:RightArm") rSh = tr; if (tr.name == "mixamorig:Head") head = tr; if (tr.name == "mixamorig:RightHand") rHa = tr; }
                    if (chest != null && hipsT != null && rSh != null && head != null && rHa != null)
                    {
                        float pitch = Vector3.Angle(chest.position - hipsT.position, Vector3.up);
                        if (shot == 8) upPitch09 = pitch;
                        if (shot == 9 && t <= V02GameBuild.CutT(9) + 0.7 + 1e-6)
                        {
                            float[] now = { pitch, rSh.position.y, head.position.y, rHa.position.y };
                            for (int i = 0; i < 4; i++) { upLo[i] = Mathf.Min(upLo[i], now[i]); upHi[i] = Mathf.Max(upHi[i], now[i]); }
                        }
                    }
                }
                // 10, the exit: is anything of her still in the door view's picture (every 60th skin point, a ray from the camera
                // against the room's meshes and the leaf) from 0.5 s before the leaf starts to swing shut
                if (shot == 9 && closeT0 >= 0f && t >= closeT0 - 0.5 && cmT != null)
                {
                    goneChecked++; int seenPts = 0;
                    for (int i = 0; i < pts.Count; i += 60)
                    {
                        if (part[i] == 2 || !inPic(pts[i])) continue;
                        Renderer by; if (!Blocked(cmT.position, pts[i], leafRs, out by)) seenPts++;
                    }
                    if (seenPts > 0) { goneSeenFrames++; goneLastSeenT = (float)t; goneSeenMax = Mathf.Max(goneSeenMax, seenPts); if (t >= closeT0 - 1e-4) goneSeenWhileClosing++; }
                }
            }
            done++;
        }
        UnityEngine.Object.DestroyImmediate(bk); UnityEngine.Object.DestroyImmediate(bk2); UnityEngine.Object.DestroyImmediate(bk3);
        return "frames " + from + ".." + (to - 1) + " (" + done + " of " + frames + "), " + sw.ElapsedMilliseconds + " ms";
    }

    public static string Finish()
    {
        if (rest == null) return "Begin() first";
        var d = V02GameBuild.D(); var root = V02GameBuild.Find(V02GameBuild.ROOT).transform;
        // the clip's paths, before the reload
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(V02GameBuild.BAKE); var seen = new HashSet<string>(); int missing = 0;
        foreach (var b in AnimationUtility.GetCurveBindings(clip)) if (seen.Add(b.path) && root.Find(b.path) == null) missing++;
        // put the scene back and see that everything is as it was
        V02GameBuild.Reload(); var after = Capture(); var back = new List<string>();
        Action<string, bool> ok = (n, v) => back.Add("\"" + n + "\": " + (v ? "true" : "false"));
        ok("door_leaf", (after.leafPos - rest.leafPos).magnitude < 1e-5f && Quaternion.Angle(after.leafRot, rest.leafRot) < 1e-3f);
        ok("sun", Quaternion.Angle(after.sunRot, rest.sunRot) < 1e-3f && Mathf.Abs(after.sunI - rest.sunI) < 1e-4f && after.sunC == rest.sunC);
        ok("lamp", Mathf.Abs(after.lampI - rest.lampI) < 1e-4f && after.lampC == rest.lampC);
        ok("painting", after.paintC == rest.paintC);
        ok("clock_hands", Quaternion.Angle(after.hour, rest.hour) < 1e-3f && Quaternion.Angle(after.minute, rest.minute) < 1e-3f && Quaternion.Angle(after.second, rest.second) < 1e-3f);
        ok("lamp_bulb", after.bulb == rest.bulb);
        int same = 0; foreach (var kv in rest.active) { bool v; if (after.active.TryGetValue(kv.Key, out v) && v == kv.Value) same++; }
        back.Add("\"active_flags_same\": \"" + same + " of " + rest.active.Count + "\"");
        { bool drawn = true; foreach (var p in V02GameBuild.TEAM_PROPS) { var tp = V02GameBuild.Path(p); if (tp != null) foreach (var r in tp.GetComponents<Renderer>()) if (r.forceRenderingOff) drawn = false; } ok("team_letter_and_stamp_drawn_again", drawn); }
        back.Add("\"scene_dirty\": " + (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty ? "true" : "false"));

        lowest.Sort(); float med = lowest.Count > 0 ? lowest[lowest.Count / 2] : 9f;
        var list = new List<KeyValuePair<string, Hit>>(hits); list.RemoveAll(kv => kv.Value.d >= NEAR); list.Sort((a, b) => a.Value.d.CompareTo(b.Value.d));
        var sb = new StringBuilder("{\n");
        sb.Append("  \"what\": \"V02 in the game scene PostOffice_animate3 (baked in CharacterTest, A_V02_Bake), Edit-mode sampling at 30 fps, every frame (V02GameCheck)\",\n");
        sb.Append("  \"date\": \"" + DateTime.Now.ToString("yyyy-MM-dd HH:mm", Inv) + "\", \"frames\": " + done + ", \"end_s\": " + F(d.end, "F2") + ",\n");
        sb.Append("  \"build\": {\"clip_paths\": " + seen.Count + ", \"not_found\": " + missing + "},\n");
        var cf = new List<string>(); for (int i = 0; i < d.cut.Length; i++) cf.Add(V02GameBuild.CutFrame(i).ToString(Inv));
        sb.Append("  \"cuts\": {\"frames\": [" + string.Join(", ", cf.ToArray()) + "], \"hips_jumps_over_30cm_a_frame\": [" + string.Join(", ", jumps.ToArray()) + "], \"jumps_off_a_cut\": " + jumpsOff + ", \"note\": \"the camera cuts on the frames CharacterTest cut on (its shot clips start at the float cut times); her body (hips) jumps (the cheat into the inserts) must be on a cut\"},\n");
        sb.Append("  \"door\": {\"leaf_vs_baked_turn_max_mm\": " + F(doorErrMm, "F2") + ", \"leaf_vs_baked_turn_max_deg\": " + F(doorErrDeg, "F3") + ", \"starts_to_turn_s\": " + F(pushT, "F2") + ", \"fully_open_s\": " + F(openT, "F2") + ", \"open_deg\": " + F(hingeMaxDeg, "F2")
            + ", \"open_vs_team_open_mm\": " + F(openVsTeamMm, "F2") + ", \"open_vs_team_open_deg\": " + F(openVsTeamDeg, "F3") + ", \"swings_shut_s\": [" + F(closeT0, "F2") + ", " + F(closeT1, "F2") + "], \"end_angle_deg\": " + F(endAngle, "F2")
            + ", \"end_vs_closed_mm\": " + F(endVsClosedMm, "F2") + ", \"end_vs_closed_deg\": " + F(endVsClosedDeg, "F3") + ", \"end_vs_team_open_mm\": " + F(endVsOpenMm, "F2")
            + ", \"note\": \"the team's PostOfficeDoorPresentation.Open() turns the leaf 90 deg about a world-up axis through Door Hinge; V02DoorFollow turns it the same way by the baked angle. r3 (user 11-14 05:15): the door swings shut again once she is out of the picture and V02 ends 0.5 s after it is shut, so at the end the leaf is closed (as it is in the scene), not where Open() puts it\"},\n");
        sb.Append("  \"push\": {\"left_hand_to_leaf_min_mm_around_the_push\": " + F(pushMin * 1000f) + ", \"at_s\": " + F((float)pushMinT, "F3") + ", \"note\": \"signed distance of her left-hand skin (vertices whose main bone is under mixamorig:LeftHand) to the real leaf and knob; negative = inside\", \"frames\": [\n    " + string.Join(",\n    ", pushRows.ToArray()) + "]},\n");
        sb.Append("  \"meshes\": {\"near_mm\": " + F(NEAR * 1000f, "F0") + ", \"note\": \"team meshes her skin (Emilia_Body, Emilia_Bag) or the hand letter comes within 3 cm of over the whole cutscene; d_mm < 0 = a point inside, judged by the nearest triangle's face (open or thin meshes can mislead: look at the time in the movie)\", \"list\": [");
        for (int i = 0; i < list.Count; i++) { var h = list[i].Value; sb.Append((i > 0 ? "," : "") + "\n    {\"mesh\": \"" + list[i].Key + "\", \"d_mm\": " + F(h.d * 1000f) + ", \"t\": " + F((float)h.t, "F2") + ", \"part\": \"" + h.part + "\", \"at\": " + J(h.p) + ", \"frames_within_3cm\": " + h.frames + "}"); }
        sb.Append("]},\n");
        Func<List<float>, Hit, string> stat = (L, S) => { L.Sort(); return L.Count == 0 ? "{\"frames\": 0}" : "{\"frames\": " + L.Count + ", \"min\": " + F(L[0] * 1000f) + ", \"median\": " + F(L[L.Count / 2] * 1000f) + ", \"max\": " + F(L[L.Count - 1] * 1000f) + ", \"deepest_at_s\": " + F((float)S.t, "F2") + ", \"deepest_point\": " + J(S.p) + ", \"deepest_shot\": \"" + S.part + "\"}"; };
        sb.Append("  \"feet\": {\"floor_triangles\": " + floor.Count + ", \"lift_mm\": {\"min\": " + F(liftLo * 1000f) + ", \"max\": " + F(liftHi * 1000f) + "}, \"lowest_point_over_floor_mm\": {\"standing_02_04_to_08\": " + stat(lowStand, sinkStand) + ", \"walking_01_10\": " + stat(lowWalk, sinkWalk) + ", \"inserts_03_09\": " + stat(lowIns, sinkIns) + ", \"all_but_the_inserts\": {\"min\": " + F(lowest.Count > 0 ? lowest[0] * 1000f : 0f) + ", \"median\": " + F(med * 1000f) + "}}, \"note\": \"per frame, her lowest skin point (y < 0.15) minus the floor under it (the floor and thin things lying on it, such as the rugs); negative = in the floor. V02Ground lifts her by the floor (lift_mm). Walking: the Synty walk's toes dip under the floor at the push-off (known since letter01). Inserts: she is cheated up, out of the picture\"},\n");
        sb.Append("  \"letter\": {\"frames_on_the_desk\": " + letterFrames + ", \"lowest_corner_over_blotter_mm\": {\"min\": " + F(letterMin * 1000f, "F2") + ", \"max\": " + F(letterMax * 1000f, "F2") + "}, \"blotter_top\": " + F(BLOTTER_TOP, "F4") + ", \"letter_xz_min\": [" + F(letterXZMin.x, "F3") + ", " + F(letterXZMin.z, "F3") + "], \"letter_xz_max\": [" + F(letterXZMax.x, "F3") + ", " + F(letterXZMax.z, "F3") + "], \"blotter_xz\": \"x -1.912..-0.960, z 2.547..3.237\"},\n");
        sb.Append("  \"clock\": {\"set_minutes\": " + F(V02GameBuild.CLOCK_MINUTES, "F0") + ", \"shot_06\": [\n    " + string.Join(",\n    ", clockRows.ToArray()) + "]},\n");
        {
            var bl = new List<KeyValuePair<string, Hit>>(bodhiHits); bl.RemoveAll(kv => kv.Value.d >= NEAR); bl.Sort((a, b) => a.Value.d.CompareTo(b.Value.d));
            var pif = new List<string>(); for (int s = 0; s < d.shots.Length; s++) { int n; propsInFrame.TryGetValue(s, out n); pif.Add("\"" + (s + 1).ToString("00") + "\": " + n); }
            var av = new List<string>(); for (int k = 0; k < V02GameBuild.ARM_NAMES.Length; k++) { int n; armVerts.TryGetValue(k, out n); av.Add("\"" + V02GameBuild.ARM_NAMES[k] + "\": " + n); }
            sb.Append("  \"bodhi\": {\"arms\": \"BodhiArms_07 = PF_Bodhi_FPArms_V02 in 07 (Rest, twitch from " + F((float)V02GameBuild.TWITCH, "F1") + " s, Rest's frame held, twitch again from " + F((float)V02GameBuild.TWITCH2, "F1") + " s, Rest), BodhiArms_03_09 = PF_Bodhi_FPArms_V02_Insert in 03 and 09 (InsertRest), BodhiArms_01 = PF_Bodhi_FPArms_V02 in 01 (A_Bodhi_FP_V02_Flinch from 0.0 s, its last frame held to the cut)\", \"arm_on_in_a_wrong_shot_frames\": " + armWrong + ", \"arm_checks\": " + armFrames + ", \"skin_vertices\": {" + string.Join(", ", av.ToArray()) + "}");
            sb.Append(", \"team_letter_and_stamp_drawn_frames\": " + propsShown + ", \"team_letter_and_stamp_in_the_frame_if_drawn_by_shot\": {" + string.Join(", ", pif.ToArray()) + "}");
            sb.Append(", \"skin_vs_team_meshes\": [");
            for (int i = 0; i < bl.Count; i++) { var h = bl[i].Value; sb.Append((i > 0 ? "," : "") + "\n    {\"mesh\": \"" + bl[i].Key + "\", \"d_mm\": " + F(h.d * 1000f) + ", \"t\": " + F((float)h.t, "F2") + ", \"part\": \"" + h.part + "\", \"at\": " + J(h.p) + ", \"frames_within_3cm\": " + h.frames + "}"); }
            sb.Append("], \"note\": \"his skin (the outline left out) against the team's drawn meshes within 3 cm, signed by the nearest triangle (negative = inside); the team's top letter and Return stamp are not drawn while V02 runs (V02PropsHide), the hands carry copies; in_the_frame counts frames where their bounds would reach the shot camera's picture between the bars (frustum only, not occlusion)\"},\n");
        }
        {
            var tw = new List<string>(); for (int i = 0; i < 2; i++) tw.Add("{\"peak_mm\": " + F(twitchPeakMm[i]) + ", \"peak_t\": " + F(twitchPeakT[i], "F2") + "}");
            {
                var ll = new List<KeyValuePair<string, Hit>>(leafHits); ll.RemoveAll(kv => kv.Value.d >= NEAR); ll.Sort((a, b) => a.Value.d.CompareTo(b.Value.d));
                sb.Append("  \"r4\": {\"shot01\": {\"length_s\": " + F((float)V02GameBuild.CutT(1), "F2") + ", \"camera_off_bodhis_eyes_max_m\": " + F(povOff01, "F3") + ", \"first_frame_pitch_down_deg\": " + F(pitch01First, "F0")
                    + ", \"she_is_first_seen_s\": " + F(seenFirst01, "F2") + ", \"door_then_deg\": " + F(seenFirstDoor01) + ", \"frames_she_is_seen\": " + seenFrames01 + ", \"most_points_seen\": " + seenMax01 + ", \"frames_she_is_seen_with_the_door_shut\": " + seenDoorShut01 + "},\n");
                sb.Append("    \"door_in\": {\"swings_into_the_room_s\": [" + F(inT0, "F2") + ", " + F(inT1, "F2") + "], \"most_open_deg\": " + F(inMinDeg) + ", \"most_open_s\": " + F(inMinT, "F2") + ", \"leaf_within_3cm_of_room_meshes\": [");
                for (int i = 0; i < ll.Count; i++) { var h = ll[i].Value; sb.Append((i > 0 ? "," : "") + "\n      {\"mesh\": \"" + ll[i].Key + "\", \"d_mm\": " + F(h.d * 1000f) + ", \"t\": " + F((float)h.t, "F2") + ", \"when\": \"" + h.part + "\", \"at\": " + J(h.p) + ", \"frames_within_3cm\": " + h.frames + ", \"with_the_door_closed_mm\": " + (leafClosed.ContainsKey(ll[i].Key) ? F(leafClosed[ll[i].Key] * 1000f) : "null") + "}"); }
                sb.Append("]},\n");
                sb.Append("    \"clock_glance\": {\"clock_face_off_the_camera_axis_min_deg\": " + F(clockOff01, "F2") + ", \"at_s\": " + F(clockOffT01, "F2") + ", \"fov_then\": " + F(clockFovAt01) + ", \"frames_within_3deg\": " + clockNear01 + ", \"fov_min_on_the_clock\": " + F(clockFovMin01)
                    + ", \"frames_the_whole_clock_case_is_in_the_picture\": " + clockWhole01 + ", \"frames_something_stands_before_the_clock\": " + clockBlocked01 + ", \"before_it\": \"" + clockBy01 + "\"},\n");
                sb.Append("    \"bodhi_hands_01\": {\"arms\": \"BodhiArms_01 = PF_Bodhi_FPArms_V02, A_Bodhi_FP_V02_Flinch from 0.0 s (V->H-08, user 11-15), last frame held to the cut; r4 had PF_Bodhi_FPArms_Anim01 Work_A frame 0 held\", \"frames_with_his_skin_in_the_picture\": " + armPic01 + ", \"last_such_frame_s\": " + F(armPicLast01, "F2") + "},\n");
                sb.Append("    \"note\": \"user 11-14 r4 and r4b. shot01: the camera against Bodhi's eye point (-1.42, 1.58, 3.28); she = every 40th point of her skin and bag inside 01's picture between the bars, a ray from the camera against the room's drawn meshes and the door leaf (door shut = before the leaf first turns). door_in: the baked hinge's negative turn (into the room); the leaf's vertices and a 10 cm grid over both of its faces against the room's drawn meshes within 3 cm (the door's own frame is listed too: the leaf sits in it). clock_glance: the middle of the real clock's face (the hour hand's pivot) against the camera's axis; the case = its bounds' eight corners. bodhi_hands_01: every 5th skin vertex of his arms inside the picture between the bars\"},\n");
            }
            sb.Append("  \"r3\": {\"shot01\": \"replaced by r4.shot01: 01 is Bodhi's point of view now\",\n");
            sb.Append("    \"smile_eyes\": {\"arcs_on_frames\": " + smileOn + ", \"from_s\": " + F(smileFrom, "F2") + ", \"to_s\": " + F(smileTo, "F2") + ", \"lashes_drawn_while_the_arcs_show_frames\": " + smileLashShown + ", \"lashes_hidden_without_the_arcs_frames\": " + smileOffLashHidden + "},\n");
            sb.Append("    \"twitch_07\": {\"first_s\": [" + F((float)V02GameBuild.TWITCH, "F2") + ", " + F((float)(V02GameBuild.TWITCH + V02GameBuild.TWITCH_LEN), "F2") + "], \"second_s\": [" + F((float)V02GameBuild.TWITCH2, "F2") + ", " + F((float)(V02GameBuild.TWITCH2 + V02GameBuild.TWITCH_LEN / V02GameBuild.TWITCH2_SPEED), "F2") + "], \"second_speed\": " + F((float)V02GameBuild.TWITCH2_SPEED, "F2")
                + ", \"right_finger_tips_off_the_rest_pose\": [" + string.Join(", ", tw.ToArray()) + "], \"outside_the_twitches\": {\"frames\": " + twitchStillFrames + ", \"max_mm\": " + F(twitchStillMaxMm) + "}, \"every_third_frame\": [" + string.Join(", ", twitchRows.ToArray()) + "]},\n");
            sb.Append("    \"shot09_her_hand_to_bodhis_skin\": {\"min_mm\": " + F(hand09Min * 1000f) + ", \"t\": " + F((float)hand09T, "F2") + ", \"part\": \"" + hand09Part + "\"},\n");
            sb.Append("    \"upright_at_the_cut_to_10\": {\"cut_s\": " + F((float)V02GameBuild.CutT(9), "F2") + ", \"trunk_pitch_on_the_last_frame_of_09_deg\": " + F(upPitch09) + ", \"in_10_first_0.7s\": {\"trunk_pitch_deg\": [" + F(upLo[0]) + ", " + F(upHi[0]) + "], \"right_shoulder_height_range_mm\": " + F((upHi[1] - upLo[1]) * 1000f, "F0") + ", \"head_height_range_mm\": " + F((upHi[2] - upLo[2]) * 1000f, "F0") + ", \"right_hand_height_range_mm\": " + F((upHi[3] - upLo[3]) * 1000f, "F0") + "}},\n");
            sb.Append("    \"gone_before_the_door_shuts\": {\"door_swings_shut_s\": [" + F(closeT0, "F2") + ", " + F(closeT1, "F2") + "], \"frames_checked\": " + goneChecked + ", \"frames_with_her_in_the_picture\": " + goneSeenFrames + ", \"last_such_frame_s\": " + F(goneLastSeenT, "F2") + ", \"most_points_seen\": " + goneSeenMax + ", \"frames_with_her_in_the_picture_while_it_swings_shut\": " + goneSeenWhileClosing + "},\n");
            sb.Append("    \"note\": \"user 11-14 05:15 and 06:40. shot01: Bodhi's eye point (-1.42, 1.58, 3.28) against 01's picture; the letter = the hand letter's centre, a ray from 01's camera to it against the room's drawn meshes. smile eyes: the arc mesh the clip switches, and the lashes V01SmileEyes stops drawing. twitch: Bodhi's right-hand end bones against where they are on 07's first frame. shot09: her right hand and forearm bones and the hand letter's corners to Bodhi's skin vertices (bone centres, so skin to skin is about 1 cm less). upright: hips to mixamorig:Spine2 against straight up. gone: every 60th point of her skin and bag inside 10's picture between the bars, a ray from the camera against the room's drawn meshes and the door leaf, from 0.5 s before the leaf starts to swing shut to the end\"},\n");
        }
        sb.Append("  \"switched\": {\"front_row_wrong_frames\": " + frontWrong + " , \"front_row_checks\": " + frontFrames + ", \"hidden_team_objects_shown\": " + hideWrong + ", \"after_reload\": {" + string.Join(", ", back.ToArray()) + "}}\n");
        sb.Append("}\n");
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../ImPossible-Characters/docs/checks/ingame/v02_game_unity.json"));
        File.WriteAllText(path, sb.ToString());
        rest = null; cache = null; hits = null;
        return "wrote " + path;
    }
}
