// V01 in the real room: the numbers. Every frame at 30 fps in Edit mode (V01GameBuild.PoseAt), written to
// ImPossible-Characters/docs/checks/ingame/v01_game_unity.json. What it looks at:
//   - Bodhi's cup and the crane: ours (baked clip) and the ones in his hands are never both drawn, and never neither
//   - the swaps (06 f42, the cuts into 09 and 12): how far the prop jumps from the frame before
//   - team objects that are switched for the inserts (desk front row, lamp) and the arms: on and off on the right frames,
//     and back as they were after the scene is reloaded
//   - where the hand clip leaves the crane and the cup at the end (Anim01 starts from there)
//   - Emilia's vertices inside the real desk top, by shot (06 and 09 are the insert cheat)
//   - shot 13 (made here, 11-14): the POV joins 12's last frame, how fast it turns, Emilia off, the cart and its pusher
//     against the room's things, his hands on the handle, his feet, the fade to black, 12's hand held still
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using Unity.Cinemachine;

public static class V01GameCheck
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly string[] ROW = { "box2/boxempty (1)", "box2/boxempty (2)", "box2/boxempty (3)", "box2/Mail_Stack_3 (1)", "box2/Mail_Stack_3 (2)", "box2/Mail_Stack_3 (3)", "PostalOffice_MODELS/Desk_lamp_01/default" };

    static bool Vis(Transform t)
    {
        if (t == null || !t.gameObject.activeInHierarchy || t.lossyScale.x < 1e-4f) return false;   // the hand clips hide a prop with scale 0
        foreach (var r in t.GetComponentsInChildren<Renderer>(false)) if (r.enabled) return true;
        return false;
    }
    static Bounds Bnd(Transform t) { var rr = t.GetComponentsInChildren<Renderer>(true); var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds); return b; }
    static Transform Deep(Transform t, string n) { foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == n) return c; return null; }
    static string V(Vector3 v) { return "[" + v.x.ToString("F4", Inv) + ", " + v.y.ToString("F4", Inv) + ", " + v.z.ToString("F4", Inv) + "]"; }
    static string N(float v, string fmt = "F2") { return v.ToString(fmt, Inv); }
    static void Range(ref int start, bool on, int f, StringBuilder sb) { if (on && start < 0) start = f; if (!on && start >= 0) { sb.Append(start + "-" + (f - 1) + " "); start = -1; } }
    static string Where(Transform t) { return (t.parent != null ? (t.parent.parent != null ? t.parent.parent.name + "/" : "") + t.parent.name + "/" : "") + t.name; }
    /// <summary>A box turned by yaw on the floor (centre c = x, z; half sizes along its own X and Z) against a renderer's bounds, seen from above.</summary>
    static bool Hits(Vector2 c, float yawDeg, float hx, float hz, Bounds b)
    {
        float r = yawDeg * Mathf.Deg2Rad; var ax = new Vector2(Mathf.Cos(r), -Mathf.Sin(r)); var az = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        var d = new Vector2(b.center.x, b.center.z) - c; var be = new Vector2(b.extents.x, b.extents.z);
        if (Mathf.Abs(d.x) > Mathf.Abs(ax.x) * hx + Mathf.Abs(az.x) * hz + be.x || Mathf.Abs(d.y) > Mathf.Abs(ax.y) * hx + Mathf.Abs(az.y) * hz + be.y) return false;
        return Mathf.Abs(Vector2.Dot(d, ax)) <= hx + be.x * Mathf.Abs(ax.x) + be.y * Mathf.Abs(ax.y) && Mathf.Abs(Vector2.Dot(d, az)) <= hz + be.x * Mathf.Abs(az.x) + be.y * Mathf.Abs(az.y);
    }

    public static string Run(string build = "")
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); GameObject root = null, dirGo = null;
        foreach (var g in sc.GetRootGameObjects()) { if (g.name == V01GameBuild.ROOT) root = g; if (g.name == V01GameBuild.DIRECTOR) dirGo = g; }
        if (root == null || dirGo == null) return "no V01 in the open scene";
        var pd = dirGo.GetComponent<PlayableDirector>(); pd.RebuildGraph();
        var cupV = root.transform.Find("Props/PR_Cup_Bodhi"); var craneV = root.transform.Find("Props/PR_Crane");
        var a02 = root.transform.Find("BodhiHands/BodhiArms_02"); Transform rHand = a02 != null ? Deep(a02, "mixamorig:RightHand") : null; float handCrane02 = 9; int handCrane02F = -1;
        var a06 = root.transform.Find("BodhiHands/BodhiArms_06"); var a09 = root.transform.Find("BodhiHands/BodhiArms_09"); var a12 = root.transform.Find("BodhiHands/BodhiArms_12");
        var a08 = root.transform.Find("BodhiHands/BodhiArms_08"); long f08 = (long)Mathf.Round(V01GameBuild.TOAST_A * 30f);
        Transform[] handCups = { Deep(a06, "HandCup"), Deep(a09, "HandCup"), Deep(a12, "HandCup"), Deep(a08, "HandCup") };
        // 08 end (the toast): the drawn cup and his right hand through CM_08, between the bars
        var cm08 = root.transform.Find("Cams/CM_08").GetComponent<CinemachineCamera>(); var lens08 = cm08.GetComponent<V01CamLens>();
        var camGo = new GameObject("_tmpV01CheckCam") { hideFlags = HideFlags.HideAndDontSave }; var cam08 = camGo.AddComponent<Camera>(); cam08.enabled = false; cam08.aspect = 16f / 9f;
        float barLo = 0f, barHi = 1f; foreach (var b in V01GameBuild.D().letterbox) { if (b.anchor_min[1] < 0.5f) barLo = Mathf.Max(barLo, b.anchor_max[1]); else barHi = Mathf.Min(barHi, b.anchor_min[1]); }
        Transform rHand08 = Deep(a08, "mixamorig:RightHand"); var toast = new StringBuilder(); int cupFirst = -1, handFirst = -1, cupSeenBefore = 0, hand08Crane = 0; float cupSwapMm = -1, cupCutMm = -1; bool swapSeen = false; var handCrane = Deep(a12, "HandCrane");
        var rowT = new Transform[ROW.Length]; for (int i = 0; i < ROW.Length; i++) rowT[i] = GameObject.Find(ROW[i]).transform;
        var deskTop = GameObject.Find("PostalOffice_MODELS/Desk/top").GetComponent<Renderer>().bounds;
        var smrs = root.transform.Find("Emilia").GetComponentsInChildren<SkinnedMeshRenderer>(true); var mesh = new Mesh(); var vs = new List<Vector3>();
        int bothCup = 0, noCup = 0, bothCrane = 0, noCrane = 0, rowWrong = 0, lampWrong = 0, armsWrong = 0; string noCupR = "", armsWrongAt = ""; int runStart = -1;
        Vector3 cupPrev = Vector3.zero, cranePrev = Vector3.zero; var swaps = new StringBuilder();
        float craneLow = 9; Vector3 craneEnd = Vector3.zero, cupEnd = Vector3.zero; float craneEndYaw = 0;
        var deskDeep = new float[14]; var deskFrames = new int[14]; var deskWho = new string[14];
        // ---- shot 13
        int f13 = (int)V01GameBuild.CutFrame(V01GameBuild.BakeShots);
        var s13 = root.transform.Find("Shot13"); var emiGo = root.transform.Find("Emilia").gameObject; var fadeT = root.transform.Find("V01_Fade/Black"); var fadeImg = fadeT != null ? fadeT.GetComponent<UnityEngine.UI.Image>() : null;
        var cmPrev = root.transform.Find("Cams/CM_" + V01GameBuild.BakeShots.ToString("00")); var cm13 = root.transform.Find("Cams/CM_" + (V01GameBuild.BakeShots + 1).ToString("00"));
        var cart13 = s13 != null ? s13.Find("Cart13") : null; var pusher13 = s13 != null ? s13.Find("Pusher13") : null; var push = pusher13 != null ? pusher13.GetComponent<Anim01Pusher>() : null; var pan = push != null ? push.animator : null;
        float lookLimit = push != null ? push.lookMax : 0f;   // (read now: the scene is reloaded before the numbers are written)
        float headTurnRoom = 0; Quaternion headPrevRoom = Quaternion.identity;
        int emiOn13 = 0, emiOffBefore = 0, s13Off = 0, s13OnBefore = 0, camTurnF = -1, fadeFirst = -1, fadeFrames = 0, craneGone13 = 0, headRun = -1, topRun = -1, pusherRun = -1;
        float camJumpMm = -1, camJumpDeg = -1, fovPrev = 0, fov13 = 0, camTurn = 0, camMove = 0, gripMax = 0, headTurn = 0, fadeLast = -1, fadeAt13 = -1, craneHeldMm = 0, cupHeldMm = 0, loadTop = 0, lookNeed = 0, lookVal = 0, lookNeedMax = 0;
        Vector3 camPrevP = Vector3.zero, cam13P = Vector3.zero, cupHeld = Vector3.zero; Quaternion camPrevR = Quaternion.identity, cam13R = Quaternion.identity, headPrev = Quaternion.identity;
        var headIn = new StringBuilder(); var topIn = new StringBuilder(); var pusherIn = new StringBuilder(); var view13 = new StringBuilder(); var obs = new List<Renderer>(); var hit = new Dictionary<string, int[]>();
        var footL = new List<Vector3>(); var footR = new List<Vector3>();
        int frames = V01GameBuild.Frames; int hidden02 = 0; var crane02 = new StringBuilder();
        // the cut frames as CharacterTest cut (V01GameBuild.CutFrame, 11-14): 07 opens on 829, 12 on 1888
        long c6 = V01GameBuild.CutFrame(6), c8 = V01GameBuild.CutFrame(8), c9 = V01GameBuild.CutFrame(9), c11 = V01GameBuild.CutFrame(11);
        // her body's jumps (the insert cheats) must fall on the camera's cuts: the hips, more than 0.3 m in a frame
        Transform hips = Deep(root.transform.Find("Emilia"), "mixamorig:Hips"); Vector3 hipsPrev = Vector3.zero; int shotPrev = -1, jumpsOff = 0; var jumps = new List<string>();
        for (int f = 0; f < frames; f++)
        {
            double t = f / 30.0; V01GameBuild.PoseAt(pd, t); int shot = V01GameBuild.ShotAt(t) + 1;
            if (hips != null)
            {
                if (shotPrev >= 0 && (hips.position - hipsPrev).magnitude > 0.3f) { bool onCut = shot != shotPrev; if (!onCut) jumpsOff++; jumps.Add("{\"frame\": " + f + ", \"t\": " + t.ToString("F3", Inv) + ", \"m\": " + (hips.position - hipsPrev).magnitude.ToString("F2", Inv) + ", \"on_a_cut\": " + (onCut ? "true" : "false") + "}"); }
                hipsPrev = hips.position; shotPrev = shot;
            }
            bool v = Vis(cupV); int hc = 0; Transform hcT = null; foreach (var h in handCups) if (Vis(h)) { hc++; hcT = h; }
            if (v && hc > 0) bothCup++;
            if (!v && hc == 0) { noCup++; if (runStart < 0) runStart = f; } else if (runStart >= 0) { noCupR += runStart + "-" + (f - 1) + " "; runStart = -1; }
            bool cv = Vis(craneV), ch = Vis(handCrane); if (cv && ch) bothCrane++; if (!cv && !ch) noCrane++;
            Vector3 cupNow = v ? Bnd(cupV).center : (hcT != null ? Bnd(hcT).center : Vector3.zero); Vector3 craneNow = cv ? Bnd(craneV).center : (ch ? Bnd(handCrane).center : Vector3.zero);
            if (f == f08) cupSwapMm = (cupNow - cupPrev).magnitude * 1000; if (f == c8) cupCutMm = (cupNow - cupPrev).magnitude * 1000;
            if (f >= 1290 && f < c8)
            {
                if (lens08 != null) lens08.Copy(); cam08.transform.SetPositionAndRotation(cm08.transform.position, cm08.transform.rotation); cam08.fieldOfView = cm08.Lens.FieldOfView; cam08.nearClipPlane = 0.03f;
                System.Func<Vector3, bool> inPic = p => { var q = cam08.WorldToViewportPoint(p); return q.z > 0.03f && q.x > 0f && q.x < 1f && q.y > barLo && q.y < barHi; };
                Transform cupT = v ? cupV : hcT; bool cupOn = false, handOn = false; Vector3 basePt = Vector3.zero, vp = Vector3.zero;
                if (cupT != null)
                {
                    var b = Bnd(cupT); basePt = new Vector3(b.center.x, b.min.y, b.center.z); vp = cam08.WorldToViewportPoint(basePt);
                    for (int i = 0; i < 8; i++) if (inPic(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z))) cupOn = true;
                }
                if (a08.gameObject.activeSelf && rHand08 != null) foreach (var j in rHand08.GetComponentsInChildren<Transform>()) if (inPic(j.position)) handOn = true;
                if (a08.gameObject.activeSelf && Vis(Deep(a08, "HandCrane"))) hand08Crane++;
                if (cupOn && cupFirst < 0) cupFirst = f; if (handOn && handFirst < 0) handFirst = f; if (cupOn && f < f08) cupSeenBefore++; if (f == f08 - 1 || f == f08) swapSeen |= cupOn;
                toast.Append((toast.Length > 0 ? ",\n" : "") + "   {\"f\": " + f + ", \"v01_s\": " + t.ToString("F4", Inv) + ", \"cup\": \"" + (v ? "V01" : (hcT != null ? "hand" : "none")) + "\", \"pos\": " + V(basePt)
                    + ", \"viewport\": [" + vp.x.ToString("F4", Inv) + ", " + vp.y.ToString("F4", Inv) + "], \"on_screen\": " + (cupOn ? "true" : "false") + ", \"hand_on_screen\": " + (handOn ? "true" : "false") + "}");
            }
            if (f == 708 || f == 750 || f == f08 || f == c6 || f == c8 || f == c9 || f == c11)
                swaps.Append("   {\"frame\": " + f + ", \"t\": " + t.ToString("F2", Inv) + ", \"shot\": " + shot + ", \"cup\": \"" + (v ? "V01" : (hcT != null ? "hand" : "none")) + "\", \"cup_moved_mm\": " + ((cupNow - cupPrev).magnitude * 1000).ToString("F2", Inv)
                    + ", \"crane\": \"" + (cv ? "V01" : (ch ? "hand" : "none")) + "\", \"crane_moved_mm\": " + ((craneNow - cranePrev).magnitude * 1000).ToString("F2", Inv) + "},\n");
            cupPrev = cupNow; cranePrev = craneNow;
            if (f >= 90 && f <= 227)
            {
                var q = craneV.rotation; var e = craneV.eulerAngles;
                crane02.Append((crane02.Length > 0 ? ",\n" : "") + "   {\"frame\": " + f + ", \"v01_s\": " + t.ToString("F4", Inv) + ", \"drawn\": " + (cv ? "true" : "false") + ", \"origin\": " + V(craneV.position)
                    + ", \"quat\": [" + q.x.ToString("F5", Inv) + ", " + q.y.ToString("F5", Inv) + ", " + q.z.ToString("F5", Inv) + ", " + q.w.ToString("F5", Inv) + "], \"euler\": [" + e.x.ToString("F3", Inv) + ", " + e.y.ToString("F3", Inv) + ", " + e.z.ToString("F3", Inv) + "], \"scale\": " + craneV.lossyScale.x.ToString("F5", Inv) + "}");
            }
            bool rowShould = !(shot == 6 || shot == 9); for (int i = 0; i < 6; i++) if (rowT[i].gameObject.activeInHierarchy != rowShould) rowWrong++;
            if (rowT[6].gameObject.activeInHierarchy != (shot != 9)) lampWrong++;
            bool w6 = a06.gameObject.activeSelf != (f >= 708 && f < c6), w9 = a09.gameObject.activeSelf != (shot == 9), w12 = a12.gameObject.activeSelf != (shot >= 12);   // 12's hand stays through 13
            bool w8 = a08 != null && a08.gameObject.activeSelf != (f >= f08 && f < c8);
            bool w2 = a02 != null && a02.gameObject.activeSelf != (f >= 90 && f < 228);
            if (w2 || w6 || w8 || w9 || w12) { armsWrong++; armsWrongAt += f + " "; }
            if (a02 != null && a02.gameObject.activeSelf)
            {
                foreach (var h in new[] { Deep(a02, "HandCup"), Deep(a02, "HandCrane") }) if (Vis(h)) hidden02++;
                if (rHand != null && cv) foreach (var j in rHand.GetComponentsInChildren<Transform>()) { float dd = Mathf.Sqrt(Bnd(craneV).SqrDistance(j.position)); if (dd < handCrane02) { handCrane02 = dd; handCrane02F = f; } }
            }
            if (shot == 12 && ch)
            {
                var b = Bnd(handCrane); if (f >= f13 - 17 && b.min.y < craneLow) craneLow = b.min.y;
                if (f == f13 - 1) { craneEnd = handCrane.position; craneEndYaw = handCrane.eulerAngles.y; var cb = Bnd(handCups[2]); cupEnd = cb.center; cupEnd.y = cb.min.y; cupHeld = handCups[2].position; }
            }
            if (f == f13 - 1 && cmPrev != null) { camPrevP = cmPrev.position; camPrevR = cmPrev.rotation; fovPrev = cmPrev.GetComponent<Camera>().fieldOfView; }
            if (f < f13) { if (!emiGo.activeInHierarchy) emiOffBefore++; if (s13 != null && s13.gameObject.activeInHierarchy) s13OnBefore++; }
            else if (cm13 != null)
            {
                int k = f - f13;
                if (emiGo.activeInHierarchy) emiOn13++; if (s13 == null || !s13.gameObject.activeInHierarchy) s13Off++;
                // 12's hand, crane and cup lie where the clip left them
                if (ch) craneHeldMm = Mathf.Max(craneHeldMm, (handCrane.position - craneEnd).magnitude * 1000f); else craneGone13++;
                cupHeldMm = Mathf.Max(cupHeldMm, (handCups[2].position - cupHeld).magnitude * 1000f);
                // the POV
                var cp = cm13.position; var cr = cm13.rotation;
                if (k == 0) { camJumpMm = (cp - camPrevP).magnitude * 1000f; camJumpDeg = Quaternion.Angle(cr, camPrevR); fov13 = cm13.GetComponent<Camera>().fieldOfView; }
                else { float sp = Quaternion.Angle(cr, cam13R) * 30f; if (sp > camTurn) { camTurn = sp; camTurnF = f; } camMove = Mathf.Max(camMove, (cp - cam13P).magnitude * 30f); }
                cam13P = cp; cam13R = cr;
                if (k % 15 == 0 || f == frames - 1) { var vw = V01GameBuild.ViewAt(k / 30f); view13.Append((view13.Length > 0 ? ", " : "") + "{\"s\": " + N(k / 30f) + ", \"yaw_right\": " + N(vw.yaw, "F1") + ", \"pitch_up\": " + N(vw.pitch, "F1") + ", \"roll\": " + N(vw.roll, "F1") + ", \"eye_y\": " + N(vw.pos.y, "F3") + "}"); }
                // the fade
                float fa = fadeImg != null ? fadeImg.color.a : -1f; if (k == 0) fadeAt13 = fa; if (fa > 0.001f) { fadeFrames++; if (fadeFirst < 0) fadeFirst = f; } if (f == frames - 1) fadeLast = fa;
                if (cart13 != null && pusher13 != null && pan != null)
                {
                    if (k == 0)
                    {
                        foreach (var r in cart13.Find("Load").GetComponentsInChildren<Renderer>()) loadTop = Mathf.Max(loadTop, r.bounds.max.y);
                        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        {
                            if (!r.enabled || r.transform.IsChildOf(root.transform) || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                            var ob = r.bounds; if (ob.size.x > 5f || ob.size.z > 5f) continue; obs.Add(r);
                        }
                    }
                    // against the room: the cart's body (1.19 x 0.73 m, up to 1 m), the pile above it, the pusher (0.56 x 0.44 m)
                    var cc = new Vector2(cart13.position.x, cart13.position.z); var pc = new Vector2(pusher13.position.x, pusher13.position.z); float yw = cart13.eulerAngles.y;
                    foreach (var r in obs)
                    {
                        var ob = r.bounds; string what = null;
                        if (ob.max.y > 0.05f && ob.min.y < 1.0f && Hits(cc, yw, 0.595f, 0.365f, ob)) what = "cart";
                        else if (ob.max.y > 1.0f && ob.min.y < loadTop && Hits(cc, yw, 0.40f, 0.30f, ob)) what = "pile";
                        else if (ob.max.y > 0.05f && ob.min.y < 1.9f && Hits(pc, yw, 0.28f, 0.22f, ob)) what = "pusher";
                        if (what == null) continue; string key = what + " x " + Where(r.transform); int[] v2; if (!hit.TryGetValue(key, out v2)) { v2 = new[] { 0, f }; hit[key] = v2; } v2[0]++;
                    }
                    // his hands on the handle, his head, his feet
                    var lh = pan.GetBoneTransform(HumanBodyBones.LeftHand); var rh = pan.GetBoneTransform(HumanBodyBones.RightHand); var head = pan.GetBoneTransform(HumanBodyBones.Head);
                    gripMax = Mathf.Max(gripMax, Mathf.Max((lh.position - push.gripLeft.position).magnitude, (rh.position - push.gripRight.position).magnitude) * 1000f);
                    var hr = Quaternion.Inverse(pusher13.rotation) * head.rotation; if (k > 0) { headTurn = Mathf.Max(headTurn, Quaternion.Angle(hr, headPrev) * 30f); headTurnRoom = Mathf.Max(headTurnRoom, Quaternion.Angle(head.rotation, headPrevRoom) * 30f); } headPrev = hr; headPrevRoom = head.rotation;
                    lookNeed = push.lookTarget != null ? Vector3.Angle(pusher13.forward, push.lookTarget.position - head.position) : -1f; lookVal = push.look; if (push.look > 0.5f) lookNeedMax = Mathf.Max(lookNeedMax, lookNeed);
                    footL.Add(pan.GetBoneTransform(HumanBodyBones.LeftFoot).position); footR.Add(pan.GetBoneTransform(HumanBodyBones.RightFoot).position);
                    // what the POV frames (between the bars; not tested for what stands in between)
                    var lens13 = cm13.GetComponent<V01CamLens>(); if (lens13 != null) lens13.Copy();
                    cam08.transform.SetPositionAndRotation(cp, cr); cam08.fieldOfView = cm13.GetComponent<CinemachineCamera>().Lens.FieldOfView; cam08.nearClipPlane = 0.03f;
                    System.Func<Vector3, bool> inPic13 = pt => { var q = cam08.WorldToViewportPoint(pt); return q.z > 0.03f && q.x > 0f && q.x < 1f && q.y > barLo && q.y < barHi; };
                    Range(ref headRun, inPic13(head.position), f, headIn); Range(ref topRun, inPic13(new Vector3(cart13.position.x, loadTop, cart13.position.z)), f, topIn);
                    Range(ref pusherRun, inPic13(pusher13.position + Vector3.up * 1.0f), f, pusherIn);
                }
            }
            if (f % 3 == 0 && f >= 90 && f < 1890)
            {
                float deep = 0; string who = "";
                foreach (var s in smrs)
                {
                    if (!s.enabled || !s.gameObject.activeInHierarchy) continue; s.BakeMesh(mesh, true); mesh.GetVertices(vs); var m = s.transform.localToWorldMatrix;
                    for (int i = 0; i < vs.Count; i++)
                    {
                        var w = m.MultiplyPoint3x4(vs[i]);
                        if (w.y > deskTop.min.y + 0.003f && w.y < deskTop.max.y - 0.003f && w.z > deskTop.min.z && w.x > deskTop.min.x && w.x < deskTop.max.x) { float dz = w.z - deskTop.min.z; if (dz > deep) { deep = dz; who = s.name; } }
                    }
                }
                if (deep > 0.002f) { deskFrames[shot]++; if (deep > deskDeep[shot]) { deskDeep[shot] = deep; deskWho[shot] = who + " " + t.ToString("F2", Inv); } }
            }
        }
        Range(ref headRun, false, frames, headIn); Range(ref topRun, false, frames, topIn); Range(ref pusherRun, false, frames, pusherIn);
        // feet: a foot counts as down within 2 cm of its lowest; how far it moves on the floor in a frame while down, and after the stop
        float slide = 0, slideAfter = 0; int stopK = V01GameBuild.StopF, slideK = -1; var slidePart = new float[3]; int turnK = V01GameBuild.TurnF, brakeK = V01GameBuild.BrakeF;
        foreach (var ft in new[] { footL, footR })
        {
            if (ft.Count < 2) continue; float low = 9; foreach (var q in ft) low = Mathf.Min(low, q.y);
            for (int k = 1; k < ft.Count; k++)
            {
                var dv = ft[k] - ft[k - 1]; float m = new Vector2(dv.x, dv.z).magnitude * 1000f;
                if (k > stopK + 1) slideAfter = Mathf.Max(slideAfter, dv.magnitude * 1000f);
                else if (ft[k].y < low + 0.02f && ft[k - 1].y < low + 0.02f) { int part = k <= turnK ? 0 : (k <= brakeK ? 1 : 2); slidePart[part] = Mathf.Max(slidePart[part], m); if (m > slide) { slide = m; slideK = k; } }
            }
        }
        var hits = new List<string>(); foreach (var kv in hit) hits.Add("{\"what\": \"" + kv.Key.Replace("\"", "'") + "\", \"frames\": " + kv.Value[0] + ", \"first_frame\": " + kv.Value[1] + "}");
        Object.DestroyImmediate(mesh); Object.DestroyImmediate(camGo);
        V01GameBuild.Reload(); var sc2 = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); int rowBack = 0, hidBack = 0;
        foreach (var n in ROW) { var go = GameObject.Find(n); if (go != null && go.activeInHierarchy) rowBack++; }
        foreach (var h in V01GameBuild.HIDE) { var go = GameObject.Find(h); if (go != null && go.activeInHierarchy) hidBack++; }
        GameObject v01 = null, txt = null; foreach (var g in sc2.GetRootGameObjects()) { if (g.name == V01GameBuild.ROOT) v01 = g; if (g.name == V01GameBuild.CANVAS) txt = g; }
        var js = new StringBuilder();
        js.Append("{\n \"what\": \"V01 (paper crane cutscene) rebuilt in the game project's real room, scene " + V01GameBuild.SCENE + ": shots 01-12 from the clip baked in CharacterTest (Crane01V2Build.Bake, 68.9 s), shot 13 (the cart, the sigh, the fade to black, user 11-14 14:35) made in the game project (V01GameBuild), " + N(V01GameBuild.D().end, "F3") + " s in all. MCP measurement, every frame at 30 fps in Edit mode (V01GameCheck.Run).\",\n");
        js.Append(" \"date\": \"" + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\",\n");
        js.Append(" \"build\": \"" + build.Replace("\r", "").Replace("\\", "/").Replace("\"", "'").Replace("\n", " | ") + "\",\n");
        { var cf = new List<string>(); for (int i = 0; i < V01GameBuild.D().cut.Length; i++) cf.Add(V01GameBuild.CutFrame(i).ToString(Inv));
          js.Append(" \"cuts\": {\"frames\": [" + string.Join(", ", cf.ToArray()) + "], \"hips_jumps_over_30cm_a_frame\": [" + string.Join(", ", jumps.ToArray()) + "], \"jumps_off_a_cut\": " + jumpsOff + ", \"note\": \"the camera cuts on the frames CharacterTest cut on (its shot clips start at the float cut times: 20.1, 21.6, 27.6, 58.9, 62.9 one frame later than rounding, 11-14); her body (hips) jumps (the insert cheats) must be on a cut\"},\n"); }
        js.Append(" \"bodhi_cup\": {\"frames\": " + frames + ", \"V01_cup_and_hand_cup_both_drawn\": " + bothCup + ", \"no_cup_drawn\": " + noCup + ", \"no_cup_ranges\": \"" + noCupR.Trim() + "\"},\n");
        js.Append(" \"crane\": {\"V01_crane_and_hand_crane_both_drawn\": " + bothCrane + ", \"no_crane_drawn\": " + noCrane + "},\n");
        js.Append(" \"swaps\": [\n" + swaps.ToString().TrimEnd('\n', ',') + "\n ],\n");
        js.Append(" \"team_objects_switched\": {\"front_row_wrong_state_frames\": " + rowWrong + ", \"lamp_wrong_state_frames\": " + lampWrong + ", \"arms_on_off_wrong_frames\": " + armsWrong + ", \"arms_wrong_at\": \"" + armsWrongAt.Trim() + "\", \"after_reload_active\": " + rowBack + ", \"of\": " + ROW.Length
            + ", \"hide_list_active_after_reload\": " + hidBack + ", \"hide_list\": " + V01GameBuild.HIDE.Length + ", \"scene_dirty_after_reload\": " + (sc2.isDirty ? "true" : "false") + ", \"V01_root_active_at_rest\": " + (v01.activeSelf ? "true" : "false") + ", \"V01_Text_active_at_rest\": " + (txt.activeSelf ? "true" : "false") + "},\n");
        js.Append(" \"shot02_hand\": {\"clip\": \"A_Bodhi_FP_V01_Halt, V01 3.0-7.6 s (f90-227)\", \"hand_props_drawn_frames\": " + hidden02 + ", \"right_hand_joints_to_crane_box_min_mm\": " + (handCrane02 * 1000).ToString("F1", Inv) + ", \"at_frame\": " + handCrane02F + ", \"note\": \"joint centres against the crane's bounding box (not the mesh): 0 means a joint centre is inside the box\"},\n");
        string craneMesh02 = "?";   // r10: the mesh in the scene (SM_PaperCrane_v3 since 11-15, the baked data names v2)
        foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (g.name == V01GameBuild.ROOT) { var ct = g.transform.Find("Props/PR_Crane"); var cmf = ct != null ? ct.GetComponent<MeshFilter>() : null; if (cmf != null && cmf.sharedMesh != null) craneMesh02 = cmf.sharedMesh.name; }
        js.Append(" \"shot02_crane\": {\"note\": \"V01's own crane (Props/PR_Crane, mesh " + craneMesh02 + ", origin = the middle of its bottom) in Unity world space, V01 3.0-7.6 s; quat = x, y, z, w; euler = Unity eulerAngles\", \"frames\": [\n" + crane02 + "\n ]},\n");
        js.Append(" \"shot08_cup\": {\"note\": \"08 end, the toast (board V->H-06): from f" + f08 + " (44.0 s) to the cut into 09 (f" + c8 + ") V01's own cup is not drawn and the cup is in his right hand (BodhiArms_08, A_Bodhi_FP_V01_Toast, HandCup). Through CM_08 (the baked camera), between the bars (viewport y " + barLo.ToString("F2", Inv) + ".." + barHi.ToString("F2", Inv) + "). pos = the drawn cup's bounding box: middle of its bottom; on_screen = a corner of that box in the picture; hand_on_screen = a joint centre of his right hand in the picture\", "
            + "\"clip_first_frame\": " + f08 + ", \"cut_into_09_frame\": " + c8 + ", \"cup_first_on_screen_frame\": " + cupFirst + ", \"hand_first_on_screen_frame\": " + handFirst + ", \"frames_V01_cup_on_screen_before_the_swap\": " + cupSeenBefore
            + ", \"cup_on_screen_at_the_swap\": " + (swapSeen ? "true" : "false") + ", \"cup_moved_mm_at_the_swap\": " + cupSwapMm.ToString("F1", Inv) + ", \"cup_moved_mm_at_the_cut_into_09\": " + cupCutMm.ToString("F1", Inv) + ", \"hand_crane_drawn_frames\": " + hand08Crane + ", \"frames\": [\n" + toast + "\n ]},\n");
        js.Append(" \"shot12_end\": {\"hand_crane_pos\": " + V(craneEnd) + ", \"hand_crane_yaw\": " + craneEndYaw.ToString("F2", Inv) + ", \"hand_crane_lowest_y\": " + craneLow.ToString("F4", Inv) + ", \"blotter_top_y\": 0.8115, \"hand_cup_bottom\": " + V(cupEnd) + ", \"desk_top_y\": " + deskTop.max.y.ToString("F4", Inv) + "},\n");
        js.Append(" \"shot13\": {\"note\": \"made in the game project: one Bodhi POV shot after the baked clip's last frame. A coworker (a new instance of the scene's Synty office worker) wheels in the team's Service_Cart piled with Anim01's coloured mail and looks at Bodhi; the POV looks up, follows, climbs the pile, then sags (the sigh) while the picture goes black\", "
            + "\"first_frame\": " + f13 + ", \"frames\": " + (frames - f13) + ", \"seconds\": " + N((frames - f13) / 30f, "F3") + ", \"scene_end_s\": " + N(V01GameBuild.D().end, "F4") + ",\n"
            + "  \"pov\": {\"joins_12_mm\": " + N(camJumpMm, "F1") + ", \"joins_12_deg\": " + N(camJumpDeg) + ", \"lens_12_end\": " + N(fovPrev) + ", \"lens_13\": " + N(fov13) + ", \"fastest_turn_deg_s\": " + N(camTurn, "F1") + ", \"at_frame\": " + camTurnF + ", \"fastest_move_m_s\": " + N(camMove, "F3")
            + ", \"pusher_head_in_the_picture_frames\": \"" + headIn.ToString().Trim() + "\", \"pusher_chest_in_the_picture_frames\": \"" + pusherIn.ToString().Trim() + "\", \"pile_top_in_the_picture_frames\": \"" + topIn.ToString().Trim() + "\", \"in_the_picture_note\": \"a point between the bars; not tested for what stands in front of it\", \"gaze\": [" + view13 + "]},\n"
            + "  \"emilia_drawn_frames_in_13\": " + emiOn13 + ", \"emilia_off_frames_before_13\": " + emiOffBefore + ", \"cart_group_off_frames_in_13\": " + s13Off + ", \"cart_group_on_frames_before_13\": " + s13OnBefore + ",\n"
            + "  \"cart\": {\"stops_at_frame\": " + (f13 + stopK) + ", \"pile_top_y\": " + N(loadTop, "F3") + ", \"ceiling_y\": 5.23, \"room_things_tested\": " + obs.Count + ", \"touching\": [" + string.Join(", ", hits.ToArray()) + "], \"touching_note\": \"from above: the cart's box (1.19 x 0.73 m, floor to 1 m), the pile's (0.80 x 0.60 m, above 1 m) and the pusher's (0.56 x 0.44 m) against each room renderer's bounding box (a turned thing's box is larger than the thing)\"},\n"
            + "  \"pusher\": {\"hand_to_grip_max_mm\": " + N(gripMax, "F1") + ", \"foot_slide_while_down_max_mm_per_frame\": " + N(slide, "F1") + ", \"at_shot_frame\": " + slideK + ", \"foot_slide_max_by_part_mm_per_frame\": {\"straight_to_" + turnK + "\": " + N(slidePart[0], "F1") + ", \"turn_to_" + brakeK + "\": " + N(slidePart[1], "F1") + ", \"braking_to_" + stopK + "\": " + N(slidePart[2], "F1") + "}" + ", \"foot_move_after_the_stop_max_mm_per_frame\": " + N(slideAfter, "F2")
            + ", \"head_fastest_turn_against_his_body_deg_s\": " + N(headTurn, "F1") + ", \"head_fastest_turn_in_the_room_deg_s\": " + N(headTurnRoom, "F1") + ", \"look_at_the_end\": " + N(lookVal) + ", \"angle_to_bodhi_at_the_end_deg\": " + N(lookNeed, "F1") + ", \"angle_to_bodhi_max_while_looking_deg\": " + N(lookNeedMax, "F1") + ", \"look_limit_deg\": " + N(lookLimit, "F0") + "},\n"
            + "  \"fade\": {\"seconds\": " + N(V01GameBuild.FADE_S) + ", \"alpha_on_13s_first_frame\": " + N(fadeAt13, "F3") + ", \"first_frame_with_black\": " + fadeFirst + ", \"frames_with_black\": " + fadeFrames + ", \"alpha_on_the_last_frame\": " + N(fadeLast, "F3") + "},\n"
            + "  \"hand_of_12_held\": {\"crane_moved_max_mm\": " + N(craneHeldMm) + ", \"cup_moved_max_mm\": " + N(cupHeldMm) + ", \"crane_not_drawn_frames\": " + craneGone13 + "}},\n");
        js.Append(" \"emilia_in_the_desk_slab\": {\"note\": \"vertices of Emilia inside the real desk top (y " + deskTop.min.y.ToString("F3", Inv) + ".." + deskTop.max.y.ToString("F3", Inv) + ", z > " + deskTop.min.z.ToString("F3", Inv)
            + "), every 3rd frame, 3.0-63.0 s; 06 and 09 are the insert cheat (she stands 31 cm further in, the camera sees only the hands); the same marks as CharacterTest r6\", \"by_shot\": [");
        for (int s = 1; s <= 12; s++) js.Append((s > 1 ? ", " : "") + "{\"shot\": " + s + ", \"frames\": " + deskFrames[s] + ", \"deepest_mm\": " + (deskDeep[s] * 1000).ToString("F0", Inv) + ", \"where\": \"" + deskWho[s] + "\"}");
        js.Append("]}\n}\n");
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../ImPossible-Characters/docs/checks/ingame/v01_game_unity.json")); File.WriteAllText(path, js.ToString());
        return js.ToString();
    }
}
