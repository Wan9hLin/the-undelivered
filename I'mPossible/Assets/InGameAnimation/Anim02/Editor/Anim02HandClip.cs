// Anim02 W4: Bodhi's right hand lays the hand-written envelope into the "Worth Delivering" basket (user 2026-11-26 r2:
// "from the pose where the right hand has put the stamp down, straight on, it puts the letter softly into Worth
// Delivering; the other letters were tossed, this one is laid in").
//
// The clip A_Bodhi_FP_Anim02_Place is made here, in Unity, from poses the earlier clips already hold (the arms rig is
// generic: every clip keys the bones' local transforms):
//   frame 0        the last frame of Stop: the stamp stands on the desk on his right, the right hand on it, the left
//                  hand on the desk
//   F_OFF..F_OVER  the right hand opens off the stamp and comes over the envelope's near edge
//   F_GRIP         the grip: the left hand's letter grip of Work_A (thumb under the near edge, as picking up a magazine;
//                  the hand rules were measured for it in docs/checks/ingame/fp2_loops.json), mirrored onto the right hand
//   F_LIFT..F_DOWN the envelope's own path (LetterAt) from the pile to its place in the basket; the hand is where that
//                  path puts it, the body leans to the right with it (the hips' bone, as the Blender clips key the torso)
//   F_OPEN         the fingers open; the hand lifts a little and stays over the envelope
// r3 (user 2026-11-26: the hand went through the basket's front wall; "the hand goes only as far as it does not overlap,
// then drops the letter"): the hand stops over the basket with the envelope Release above its place, every vertex of the
// arms over the basket's footprint at least CLEAR above the rim (Build bakes the arms' meshes on every frame and raises
// Release until they are); at F_OPEN the fingers open and the hand draws back towards the body so the thumb leaves the
// envelope's near edge, then lifts away; from F_FALL the envelope drops by itself, near edge first, and lies in its place
// at F_LAND (the drop sound is there).
// The stamp stays where Stop left it, the left hand stays on the desk (two-bone IK against the lean).
// The same LetterAt drives the envelope prop in the stage clip (Anim02GameBuild.WriteStage), so hand and paper agree.
// Hand rules (CLAUDE.md, 2026-11-12): the wrist's bend (forearm against wrist -> middle knuckle) is measured on every
// frame for both hands and returned in the log (docs/checks/ingame/anim02_r2.json).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Anim02HandClip
{
    public const string CLIP = Anim02GameBuild.DIR + "A_Bodhi_FP_Anim02_Place.anim";
    public const int NF = 95;
    public const int F_STILL = 5, F_OFF = 11, F_OVER = 24, F_GRIP = 32, F_LIFT = 40, F_ABOVE = 66, F_DOWN = 75, F_OPEN = 78;
    public const int F_FALL = F_OPEN + 3, F_LAND = F_FALL + 8;
    const float RELEASE0 = 0.10f, CLEAR = 0.008f, BACK = 0.04f, AWAY = 0.05f;
    /// <summary>Metres above its place in the basket where the hand lets the envelope go (Build raises it from RELEASE0
    /// until the arms clear the rim), and the horizontal direction from the envelope towards the hand there.</summary>
    public static float Release = RELEASE0; public static Vector3 Back = Vector3.forward;
    const int G_REST = 0, G_GRIP = 31;                  // Work_A frames of the left hand that are mirrored (rest on the letter, the grip)
    const int F_LEAN0 = 34, F_LEAN1 = 64;
    // The body leans to his right with the head (the Pan camera leans the same). It has to be this far: the basket is
    // 0.96 m from the right shoulder and the arm is 0.54 m to the wrist; and only with the shoulder nearly behind the
    // basket does the forearm keep the hand's direction while the envelope turns the 39 deg the basket stands at.
    public static readonly Vector3 LEAN = new Vector3(-0.40f, -0.12f, 0f);
    const float LEFT_SLIDE = 0.6f, TWIST = 0f;      // (a 12 deg turn of the body put the forearm 56 deg to his right at the basket: wrist 30 deg)       // the left hand slides along the desk with the body, this share of the lean
    const float LIFT = 0.09f, ABOVE = 0.05f, ARC = 0.10f;      // the arc clears the stamp that stands beside the pile (its knob is 0.99 m high)
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static float Sm(float a, float b, float f) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((f - a) / Mathf.Max(1e-4f, b - a))); }
    static Quaternion Mir(Quaternion q) { return new Quaternion(q.x, -q.y, -q.z, q.w); }       // reflected in the plane x = const

    /// <summary>The envelope at clip frame f: on the pile (p0, r0) until the grip, lifted, carried in a low arc, lowered
    /// slowly to Release over its place in the basket (p1, r1), held there until the hand has let go, then dropped.</summary>
    public static void LetterAt(float f, Vector3 p0, Quaternion r0, Vector3 p1, Quaternion r1, out Vector3 pos, out Quaternion rot)
    {
        if (f <= F_GRIP) { pos = p0; rot = r0; return; }
        float k = Sm(F_LIFT, F_ABOVE, f), down = Sm(F_ABOVE, F_DOWN, f);
        Vector3 a = p0 + Vector3.up * (LIFT * Sm(F_GRIP, F_LIFT, f));
        Vector3 b = p1 + Vector3.up * (Release + ABOVE * (1f - down));
        pos = Vector3.Lerp(a, b, k) + Vector3.up * (ARC * Mathf.Sin(Mathf.PI * k));
        rot = Quaternion.Slerp(r0, r1, Sm(F_LIFT + 10, F_ABOVE, f));      // it turns late, as the forearm swings round
        if (f > F_FALL)
        {   // paper falls slower than a stone, and its near edge, the last one held, dips first
            float s = Mathf.Clamp01((f - F_FALL) / (float)(F_LAND - F_FALL));
            pos = p1 + Vector3.up * (Release * (1f - Mathf.Pow(s, 1.7f))) - Back * (0.01f * s);
            rot = Quaternion.AngleAxis(6f * Mathf.Sin(Mathf.PI * s), Vector3.Cross(Vector3.up, Back)) * r1;
        }
    }

    /// <summary>The envelope at every clip frame as the last Build() left it in the hand (null before a Build in this
    /// editor session: LetterSample then falls back on the plain path).</summary>
    public static Vector3[] LetterPos; public static Quaternion[] LetterRot;
    public static void LetterSample(float f, Vector3 p0, Quaternion r0, Vector3 p1, Quaternion r1, out Vector3 pos, out Quaternion rot)
    {
        if (LetterPos == null) { LetterAt(f, p0, r0, p1, r1, out pos, out rot); return; }
        f = Mathf.Clamp(f, 0f, NF); int a = Mathf.Min((int)f, NF - 1); float k = f - a;
        pos = Vector3.Lerp(LetterPos[a], LetterPos[a + 1], k); rot = Quaternion.Slerp(LetterRot[a], LetterRot[a + 1], k);
    }

    struct Key { public Vector3 wrist; public Quaternion hand; public Quaternion[] finger; }

    public static string Build(GameObject arms, Vector3 p0, Quaternion r0, Vector3 p1, Quaternion r1, Transform rim = null)
    {
        var sb = new StringBuilder();
        Release = RELEASE0;
        var stop = Anim02GameBuild.ArmClip("Stop"); var workA = Anim02GameBuild.ArmClip("Work_A");
        if (stop == null || workA == null) return "missing Stop / Work_A";
        Func<string, Transform> B = n => Anim02GameBuild.Deep(arms.transform, "mixamorig:" + n);
        Transform hips = B("Hips"), la = B("LeftArm"), lf = B("LeftForeArm"), lh = B("LeftHand"), ra = B("RightArm"), rf = B("RightForeArm"), rh = B("RightHand");
        Transform lmid = B("LeftHandMiddle1"), rmid = B("RightHandMiddle1");
        Transform stamp = Anim02GameBuild.Deep(arms.transform, "HandStamp"), handLetter = Anim02GameBuild.Deep(arms.transform, "HandLetter");
        if (hips == null || rh == null || lh == null || stamp == null || handLetter == null) return "the arms rig lacks a bone or prop node";

        // the right hand's finger bones (parents first) and their left partners
        var rBones = new List<Transform>(); var lBones = new List<Transform>();
        foreach (var t in rh.GetComponentsInChildren<Transform>(true))
        {
            if (t == rh || !t.name.StartsWith("mixamorig:RightHand")) continue;
            var o = Anim02GameBuild.Deep(lh, t.name.Replace("mixamorig:Right", "mixamorig:Left")); if (o == null) return "no left partner for " + t.name;
            rBones.Add(t); lBones.Add(o);
        }
        // rest offsets from the model's bind pose: right = mirror(left) * offset
        GameObject model = null;
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/InGameAnimation/Characters/Bodhi/Models" }))
        {
            var m = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
            if (m != null && Anim02GameBuild.Deep(m.transform, "mixamorig:RightHandMiddle1") != null) { model = m; break; }
        }
        if (model == null) return "no arms model with the hand bones under Characters/Bodhi/Models";
        Func<Transform, Quaternion> restOffset = r =>
        {
            var mr = Anim02GameBuild.Deep(model.transform, r.name); var ml = Anim02GameBuild.Deep(model.transform, r.name.Replace("mixamorig:Right", "mixamorig:Left"));
            return Quaternion.Inverse(Mir(ml.rotation)) * mr.rotation;
        };
        Quaternion handOff = restOffset(rh); var fingerOff = new Quaternion[rBones.Count];
        for (int i = 0; i < rBones.Count; i++) fingerOff[i] = restOffset(rBones[i]);
        {   // how symmetric the bind pose is: the right knuckle against the mirrored left one, in the wrists' frames
            var mr = Anim02GameBuild.Deep(model.transform, "mixamorig:RightHand"); var ml = Anim02GameBuild.Deep(model.transform, "mixamorig:LeftHand");
            Vector3 dl = Anim02GameBuild.Deep(model.transform, "mixamorig:LeftHandMiddle1").position - ml.position, dr = Anim02GameBuild.Deep(model.transform, "mixamorig:RightHandMiddle1").position - mr.position;
            sb.AppendLine("bind pose (" + AssetDatabase.GetAssetPath(model) + "): right knuckle against the mirrored left one " + ((new Vector3(-dl.x, dl.y, dl.z) - dr).magnitude * 1000f).ToString("F2", Inv) + " mm");
        }

        float mirrorX = p0.x;      // the envelope's own middle: the left hand's grip lands on the mirrored spot of the same envelope
        Func<Key> right = () => new Key { wrist = rh.position, hand = rh.rotation, finger = rBones.ConvertAll(t => t.localRotation).ToArray() };
        Func<Key> mirrored = () =>
        {
            var k = new Key { wrist = new Vector3(2f * mirrorX - lh.position.x, lh.position.y, lh.position.z), hand = Mir(lh.rotation) * handOff, finger = new Quaternion[rBones.Count] };
            var world = new Dictionary<Transform, Quaternion>(); world[rh] = k.hand;
            for (int i = 0; i < rBones.Count; i++)
            {
                Quaternion w = Mir(lBones[i].rotation) * fingerOff[i]; world[rBones[i]] = w;
                k.finger[i] = Quaternion.Inverse(world[rBones[i].parent]) * w;
            }
            return k;
        };

        float stopEnd = stop.length - 1f / 60f;
        workA.SampleAnimation(arms, G_REST / 30f); Key kOver = mirrored(); kOver.wrist += Vector3.up * 0.02f;
        workA.SampleAnimation(arms, G_GRIP / 30f); Key kGrip = mirrored();
        // The mirrored grip points 39 deg to his left of the envelope's upright; the envelope turns 39 deg to his right on
        // its way while the forearm swings from about 35 deg left to about 45 deg right. So the hand is turned about the
        // pinch (the thumb's tip) towards his right, to share that swing between the pickup and the basket.
        {
            var lt = B("LeftHandThumb4"); Vector3 pinch = new Vector3(2f * mirrorX - lt.position.x, lt.position.y, lt.position.z);
            Quaternion turn = Quaternion.AngleAxis(GRIP_TURN, Vector3.up);
            kGrip.wrist = pinch + turn * (kGrip.wrist - pinch); kGrip.hand = turn * kGrip.hand;
            kOver.wrist = pinch + turn * (kOver.wrist - pinch); kOver.hand = turn * kOver.hand;
            sb.AppendLine("grip turned " + GRIP_TURN.ToString("F0", Inv) + " deg about the pinch " + J(pinch));
        }
        Vector3 letterAtGrip = Anim02GameBuild.Deep(handLetter, "Letter_Ordinary").position;
        {   // at the release the hand holds the envelope as at the grip, the envelope lying as in the basket
            Vector3 w = (r1 * Quaternion.Inverse(r0)) * (kGrip.wrist - p0); w.y = 0f;
            Back = w.sqrMagnitude > 1e-6f ? w.normalized : Vector3.forward;
        }
        // the basket's rim: its outer footprint and its top in the rim's own frame, and the arms' meshes to test against it
        Bounds rimBox = new Bounds(); bool hasRim = false;
        if (rim != null) { var mf = rim.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) { rimBox = mf.sharedMesh.bounds; hasRim = true; } }
        var skins = new List<SkinnedMeshRenderer>(); foreach (var r in arms.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skins.Add(r);
        var baked = new Mesh(); var verts = new List<Vector3>();
        sb.AppendLine(hasRim ? "basket rim " + rim.name + ": top " + rim.TransformPoint(new Vector3(rimBox.center.x, rimBox.max.y, rimBox.center.z)).y.ToString("F3", Inv) + " m, the envelope's place " + p1.y.ToString("F3", Inv) + " m; arms meshes " + skins.Count : "no basket rim given: the release height is not checked");
        stop.SampleAnimation(arms, stopEnd); Key k0 = right();
        Vector3 head0 = Anim02GameBuild.WORK; Vector3 hips0 = hips.position, lh0 = lh.position, stamp0 = stamp.position, hl0 = handLetter.position;
        Quaternion lh0r = lh.rotation, stamp0r = stamp.rotation, hl0r = handLetter.rotation;
        sb.AppendLine("left hand's grip (Work_A f" + G_GRIP + "): its letter is " + ((letterAtGrip - p0).magnitude * 1000f).ToString("F1", Inv) + " mm from the pile's top letter; mirrored wrist " + J(kGrip.wrist) + ", over the edge " + J(kOver.wrist) + ", on the stamp " + J(k0.wrist));

        // the curves: every transform the Stop clip keys
        var paths = new List<string>(); var seen = new HashSet<string>();
        foreach (var b in AnimationUtility.GetCurveBindings(stop)) if (b.type == typeof(Transform) && seen.Add(b.path)) paths.Add(b.path);
        var ts = new List<Transform>(); var keep = new List<string>();
        foreach (var p in paths) { var t = arms.transform.Find(p); if (t != null) { ts.Add(t); keep.Add(p); } }
        var pos = new Vector3[ts.Count][]; var rot = new Quaternion[ts.Count][];
        for (int i = 0; i < ts.Count; i++) { pos[i] = new Vector3[NF + 1]; rot[i] = new Quaternion[NF + 1]; }

        float worstR = 0f, worstL = 0f, worstReach = 0f, worstReachL = 0f; int worstRf = 0, worstLf = 0; var bends = new StringBuilder(); var yaws = new StringBuilder();
        Vector3 up = Vector3.up; float leftForearmYaw0 = Yaw(lh.position - lf.position);
        float minClear = 1f; int minClearF = -1; var tries = new StringBuilder();
        for (int attempt = 0; ; attempt++)
        {
        worstR = worstL = worstReach = worstReachL = 0f; worstRf = worstLf = 0; bends.Length = 0; yaws.Length = 0; minClear = 1f; minClearF = -1;
        // pass 0 finds the elbow's swing for each frame, then it is smoothed over time; pass 1 writes the poses
        LetterPos = new Vector3[NF + 1]; LetterRot = new Quaternion[NF + 1];
        var swing = new float[NF + 1]; var bendAt = new float[NF + 1, SWINGS];
        for (int pass = 0; pass < 2; pass++)
        {
        if (pass == 1)
        {
            // the path of swings with the least bend that does not jump: cost of a frame + 0.5 per degree changed
            var total = new float[NF + 1, SWINGS]; var from = new int[NF + 1, SWINGS];
            for (int j = 0; j < SWINGS; j++) total[0, j] = bendAt[0, j] + Mathf.Abs(SWING_LOW + j * SWING_STEP) * 10f;      // starts at 0: the pose Stop ends in
            for (int f = 1; f <= NF; f++)
                for (int j = 0; j < SWINGS; j++)
                {
                    float best = 1e9f; int bj = 0;
                    for (int i = 0; i < SWINGS; i++) { float c = total[f - 1, i] + 0.5f * Mathf.Abs(i - j) * SWING_STEP; if (c < best) { best = c; bj = i; } }
                    total[f, j] = best + bendAt[f, j]; from[f, j] = bj;
                }
            { int j = 0; for (int i = 1; i < SWINGS; i++) if (total[NF, i] < total[NF, j]) j = i;
              for (int f = NF; f >= 0; f--) { swing[f] = SWING_LOW + j * SWING_STEP; j = from[f, j]; } }
            for (int it = 0; it < 2; it++)
            {
                var sm = new float[NF + 1];
                for (int f = 0; f <= NF; f++) { float sum = 0f; int n = 0; for (int d = -2; d <= 2; d++) { int g = Mathf.Clamp(f + d, 0, NF); sum += swing[g]; n++; } sm[f] = sum / n; }
                swing = sm;
            }
            for (int f = 0; f <= NF; f++) swing[f] *= Sm(F_STILL, F_OFF + 4, f);      // none while the hand is still on the stamp
        }
        for (int f = 0; f <= NF; f++)
        {
            stop.SampleAnimation(arms, stopEnd);
            float lean = Sm(F_LEAN0, F_LEAN1, f);
            hips.position = hips0 + LEAN * lean;
            // ... and turns a little to his right about the head, so the right shoulder stays behind the camera's picture
            hips.RotateAround(head0 + LEAN * lean, Vector3.up, TWIST * lean);
            handLetter.SetPositionAndRotation(hl0, hl0r);
            // the left hand slides along the desk after the body and keeps its angle to the forearm
            float eL = HumanoidPoseFollow.TwoBone(la, lf, lh, lh0 + new Vector3(LEAN.x * LEFT_SLIDE * lean, 0f, 0f), up).magnitude;
            lh.rotation = Quaternion.AngleAxis(Yaw(lh.position - lf.position) - leftForearmYaw0, Vector3.up) * lh0r;
            // the right hand
            Vector3 wrist; Quaternion hand; Quaternion[] fingers = new Quaternion[rBones.Count];
            if (f <= F_OVER)
            {
                float s = Sm(F_OFF, F_OVER, f), open = Sm(F_STILL, F_OFF + 5, f);
                Vector3 off = k0.wrist + Vector3.up * (0.035f * Sm(F_STILL, F_OFF, f));
                wrist = Vector3.Lerp(off, kOver.wrist, s) + Vector3.up * (0.025f * Mathf.Sin(Mathf.PI * s));
                hand = Quaternion.Slerp(k0.hand, kOver.hand, s);
                for (int i = 0; i < fingers.Length; i++) fingers[i] = Quaternion.Slerp(k0.finger[i], kOver.finger[i], open);
            }
            else if (f <= F_GRIP)
            {
                float s = Sm(F_OVER, F_GRIP, f);
                wrist = Vector3.Lerp(kOver.wrist, kGrip.wrist, s); hand = Quaternion.Slerp(kOver.hand, kGrip.hand, s);
                for (int i = 0; i < fingers.Length; i++) fingers[i] = Quaternion.Slerp(kOver.finger[i], kGrip.finger[i], s);
            }
            else
            {
                // the hand is where the envelope's path puts it (it holds the envelope as at the grip)
                Vector3 lp; Quaternion lr; LetterAt(Mathf.Min(f, F_OPEN), p0, r0, p1, r1, out lp, out lr);
                Quaternion d = lr * Quaternion.Inverse(r0);
                wrist = lp + d * (kGrip.wrist - p0); hand = d * kGrip.hand;
                float open = Sm(F_OPEN, F_OPEN + 6, f);
                wrist += Back * (BACK * Sm(F_OPEN, F_OPEN + 4, f)) + Vector3.up * (AWAY * Sm(F_OPEN + 2, NF, f));
                for (int i = 0; i < fingers.Length; i++) fingers[i] = Quaternion.Slerp(kGrip.finger[i], kOver.finger[i], open);
            }
            Quaternion raBase = ra.rotation, rfBase = rf.rotation;
            float eR = HumanoidPoseFollow.TwoBone(ra, rf, rh, wrist, up).magnitude; rh.rotation = hand;
            if (pass == 0)
            {   // the elbow's swing about the shoulder-wrist line that keeps the forearm nearest the hand's direction
                Quaternion ra0 = ra.rotation; Vector3 axis = (wrist - ra.position).normalized;
                for (int j = 0; j < SWINGS; j++)
                {
                    float a = SWING_LOW + j * SWING_STEP;
                    ra.rotation = Quaternion.AngleAxis(a, axis) * ra0; rh.rotation = hand;
                    float bend = Vector3.Angle(rh.position - rf.position, rmid.position - rh.position);
                    bendAt[f, j] = bend * bend / 15f + 0.1f * Mathf.Abs(a);
                }
                ra.rotation = ra0; rh.rotation = hand;
                continue;
            }
            ra.rotation = Quaternion.AngleAxis(swing[f], (wrist - ra.position).normalized) * ra.rotation; rh.rotation = hand;
            // Mid-carry the envelope tilts with the hand: what the wrist would bend beyond 10 deg is given to the paper
            // (none of it at the pickup or over the basket, where the envelope lies flat).
            Vector3 lpos = p0; Quaternion lrot = r0;
            if (f > F_GRIP)
            {
                LetterAt(f, p0, r0, p1, r1, out lpos, out lrot);
                float ramp = f <= F_OPEN ? Sm(F_GRIP, F_GRIP + 6, f) * (1f - Sm(F_DOWN - 10, F_DOWN - 2, f)) : 0f;
                for (int it = 0; it < 4 && ramp > 0.001f; it++)
                {
                    Vector3 fa = (rh.position - rf.position).normalized, hd = (rmid.position - rh.position).normalized;
                    float excess = Mathf.Max(0f, Vector3.Angle(fa, hd) - 10f) * ramp;
                    if (excess < 0.3f) break;
                    hand = Quaternion.AngleAxis(excess, Vector3.Cross(hd, fa).normalized) * hand;
                    wrist = lpos + (hand * Quaternion.Inverse(kGrip.hand)) * (kGrip.wrist - p0);
                    ra.rotation = raBase; rf.rotation = rfBase;
                    eR = HumanoidPoseFollow.TwoBone(ra, rf, rh, wrist, up).magnitude;
                    ra.rotation = Quaternion.AngleAxis(swing[f], (wrist - ra.position).normalized) * ra.rotation; rh.rotation = hand;
                }
                if (f <= F_OPEN) lrot = (hand * Quaternion.Inverse(kGrip.hand)) * r0;
            }
            LetterPos[f] = lpos; LetterRot[f] = lrot;
            for (int i = 0; i < rBones.Count; i++) rBones[i].localRotation = fingers[i];
            stamp.SetPositionAndRotation(stamp0, stamp0r);

            float bR = Vector3.Angle(rh.position - rf.position, rmid.position - rh.position), bL = Vector3.Angle(lh.position - lf.position, lmid.position - lh.position);
            if (bR > worstR) { worstR = bR; worstRf = f; } if (bL > worstL) { worstL = bL; worstLf = f; }
            worstReach = Mathf.Max(worstReach, eR); worstReachL = Mathf.Max(worstReachL, eL);
            if (f % 6 == 0 || f == NF) bends.Append(" f" + f + ":" + bR.ToString("F0", Inv) + "/" + bL.ToString("F0", Inv));
            if (f % 6 == 0 || f == NF) yaws.Append(" f" + f + ":" + Yaw(rh.position - rf.position).ToString("F0", Inv) + "/" + Yaw(rmid.position - rh.position).ToString("F0", Inv) + "/" + swing[f].ToString("F0", Inv));
            for (int i = 0; i < ts.Count; i++) { pos[i][f] = ts[i].localPosition; rot[i][f] = ts[i].localRotation; }
            if (hasRim && f >= F_GRIP)
            {   // every arms vertex over the rim's outer footprint (5 mm wider) must be above the rim's top
                foreach (var sk in skins)
                {
                    if (sk.sharedMesh == null) continue;
                    sk.BakeMesh(baked, true); baked.GetVertices(verts);
                    Matrix4x4 m = Matrix4x4.TRS(sk.transform.position, sk.transform.rotation, Vector3.one);
                    foreach (var v in verts)
                    {
                        Vector3 l = rim.InverseTransformPoint(m.MultiplyPoint3x4(v));
                        if (Mathf.Abs(l.x - rimBox.center.x) > rimBox.extents.x + 0.005f || Mathf.Abs(l.z - rimBox.center.z) > rimBox.extents.z + 0.005f) continue;
                        float c = l.y - rimBox.max.y; if (c < minClear) { minClear = c; minClearF = f; }
                    }
                }
            }
        }
        }
        tries.Append(" " + (Release * 1000f).ToString("F0", Inv) + " mm -> " + (minClear * 1000f).ToString("F1", Inv) + " mm at f" + minClearF + ";");
        if (!hasRim || minClear >= CLEAR || attempt >= 6) break;
        Release += CLEAR - minClear + 0.003f;
        }
        UnityEngine.Object.DestroyImmediate(baked);
        sb.AppendLine("release height (envelope over its place) -> the arms' lowest point over the basket against the rim's top:" + tries);
        sb.AppendLine("release " + (Release * 1000f).ToString("F0", Inv) + " mm, the arms clear the rim by " + (minClear * 1000f).ToString("F1", Inv) + " mm at worst (f" + minClearF + "), the envelope drops from f" + F_FALL + " and lies at f" + F_LAND + "; back " + J(Back));
        sb.AppendLine("right forearm yaw / hand yaw / elbow swing (deg, 0 = straight over the desk, + = to his right)" + yaws);
        sb.AppendLine("wrist bend deg (right/left)" + bends);
        sb.AppendLine("worst wrist bend: right " + worstR.ToString("F1", Inv) + " deg at f" + worstRf + ", left " + worstL.ToString("F1", Inv) + " deg at f" + worstLf + "; out of reach: right " + (worstReach * 1000f).ToString("F1", Inv) + " mm, left " + (worstReachL * 1000f).ToString("F1", Inv) + " mm");

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIP);
        if (clip == null) { clip = new AnimationClip { frameRate = 30 }; AssetDatabase.CreateAsset(clip, CLIP); }
        clip.ClearCurves(); clip.frameRate = 30;
        var bind = new List<EditorCurveBinding>(); var curves = new List<AnimationCurve>();
        string[] pn = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z" }, rn = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
        for (int i = 0; i < ts.Count; i++)
        {
            for (int f = 1; f <= NF; f++) if (Quaternion.Dot(rot[i][f], rot[i][f - 1]) < 0f) rot[i][f] = new Quaternion(-rot[i][f].x, -rot[i][f].y, -rot[i][f].z, -rot[i][f].w);
            for (int c = 0; c < 7; c++)
            {
                var keys = new Keyframe[NF + 1];
                for (int f = 0; f <= NF; f++) keys[f] = new Keyframe(f / 30f, c < 3 ? pos[i][f][c] : rot[i][f][c - 3]);
                var curve = new AnimationCurve(keys);
                for (int f = 0; f <= NF; f++) AnimationUtility.SetKeyLeftTangentMode(curve, f, AnimationUtility.TangentMode.ClampedAuto);
                for (int f = 0; f <= NF; f++) AnimationUtility.SetKeyRightTangentMode(curve, f, AnimationUtility.TangentMode.ClampedAuto);
                bind.Add(EditorCurveBinding.FloatCurve(keep[i], typeof(Transform), c < 3 ? pn[c] : rn[c - 3])); curves.Add(curve);
            }
        }
        AnimationUtility.SetEditorCurves(clip, bind.ToArray(), curves.ToArray());
        EditorUtility.SetDirty(clip);
        sb.AppendLine("wrote " + CLIP + ": " + (NF + 1) + " frames, " + ts.Count + " transforms");
        stop.SampleAnimation(arms, 0f);
        return sb.ToString();
    }

    const float SWING_LOW = -52f, SWING_STEP = 4f, GRIP_TURN = 28f; const int SWINGS = 20;      // -52 .. +24 deg
    static float Yaw(Vector3 d) { return Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg; }      // Bodhi looks along -Z, his right is -X

    static string J(Vector3 v) { return "(" + v.x.ToString("F3", Inv) + ", " + v.y.ToString("F3", Inv) + ", " + v.z.ToString("F3", Inv) + ")"; }
}
