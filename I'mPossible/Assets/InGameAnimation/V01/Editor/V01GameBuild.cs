// V01 (the paper crane cutscene, 68.9 s, and since 11-14 a last shot 13 made here: 76.6 s) in the real room: the game
// project's scene PostOffice_animate3 (user 11-13 22:02).
// The motion is not made here. CharacterTest (Assets/01_Scenes/Crane01, Crane01V2Build.Bake) writes down the finished
// cutscene after the Synty clips, the upper-body rig, the face driver and the look-at have run, as one clip of our own:
//   A_V01_Bake.anim   paths "Emilia/..." (root in the room's metres, every bone, every blend shape), "Props/...", "Cams/..."
//   V01_bake.json     cuts, shot names, the texts as spans, the props' meshes and materials
// This file puts that into animate3 under one root "V01" (docs/26 decision 2: the team project needs no Synty packs):
//   Scene()     root V01 (Animator), Emilia (PF_Emilia, 1.1x, her own Animator and drivers off: the clip is the result),
//               the cups / crane / next letter, twelve cameras, Bodhi's hands (the hands chat's prefabs), bars and texts
//   Timeline()  TL_V01: Cinemachine cuts, the baked clip, Bodhi's hand clips, texts
//   Sheet() / Movie() / Reload(): Edit mode, like Anim01GameBuild
// Everything this file adds to the scene is under "V01", "Timeline_V01" and "V01_Text". Team objects are only switched off
// while V01 is sampled (V01Look), and are back when the scene is reloaded.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

public static class V01GameBuild
{
    public const string DIR = "Assets/InGameAnimation/V01/";
    public const string SCENE = "Assets/Scenes/PostOffice_animate3.unity";
    public const string TL = DIR + "TL_V01.playable", BAKE = DIR + "A_V01_Bake.anim", DATA = DIR + "V01_bake.json";
    public const string ROOT = "V01", DIRECTOR = "Timeline_V01", CANVAS = "V01_Text";
    const string EMILIA = "Assets/InGameAnimation/Characters/Emilia/Prefabs/PF_Emilia.prefab";
    const string BODHI = "Assets/InGameAnimation/Characters/Bodhi/";
    const string FONT = "Assets/Fonts/AlegreyaSans-Bold SDF.asset";
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // Bodhi's hands (hands chat, board H->V-05 and V->H-05). 06 and 09: the 1.15x insert arms; 12: the 1.4x desk arms.
    public const float TOAST_A = 44.0f;   // V01 time of the toast clip's first frame (f1320)
    sealed class Arm { public string name, prefab, clip; public Vector3 pos; public float scale, a, b; }
    static readonly Arm[] ARMS = {
        // 02: his empty right hand reaches for the next letter and stops at the crane (lands at 4.3 s = clip 1.3 s); the clip
        // runs on over the cut into 03 (he draws the hand back while the camera is still on the desk)
        new Arm { name = "BodhiArms_02", prefab = "PF_Bodhi_FPArms_V01_Desk", clip = "A_Bodhi_FP_V01_Halt", pos = new Vector3(-1.42f, 0.808f, 3.3531f), scale = 1f, a = 3.0f, b = 7.6f },
        new Arm { name = "BodhiArms_06", prefab = "PF_Bodhi_FPArms_V01", clip = "A_Bodhi_FP_V01_CupTake_UpCam", pos = new Vector3(-1.54f, 0.858f, 2.8431f), scale = 0.82143f, a = 23.6f, b = 27.6f },
        // 08 end: his right hand raises his cup for the toast (board V->H-06): 44.0 s = the clip's f0, the cut into 09 = f48
        new Arm { name = "BodhiArms_08", prefab = "PF_Bodhi_FPArms_V01_Desk", clip = "A_Bodhi_FP_V01_Toast", pos = new Vector3(-1.42f, 0.808f, 3.3531f), scale = 1f, a = TOAST_A, b = 45.6f },
        new Arm { name = "BodhiArms_09", prefab = "PF_Bodhi_FPArms_V01", clip = "A_Bodhi_FP_V01_Cheers", pos = new Vector3(-1.5f, 1.008f, 2.9931f), scale = 0.82143f, a = 45.6f, b = 48.6f },
        new Arm { name = "BodhiArms_12", prefab = "PF_Bodhi_FPArms_V01_Desk", clip = "A_Bodhi_FP_V01_Crane", pos = new Vector3(-1.42f, 0.808f, 3.3531f), scale = 1f, a = 62.9f, b = 68.9f } };

    // ---------------------------------------------------------------- shot 13 (user 11-14 14:35), made here: Emilia is not in it
    // "After Emilia has left, a coworker wheels in a cart piled absurdly high with letters of many colours and looks at
    // me; I sigh (the gaze must read as a sigh) and the picture fades out, 0.6 s. Anim01 then fades in." It shows why the
    // clean desk of V01 is buried in mail when Anim01 opens.
    // One Bodhi POV shot after the baked clip's last frame (the lens and the seat of 12's end, 12's hand held where its
    // clip leaves it): he hears the cart and looks up to his right front; the cart comes up the aisle between the two
    // coworker desks, turns onto the carpet in front of his desk and stops; in the turn the pusher comes out from behind
    // the load and looks at him; his gaze climbs the pile to its top (the breath in), holds, then sags (the breath out)
    // while the picture goes black.
    public const int TAIL_F = 231;                 // frames after the baked clip's last one (7.7 s)
    public const float FADE_S = 0.6f;
    // r11 (user 11-16): in shot 01 the crane on Emilia's palm is turned this much about Y from the baked heading (it faced
    // straight down her walk, so the lens saw it head-on); from shot 02 on the baked heading is kept
    public const float CRANE_CARRY_YAW = 30f;
    // r11: the team's crane in Bodhi's pinch in shot 12 (see Timeline()): the mesh object's move under HandCrane while it
    // is carried (HandCrane's frame; the mesh object is turned 180 deg in it), and the hand clip's frames it blends over
    static readonly Vector3 HELD_OFFSET = new Vector3(0.0015f, 0.0274f, -0.0068f);
    static readonly int[] HELD_IN = { 66, 74 }, HELD_OUT = { 149, 161 };
    // r11 (user 11-16): the spoken lines stand inside the lower black bar, a little above its middle (they straddled the
    // bar's edge and the picture). The rect is the bar itself (Letterbox_Bottom's anchors) raised by LINE_RAISE of the
    // screen height, the text in its middle on one row (a long line shrinks, it never wraps into the picture).
    public const float LINE_RAISE = 0.006f, LINE_SIDE = 0.04f, LINE_SIZE = 44f, LINE_SIZE_MIN = 26f;
    /// <summary>Puts a subtitle text inside the lower bar (V01 and V02 use it for "Line").</summary>
    public static void LineInBar(TextMeshProUGUI t, float barTop)
    {
        var rt = t.rectTransform; rt.anchorMin = new Vector2(LINE_SIDE, LINE_RAISE); rt.anchorMax = new Vector2(1f - LINE_SIDE, barTop + LINE_RAISE); rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
        t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
        t.enableAutoSizing = true; t.fontSizeMax = LINE_SIZE; t.fontSizeMin = LINE_SIZE_MIN; t.fontSize = LINE_SIZE;
    }
    const string SHOT13 = "13 \u00B7 One More Cart";
    const string CLIP13 = DIR + "A_V01_Shot13.anim";
    // the cart's path on the floor (game metres): north along the aisle, then a quarter turn to the right (radius P_R)
    // that ends heading +X at (-2.2, 0.96), where Anim01's full cart later leaves from (C2)
    const float P_X0 = -3.60f, P_Z0 = -1.60f, P_R = 1.40f, CART_Y = -0.015f;
    const float V13 = 0.95f; const int CRUISE_F = 91, BRAKE_STEP_F = 6, BRAKE_STEPS = 5;   // m/s (Anim01's full cart); frames at that speed; then five 0.2 s steps down to a stop
    public static int StopF { get { return CRUISE_F + BRAKE_STEP_F * BRAKE_STEPS; } }      // frame 121 of the shot = 4.03 s
    public static int BrakeF { get { return CRUISE_F; } }                                  // the braking starts
    public static int TurnF { get { return Mathf.RoundToInt(Lead / V13 * 30f); } }         // the turn starts (frame 37)
    // where in the walk clip (1.033 s) he stops: both feet down, the right one ahead (MCP 11-14: the right foot lands at
    // 0.333, the left toes leave at about 0.36); the clip's start in the shot is counted back from it
    const double STOP_PHASE = 0.345;
    // the load: six columns of mail on the top tray (rows across the cart, the near one on Bodhi's side when it stands), in
    // four sway segments one on the other; the team's own mail stacks on the lower tray
    const float TRAY_TOP = 0.939f, TRAY_LOW = 0.225f, SEG_H = 0.60f; const int SEGS = 4;
    static readonly float[] ROW_X = { -0.25f, 0f, 0.25f };
    static readonly float[][] HIGH = { new[] { 1.05f, 1.42f }, new[] { 2.30f, 1.92f }, new[] { 1.66f, 1.22f } };   // metres of mail above the tray
    const float PEAK = 2.30f;
    // the POV: the two seats of the baked clip's shot 12 (at the desk; looking up at her)
    static readonly Vector3 EYE_DESK = new Vector3(-1.42f, 1.5141f, 3.185f), EYE_UP = new Vector3(-1.42f, 1.58f, 3.28f);
    const float PITCH_DESK = -56.5f, SIGH_PITCH = -30f;
    const float LOOK_A = 0.35f, LOOK_B = 1.70f, CLIMB_A = 4.70f, CLIMB_B = 5.70f, SIGH_A = 5.90f;   // seconds into the shot

    static float Smooth(float a, float b, float t) { float x = Mathf.Clamp01((t - a) / (b - a)); return x * x * (3f - 2f * x); }
    /// <summary>The pusher's walking speed in frame k of the shot (the walk clip is slowed to it: the feet do not slide).</summary>
    static float SpeedF(int k) { if (k < CRUISE_F) return V13; int i = (k - CRUISE_F) / BRAKE_STEP_F; return i >= BRAKE_STEPS ? 0f : V13 * (1f - (i + 0.5f) / BRAKE_STEPS); }
    static float Dist(float u)
    {
        float f = Mathf.Max(0f, u * 30f); int k = Mathf.FloorToInt(f + 1e-4f); float d = 0f;
        for (int i = 0; i < k && i < StopF; i++) d += SpeedF(i) / 30f;
        if (k < StopF) d += SpeedF(k) * Mathf.Max(0f, f - k) / 30f;
        return d;
    }
    static float PathLen { get { return Dist(StopF / 30f); } }
    static float Lead { get { return PathLen - P_R * Mathf.PI * 0.5f; } }
    /// <summary>The cart u seconds into shot 13: its place on the floor and its heading (0 = +Z, 90 = +X).</summary>
    public static void CartPose(float u, out Vector3 pos, out float yaw)
    {
        float d = Dist(u), lead = Lead;
        if (d <= lead) { pos = new Vector3(P_X0, CART_Y, P_Z0 + d); yaw = 0f; return; }
        float a = Mathf.Min((d - lead) / P_R, Mathf.PI * 0.5f);
        pos = new Vector3(P_X0 + P_R - P_R * Mathf.Cos(a), CART_Y, P_Z0 + lead + P_R * Mathf.Sin(a)); yaw = a * Mathf.Rad2Deg;
    }
    /// <summary>Where the pusher stands: as far behind the handle as in Anim01 (0.80 m behind the cart's middle when he faces
    /// the cart's way), turned about the handle's middle when his body turns (PusherYaw), so both hands stay on it.</summary>
    public static Vector3 PusherPos(float u)
    {
        Vector3 p; float yaw; CartPose(u, out p, out yaw); float hb = 0.32f * Anim01GameBuild.CART_S;   // the handle behind the cart's middle
        // turned, one grip is further from him by half the grips' spacing x sin(turn): he stands that much closer
        float by = PusherYaw(u), near = 0.21f * Anim01GameBuild.CART_S * Mathf.Abs(Mathf.Sin((yaw - by) * Mathf.Deg2Rad));
        p -= Quaternion.Euler(0, yaw, 0) * Vector3.forward * hb; p -= Quaternion.Euler(0, by, 0) * Vector3.forward * (Anim01GameBuild.PUSH_BACK - hb - near); p.y = 0f; return p;
    }
    /// <summary>The pusher's heading. He stays behind the handle, so in the turn he walks a wider arc than the cart and moves
    /// outward as well as forward (0.54 m/s sideways at full speed, MCP 11-14: his feet slid 24 mm a frame while he faced
    /// the cart's way). His body turns most of the way into the direction he really moves; it comes back as he brakes.</summary>
    const float BODY_TURN = 0.6f;
    public static float PusherYaw(float u)
    {
        Vector3 p; float yaw; CartPose(u, out p, out yaw); float tTurn = Lead / V13;
        float w = Smooth(tTurn, tTurn + 0.45f, u) * (1f - Smooth(CRUISE_F / 30f, StopF / 30f, u));
        return yaw - BODY_TURN * Mathf.Atan2(Anim01GameBuild.PUSH_BACK, P_R) * Mathf.Rad2Deg * w;
    }
    /// <summary>How fast he moves along his own heading in frame k of the shot (the walk clip is slowed to it).</summary>
    static float PusherSpeedF(int k)
    {
        Vector3 d = PusherPos((k + 1) / 30f) - PusherPos(k / 30f);
        return Mathf.Max(0f, Vector3.Dot(d, Quaternion.Euler(0, PusherYaw((k + 0.5f) / 30f), 0) * Vector3.forward) * 30f);
    }
    /// <summary>The load's sway, degrees for segment k (0 = on the tray): x = forward (+) / back, y = to the cart's left (+).</summary>
    static Vector2 SwayAt(float u, int k)
    {
        float stop = StopF / 30f, cruise = CRUISE_F / 30f, tau = u - stop, up = 0.8f + 0.1f * k;
        float rattle = 0.30f * Mathf.Sin(2f * Mathf.PI * 1.25f * (u - 0.07f * k)) * (tau < 0f ? 1f : Mathf.Exp(-tau / 0.5f));
        // braking: the pile leans on ahead; when the cart stands it swings on a little and rocks itself still
        float fwd = tau < 0f ? 0.9f * Smooth(cruise, cruise + 0.25f, u)
                             : Mathf.Exp(-tau / 0.7f) * (0.9f * Mathf.Cos(2f * Mathf.PI * 1.05f * tau) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1.05f * tau));
        // the turn: it leans out of the curve
        float a = Mathf.Clamp01((Dist(u) - Lead) / (P_R * Mathf.PI * 0.5f)); float side = 0.45f * Mathf.Sin(a * Mathf.PI);
        return new Vector2((rattle + fwd) * up, (side + 0.10f * Mathf.Sin(2f * Mathf.PI * 0.9f * u + k) * (tau < 0f ? 1f : Mathf.Exp(-tau / 0.5f))) * up);
    }
    public static float LookAt13(float u) { return Smooth(2.7f, 4.1f, u); }                                     // the pusher's head turns to Bodhi (slowly: 56 degrees in 1.4 s)
    static float LeanAt13(float u) { float stop = StopF / 30f; return Mathf.Lerp(6f, 4.5f, Smooth(stop - 0.2f, stop + 0.7f, u)); }   // he straightens a little as he stops (further and his hands leave the handle)
    public struct View { public Vector3 pos; public float yaw, pitch, roll; }
    static void Aim(Vector3 eye, Vector3 q, out float yaw, out float pitch) { var d = q - eye; yaw = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg; pitch = Mathf.Atan2(d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z)) * Mathf.Rad2Deg; }
    /// <summary>Bodhi's eyes u seconds into shot 13. yaw: to his right (+); pitch: up (+); roll: degrees.</summary>
    public static View ViewAt(float u)
    {
        float end = TAIL_F / 30f;
        float e1 = Smooth(LOOK_A, LOOK_B, u), e2 = Smooth(CLIMB_A, CLIMB_B, u);
        float x = Mathf.Clamp01((u - SIGH_A) / (end - SIGH_A)), e3 = Smooth(0f, 1f, Mathf.Pow(x, 0.7f));   // the sag: soft start, most of the way early, a long tail
        // while the cart comes: the load at eye height, then between the load and the pusher's face (a little behind them)
        float ul = Mathf.Max(0f, u - 0.12f); Vector3 cp; float cy; CartPose(ul, out cp, out cy); var pp = PusherPos(ul);
        var q = Vector3.Lerp(new Vector3(cp.x, 1.50f, cp.z), new Vector3(pp.x, 1.62f, pp.z), 0.5f * Smooth(2.4f, 3.6f, u));
        float yawF, pitchF; Aim(Vector3.Lerp(EYE_DESK, EYE_UP, e1), q, out yawF, out pitchF);
        // up the pile: its top comes into the upper picture, the pusher's face stays in the lower one
        Vector3 ce; float cye; CartPose(end, out ce, out cye); float yawT, pitchT; Aim(EYE_UP, new Vector3(ce.x, CART_Y + TRAY_TOP + PEAK - 1.05f, ce.z), out yawT, out pitchT);
        var v = new View();
        v.yaw = Mathf.Lerp(0f, yawF, e1); v.pitch = Mathf.Lerp(PITCH_DESK, pitchF, e1);
        v.yaw = Mathf.Lerp(v.yaw, yawT, e2); v.pitch = Mathf.Lerp(v.pitch, pitchT, e2);
        v.yaw = Mathf.Lerp(v.yaw, yawT * 0.5f, e3); v.pitch = Mathf.Lerp(v.pitch, SIGH_PITCH, e3); v.roll = 2.5f * e3;
        // the breath: in while the gaze climbs (the chest lifts him), out as it sags (he sinks and comes forward)
        v.pos = Vector3.Lerp(EYE_DESK, EYE_UP, e1 * (1f - 0.6f * e3)) + new Vector3(0f, 0.012f * e2 * (1f - e3) - 0.035f * e3, -0.02f * e3);
        return v;
    }
    public static Quaternion ViewRot(View v) { return Quaternion.Euler(-v.pitch, 180f + v.yaw, v.roll); }
    /// <summary>The black over the picture on frame k of the whole scene: 0.6 s, full on the last rendered frame.</summary>
    public static float FadeAtFrame(int k) { int n = Mathf.RoundToInt(FADE_S * 30f); return Anim01GameBuild.FadeAlpha((k - (Frames - 1 - n)) / (float)n); }   // even to the eye

    // Team objects that are off while V01 is sampled (the room is the game's own; these belong to other moments of it).
    public static readonly string[] HIDE = {
        "Character_BusinessMan_Suit_01", "Character_Male_Jacket_01", "S1 Opening/NPCs",    // the scene's people: only the game flow poses them (T-pose here)
        "H4 S06 Emilia Bag", "S06EmiliaObj", "S10Basket/S10_FifthBasket" };               // later chapters' things (S06, S10)
    // Inserts 06 and 09: she is cheated 31 cm further in so her arm reaches the handoff point (the camera sees only the hands),
    // which puts her where the desk's front row stands. As in CharacterTest (user 11-13), that row is away for those two shots:
    // these team objects and the paper labels standing on them. Only their active flag, only while the Timeline runs.
    static readonly string[] FRONT_ROW = { "box2/boxempty (1)", "box2/boxempty (2)", "box2/boxempty (3)", "box2/Mail_Stack_3 (1)", "box2/Mail_Stack_3 (2)", "box2/Mail_Stack_3 (3)" };
    const string FRONT_NOTES = "box2/boxnote";
    // Insert 09 looks along the desk from its right end: the desk lamp's head (only its mesh, not a light) stands between the
    // lens and the two cups. Away for that one shot.
    const string LAMP_09 = "PostalOffice_MODELS/Desk_lamp_01/default";
    // The other cutscene in this scene: its root is off while V01 is sampled.
    static readonly string[] OTHER_ROOTS = { "Anim01", "Anim01_Text" };

    // ---------------------------------------------------------------- the baked data
    [Serializable] public class Span { public int a, b; public string text; }
    [Serializable] public class TextDef { public float size; public string color, align, font, style; public float[] anchor_min, anchor_max, offset_min, offset_max; public Span[] spans; }
    [Serializable] public class TextSet { public TextDef Line, Step, Note; }
    [Serializable] public class PropDef { public string name, mesh, mesh_name; public string[] materials; }
    [Serializable] public class Bar { public string name; public float[] anchor_min, anchor_max; }
    [Serializable] public class Data { public string source; public float end; public int frames; public float stage_scale; public float[] cut; public string[] shots; public float emilia_scale_in_stage; public PropDef[] props; public TextSet text; public Bar[] letterbox; }
    static Data data; static int bakeFrames, bakeShots;
    /// <summary>The baked data, with shot 13 added after it (a 13th shot name, a 14th cut time, the longer end).</summary>
    public static Data D()
    {
        if (data == null)
        {
            data = JsonUtility.FromJson<Data>(File.ReadAllText(DATA)); bakeFrames = data.frames; bakeShots = data.shots.Length;
            float end = (bakeFrames - 1 + TAIL_F) / 30f;
            var cut = new List<float>(data.cut); cut.Add(end); data.cut = cut.ToArray();
            var shots = new List<string>(data.shots); shots.Add(SHOT13); data.shots = shots.ToArray();
            data.end = end; data.frames = bakeFrames + TAIL_F;
        }
        return data;
    }
    public static int Frames { get { return D().frames - 1; } }
    /// <summary>The baked clip's last frame: shot 13 starts on it (2067 = 68.9 s).</summary>
    public static int BakeEndFrame { get { D(); return bakeFrames - 1; } }
    public static int BakeShots { get { D(); return bakeShots; } }
    /// <summary>The frame where CharacterTest's Timeline cut (as V02GameBuild.CutFrame): its shot clips start at the float cut
    /// times, so 20.1, 21.6, 27.6, 58.9 and 62.9 cut one frame later than rounding. Her cheats switch on those frames (11-14:
    /// with rounded cuts, 05, 06 and 07 opened on one frame of her old place, 28-31 cm off).</summary>
    public static long CutFrame(int i)
    {
        var c = D().cut; if (i <= 0) return 0; if (i >= c.Length - 1) return (long)Math.Round(c[c.Length - 1] * 30.0);
        if (i == bakeShots) return bakeFrames - 1;   // the cut into 13: the baked clip's last frame
        double s = (double)(float)c[i]; long f = (long)Math.Ceiling(s * 30.0 - 1e-9);
        while (f / 30.0 < s) f++; while (f > 0 && (f - 1) / 30.0 >= s) f--; return f;
    }
    public static double CutT(int i) { return CutFrame(i) / 30.0; }
    /// <summary>A time from the tables above: a cut time becomes its cut frame's time, any other stays.</summary>
    static double At(float t) { var c = D().cut; for (int i = 0; i < c.Length; i++) if (Math.Abs(c[i] - t) < 1e-4f) return CutT(i); return t; }
    public static int ShotAt(double t) { var c = D().cut; int i = 0; long f = (long)Math.Round(t * 30.0); while (i < c.Length - 2 && f >= CutFrame(i + 1)) i++; return i; }

    // ---------------------------------------------------------------- helpers
    static GameObject Find(string name)
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name == name) return go;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t.gameObject;
        }
        return null;
    }
    static Transform Path(string path)
    {
        int i = path.IndexOf('/'); string head = i < 0 ? path : path.Substring(0, i);
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == head) return i < 0 ? go.transform : go.transform.Find(path.Substring(i + 1));
        return null;
    }
    static GameObject Child(Transform parent, string name) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
    /// <summary>An asset of ours by file name, wherever it lies under Assets/InGameAnimation (V01's own folder first).</summary>
    static T ByFile<T>(string file) where T : UnityEngine.Object
    {
        string stem = System.IO.Path.GetFileNameWithoutExtension(file); string best = null;
        foreach (string g in AssetDatabase.FindAssets(stem, new[] { "Assets/InGameAnimation" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g); if (System.IO.Path.GetFileName(p) != System.IO.Path.GetFileName(file)) continue;
            if (best == null || p.StartsWith(DIR)) best = p;
        }
        return best != null ? AssetDatabase.LoadAssetAtPath<T>(best) : null;
    }
    /// <summary>A clip from a to b, both snapped to the 30 fps grid (the cut times are floats: 62.9f is a hair after frame 1887).</summary>
    static void Dur(TimelineClip c, double a, double b) { a = Math.Round(a * 30.0) / 30.0; b = Math.Round(b * 30.0) / 30.0; c.start = a; double d = b - a; while (a + d > b) d -= 1e-12; c.duration = d; }
    static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString("#" + hex, out c); return c; }
    static Sprite WhiteSprite() { return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/InGameAnimation/Anim01/Props/T_Anim01_White.png"); }

    // ================================================================ scene
    public static string Scene()
    {
        if (EditorApplication.isPlaying) return "stop Play first";
        var sb = new StringBuilder(); data = null; var d = D();
        var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (active.path != SCENE && active.isDirty) return "the open scene has unsaved changes: tell the user first";
        // always from disk: sampling switches team objects without marking the scene dirty, and the save below would keep
        // them (11-14 03:45 in V02GameBuild: seven team objects were saved switched off this way)
        active = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single); sb.AppendLine("opened the scene from disk");
        foreach (string old in new[] { ROOT, DIRECTOR, CANVAS })
        { var go = Find(old); if (go != null) { UnityEngine.Object.DestroyImmediate(go); sb.AppendLine("removed " + old); } }

        var dirGo = new GameObject(DIRECTOR); var pd = dirGo.AddComponent<PlayableDirector>();
        pd.playOnAwake = false; pd.extrapolationMode = DirectorWrapMode.Hold; pd.timeUpdateMode = DirectorUpdateMode.GameTime;
        var root = new GameObject(ROOT); var ra = root.AddComponent<Animator>(); ra.applyRootMotion = false; ra.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // our own camera for the Cinemachine track (the team's Main Camera is left alone); its Camera stays off
        var main = Camera.main;
        var camGo = Child(root.transform, "V01_Camera"); var cam = camGo.AddComponent<Camera>(); if (main != null) cam.CopyFrom(main); cam.enabled = false;
        var uacdMain = main != null ? main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
        var uacd = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (uacdMain != null) { uacd.renderPostProcessing = uacdMain.renderPostProcessing; uacd.antialiasing = uacdMain.antialiasing; uacd.antialiasingQuality = uacdMain.antialiasingQuality; uacd.renderShadows = uacdMain.renderShadows; }
        camGo.AddComponent<CinemachineBrain>();

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BAKE); if (clip == null) return "missing " + BAKE;
        var bindings = AnimationUtility.GetCurveBindings(clip);

        // cameras: pose and lens from the clip's first key (the clip moves them)
        var cams = Child(root.transform, "Cams");
        for (int i = 0; i < d.shots.Length; i++)
        {
            string n = "CM_" + (i + 1).ToString("00"); var go = Child(cams.transform, n); var cm = go.AddComponent<CinemachineCamera>(); cm.Priority = 0;
            var lens = cm.Lens; lens.NearClipPlane = 0.03f; lens.FarClipPlane = 200f;
            foreach (var b in bindings) if (b.path == "Cams/" + n && b.propertyName == "field of view")
                { var c = AnimationUtility.GetEditorCurve(clip, b); lens.FieldOfView = c.Evaluate((float)CutT(i)); if (c.length > 1) sb.AppendLine(n + ": the lens moves in the clip (" + c.length + " keys)"); }
            if (i == bakeShots) { lens.FieldOfView = Fov13(clip); sb.AppendLine(n + ": made here, lens " + lens.FieldOfView.ToString("F2", Inv) + " (the end of 12)"); }
            cm.Lens = lens;
            // the clip keys the field of view on a Camera (off: it draws nothing); V01CamLens copies it into the lens
            var cc = go.AddComponent<Camera>(); cc.enabled = false; cc.fieldOfView = lens.FieldOfView; cc.nearClipPlane = 0.03f; go.AddComponent<V01CamLens>();
        }

        // Emilia: the prefab at the game's 1.1x. The clip is the finished pose, so her own Animator and drivers are off.
        var emiPf = AssetDatabase.LoadAssetAtPath<GameObject>(EMILIA); if (emiPf == null) return "missing " + EMILIA;
        var emi = (GameObject)PrefabUtility.InstantiatePrefab(emiPf, root.transform); emi.name = "Emilia"; emi.transform.localScale = Vector3.one * d.emilia_scale_in_stage;
        int off = 0;
        foreach (var mb in emi.GetComponents<MonoBehaviour>()) if (mb != null && mb.GetType().Name.StartsWith("Character")) { mb.enabled = false; off++; }
        var ea = emi.GetComponent<Animator>(); if (ea != null) ea.enabled = false;
        sb.AppendLine("Emilia: scale " + d.emilia_scale_in_stage + ", drivers off " + off + ", own Animator off");

        // props
        var props = Child(root.transform, "Props");
        foreach (var p in d.props)
        {
            GameObject go;
            if (p.mesh_name == "Cube") { go = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); go.transform.SetParent(props.transform, false); }
            else
            {
                go = Child(props.transform, p.name); Mesh mesh = null; string file = System.IO.Path.GetFileName(p.mesh);
                foreach (string g in AssetDatabase.FindAssets(System.IO.Path.GetFileNameWithoutExtension(file), new[] { "Assets/InGameAnimation" }))
                {
                    string ap = AssetDatabase.GUIDToAssetPath(g); if (System.IO.Path.GetFileName(ap) != file) continue;
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ap)) { var m = o as Mesh; if (m != null && m.name == p.mesh_name) mesh = m; }
                }
                if (mesh == null) sb.AppendLine("MISSING mesh " + p.mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>();
            }
            go.name = p.name;
            var mats = new Material[p.materials.Length];
            for (int i = 0; i < mats.Length; i++) { mats[i] = ByFile<Material>(System.IO.Path.GetFileName(p.materials[i])); if (mats[i] == null) sb.AppendLine("MISSING material " + p.materials[i]); }
            go.GetComponent<MeshRenderer>().sharedMaterials = mats;
            // r10 (user 11-15 "the crane alone looks photoreal; make it look low poly"): the paper crane is the one Anim01 uses
            // (Anim01GameBuild.CRANE_MODEL 3 = SM_PaperCrane_v3: the user's model with 120 flat faces and one colour), in the
            // baked crane's place and size (both of the user's meshes are in game metres; the clip keys the pose)
            // r11 (user 11-16 "use the team's Paper Crane Table again"): CRANE_MODEL 4 = our copy of the team's crane mesh
            // with the team's material, in the same convention and wingspan, so the baked pose still fits
            if (p.name == "PR_Crane" && Anim01GameBuild.CRANE_MODEL >= 3)
            {
                var mf = go.GetComponent<MeshFilter>(); var was = mf.sharedMesh; var lp = Anim01GameBuild.CraneMesh(); var lm = Anim01GameBuild.CraneMaterial();
                if (lp != null && lm != null && was != null && was.name.Contains("PaperCrane_v2"))
                {
                    mf.sharedMesh = lp; go.GetComponent<MeshRenderer>().sharedMaterials = new[] { lm };
                    sb.AppendLine("PR_Crane: " + was.name + " (box " + was.bounds.size.ToString("F4") + ") -> " + lp.name + " (box " + lp.bounds.size.ToString("F4") + "), " + lm.name);
                }
                else sb.AppendLine("PR_Crane: kept " + (was != null ? was.name : "none") + " (low poly mesh " + (lp != null) + ", material " + (lm != null) + ")");
            }
        }

        // Bodhi's hands: off until the Timeline turns them on
        var hands = Child(root.transform, "BodhiHands");
        foreach (var a in ARMS)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(BODHI + "Prefabs/" + a.prefab + ".prefab");
            if (pf == null) { sb.AppendLine("no prefab " + a.prefab + " yet: " + a.name + " left out"); continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, hands.transform); go.name = a.name;
            go.transform.localPosition = a.pos; go.transform.localRotation = Quaternion.Euler(0, 180, 0); go.transform.localScale = Vector3.one * a.scale;
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; go.SetActive(false);
            sb.AppendLine("Bodhi arms " + a.name + " at " + a.pos.ToString("F4") + " scale " + a.scale);
            // r11: the crane in his hand is the team's crane too. The hands chat's prefab is not changed: the mesh and the
            // material are set on this scene's instance (its HandCrane has the same convention and wingspan as ours).
            if (Anim01GameBuild.CRANE_MODEL == 4)
            {
                var hc = go.transform.Find("HandCrane"); var hm = Anim01GameBuild.CraneMesh(); var hmat = Anim01GameBuild.CraneMaterial();
                if (hc != null && hm != null && hmat != null)
                    foreach (var mf in hc.GetComponentsInChildren<MeshFilter>(true))
                    {
                        string was = mf.sharedMesh != null ? mf.sharedMesh.name : "none"; mf.sharedMesh = hm;
                        var mr = mf.GetComponent<MeshRenderer>(); if (mr != null) mr.sharedMaterials = new[] { hmat };
                        sb.AppendLine("  " + a.name + "/HandCrane/" + mf.name + ": " + was + " -> " + hm.name + ", " + hmat.name + " (local " + mf.transform.localPosition.ToString("F4") + ", " + mf.transform.localEulerAngles.ToString("F1") + ", x" + mf.transform.localScale.x.ToString("F3") + ")");
                    }
            }
        }

        // what is switched off in the room while V01 runs
        var look = Child(root.transform, "Look").AddComponent<V01Look>(); var hide = new List<GameObject>();
        foreach (string h in HIDE) { var t = Path(h); if (t == null) sb.AppendLine("hide: no " + h); else hide.Add(t.gameObject); }
        foreach (string h in OTHER_ROOTS) { var t = Path(h); if (t != null) hide.Add(t.gameObject); }
        look.hide = hide.ToArray();

        // closed smile eyes: lashes hidden, lids and eyeballs in skin colour while the arcs show (as CharacterFacial52)
        {
            var em = root.transform.Find("Emilia"); var smile = Child(root.transform, "SmileEyes").AddComponent<V01SmileEyes>();
            var hideR = new List<Renderer>(); var skinR = new List<Renderer>(); string hideNames = "Lash", skinNames = "UpperLid, Sclera, Iris, Highlight";
            var f52 = em != null ? em.GetComponent("CharacterFacial52") : null;
            if (f52 != null)
            {
                var ty = f52.GetType(); Func<string, object> F = n => { var fi = ty.GetField(n); return fi != null ? fi.GetValue(f52) : null; };
                if (F("smileSkinColor") is Color) smile.skinColor = (Color)F("smileSkinColor"); if (F("smileSkinShade") is float) smile.skinShade = (float)F("smileSkinShade");
                if (F("smileHideMeshNames") is string) hideNames = (string)F("smileHideMeshNames"); if (F("smileSkinMeshNames") is string) skinNames = (string)F("smileSkinMeshNames");
                var arcsArr = F("smileEyeArcs") as Renderer[]; if (arcsArr != null && arcsArr.Length > 0) smile.arcs = arcsArr[0];
            }
            if (em != null) foreach (var r in em.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("SmileEyes")) { if (smile.arcs == null) smile.arcs = r; continue; }
                foreach (var p in hideNames.Split(',')) if (p.Trim().Length > 0 && r.name.Contains(p.Trim())) { hideR.Add(r); break; }
                foreach (var p in skinNames.Split(',')) if (p.Trim().Length > 0 && r.name.Contains(p.Trim())) { skinR.Add(r); break; }
            }
            smile.hide = hideR.ToArray(); smile.skin = skinR.ToArray();
            sb.AppendLine("smile eyes: arcs " + (smile.arcs != null ? smile.arcs.name : "none") + ", hide " + hideR.Count + ", skin " + skinR.Count);
        }

        // shot 13: the cart, its load, its pusher, the fade
        { string e13 = Shot13Scene(root, active, sb); if (e13 != null) return e13; }

        // bars and texts
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT);
        var canvasGo = new GameObject(CANVAS, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); canvasGo.layer = 5;
        var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 4000;
        var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        foreach (var bar in d.letterbox)
        {
            var bg = new GameObject(bar.name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); bg.layer = 5; bg.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)bg.transform; rt.anchorMin = new Vector2(bar.anchor_min[0], bar.anchor_min[1]); rt.anchorMax = new Vector2(bar.anchor_max[0], bar.anchor_max[1]); rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = bg.GetComponent<Image>(); img.sprite = WhiteSprite(); img.color = Color.black; img.raycastTarget = false;
        }
        Action<string, TextDef> text = (n, td) =>
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)); go.layer = 5; go.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = new Vector2(td.anchor_min[0], td.anchor_min[1]); rt.anchorMax = new Vector2(td.anchor_max[0], td.anchor_max[1]);
            rt.offsetMin = new Vector2(td.offset_min[0], td.offset_min[1]); rt.offsetMax = new Vector2(td.offset_max[0], td.offset_max[1]);
            var t = go.GetComponent<TextMeshProUGUI>(); if (font != null) t.font = font; t.fontSize = td.size; t.color = Hex(td.color); t.richText = true; t.raycastTarget = false; t.text = "";
            t.alignment = td.align == "LowerCenter" ? TextAlignmentOptions.Bottom : TextAlignmentOptions.TopLeft;
            t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow;
            t.outlineWidth = 0.2f; t.outlineColor = new Color32(0, 0, 0, 255);
        };
        text("Line", d.text.Line); text("Step", d.text.Step); text("Note", d.text.Note);
        {
            float barTop = 0.08f; foreach (var bar in d.letterbox) if (bar.name == "Letterbox_Bottom") barTop = bar.anchor_max[1];
            LineInBar(canvasGo.transform.Find("Line").GetComponent<TextMeshProUGUI>(), barTop);
            sb.AppendLine("Line: inside the lower bar (0-" + barTop.ToString("F3", Inv) + " of the height), raised " + LINE_RAISE.ToString("F3", Inv) + ", one row, size " + LINE_SIZE_MIN + "-" + LINE_SIZE);
        }

        // every path of the clip must find its object
        int missing = 0; var seen = new HashSet<string>();
        foreach (var b in bindings) if (seen.Add(b.path) && root.transform.Find(b.path) == null) { missing++; if (missing <= 8) sb.AppendLine("clip path not in the scene: " + b.path); }
        sb.AppendLine("clip paths " + seen.Count + ", not found " + missing);
        root.transform.SetAsLastSibling();
        // at rest V01 is off (Anim01 shares this scene); the tools and, later, the game flow switch it on
        root.SetActive(false); canvasGo.SetActive(false);
        bool saved = EditorSceneManager.SaveScene(active);
        sb.AppendLine("saved " + saved);
        return sb.ToString();
    }

    /// <summary>The lens of the baked CM_12 on the clip's last frame: shot 13 goes on with it.</summary>
    static float Fov13(AnimationClip bake)
    {
        string n = "Cams/CM_" + bakeShots.ToString("00");
        foreach (var b in AnimationUtility.GetCurveBindings(bake)) if (b.path == n && b.propertyName == "field of view") return AnimationUtility.GetEditorCurve(bake, b).Evaluate((bakeFrames - 1) / 30f);
        return 60f;
    }

    /// <summary>Shot 13's things under V01/Shot13 (off until the Timeline turns them on) and the fade under V01/V01_Fade.
    /// The cart and the pusher are new instances of the team's Service_Cart prefab and of the scene's Synty office worker,
    /// as in Anim01; the load's mail is Anim01's two kinds (the team's letter, tinted, and a plain envelope).</summary>
    static string Shot13Scene(GameObject root, UnityEngine.SceneManagement.Scene scene, StringBuilder sb)
    {
        var grp = Child(root.transform, "Shot13");
        var eyes = Child(grp.transform, "BodhiEyes"); eyes.transform.position = EYE_UP;   // where the pusher looks
        var cartPf = AssetDatabase.LoadAssetAtPath<GameObject>(Anim01GameBuild.CART_PREFAB); if (cartPf == null) return "missing " + Anim01GameBuild.CART_PREFAB;
        var cart = (GameObject)PrefabUtility.InstantiatePrefab(cartPf, scene); cart.name = "Cart13";
        // built at the origin, unturned: there the load's metres are the world's
        cart.transform.SetParent(grp.transform, false); cart.transform.localPosition = Vector3.zero; cart.transform.localRotation = Quaternion.identity; cart.transform.localScale = Vector3.one * Anim01GameBuild.CART_S;
        var gripL = Child(cart.transform, "Grip_L"); gripL.transform.localPosition = new Vector3(-0.21f, 0.965f, -0.32f);
        var gripR = Child(cart.transform, "Grip_R"); gripR.transform.localPosition = new Vector3(0.21f, 0.965f, -0.32f);
        var load = Child(cart.transform, "Load"); load.transform.localScale = Vector3.one / Anim01GameBuild.CART_S;
        Anim01GameBuild.Piece letter, paper, ls, ps; string miss = Anim01GameBuild.MailPieces(out letter, out paper, out ls, out ps); if (miss != null) return miss;
        var rnd = new System.Random(20261114); Func<float> R = () => (float)rnd.NextDouble();
        var segs = new Transform[SEGS]; Transform parent = load.transform;
        for (int k = 0; k < SEGS; k++) { var sg = Child(parent, "Seg" + k); sg.transform.position = new Vector3(0f, TRAY_TOP + SEG_H * k, 0f); segs[k] = sg.transform; parent = sg.transform; }
        int count = 0; float top = 0f;
        for (int r = 0; r < ROW_X.Length; r++) for (int c = 0; c < 2; c++)
        {
            float cx = ROW_X[r], cz = c == 0 ? -0.175f : 0.175f, y = TRAY_TOP + 0.0005f; int n = 0; float wx = 0f, wz = 0f;
            while (y < TRAY_TOP + HIGH[r][c])
            {
                var p = R() < 0.55f ? letter : paper;
                float thick = Mathf.Lerp(0.012f, 0.024f, R() * R());   // bundles: most 12 to 16 mm, some thicker (Anim01's tall pile, a little chunkier)
                // a pile nobody squared up: each column wanders as it rises (up to 3.5 cm), every piece sits a little off and
                // turned, and now and then one lies well askew
                wx = Mathf.Clamp(wx + (R() * 2f - 1f) * 0.005f, -0.035f, 0.035f); wz = Mathf.Clamp(wz + (R() * 2f - 1f) * 0.005f, -0.035f, 0.035f);
                float yaw = 90f + (R() * 2f - 1f) * 7f + (n % 7 == 4 ? (R() * 2f - 1f) * 22f : 0f);   // the long side along the cart
                int seg = Mathf.Clamp(Mathf.FloorToInt((y - TRAY_TOP) / SEG_H), 0, SEGS - 1);
                Anim01GameBuild.Flat(segs[seg], "M" + r + c + "_" + n.ToString("000"), p, rnd.Next(p.mats.Length), cx + wx + (R() * 2f - 1f) * 0.014f, cz + wz + (R() * 2f - 1f) * 0.016f, y, yaw, thick / p.thick);
                y += thick; n++; count++;
            }
            top = Mathf.Max(top, y);
        }
        // the lower tray: the team's mail stacks, as Anim01's full cart carries them
        var low = Child(load.transform, "Low"); int lowCount = 0;
        var pfs = new[] { AssetDatabase.LoadAssetAtPath<GameObject>(Anim01GameBuild.MAIL_PREFABS + "Mail_Stack_2.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>(Anim01GameBuild.MAIL_PREFABS + "Mail_Stack_1.prefab") };
        if (pfs[0] == null || pfs[1] == null) sb.AppendLine("13: a team mail prefab is missing: the lower tray stays empty");
        else foreach (float cx in new[] { -0.34f, 0f, 0.34f }) foreach (float cz in new[] { -0.125f, 0.125f })
        {
            int high = 2 + rnd.Next(2); float y = TRAY_LOW + 0.002f;
            for (int i = 0; i < high; i++)
            {
                var pf = pfs[rnd.Next(2)]; var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, scene); go.transform.SetParent(low.transform, false);
                go.transform.localRotation = Quaternion.Euler(0, (R() * 2f - 1f) * 7f + (R() < 0.5f ? 0f : 180f), 0) * pf.transform.localRotation; go.transform.localScale = pf.transform.localScale * (1.0f + R() * 0.12f); go.transform.localPosition = Vector3.zero;
                bool any = false; var b = new Bounds(); foreach (var rr in go.GetComponentsInChildren<Renderer>()) { if (!any) { b = rr.bounds; any = true; } else b.Encapsulate(rr.bounds); }
                go.transform.position += new Vector3(cx + (R() * 2f - 1f) * 0.012f - b.center.x, y - b.min.y, cz + (R() * 2f - 1f) * 0.01f - b.center.z);
                y += b.size.y; lowCount++;
            }
        }
        Vector3 c0; float y0; CartPose(0f, out c0, out y0); cart.transform.localPosition = c0; cart.transform.localRotation = Quaternion.Euler(0, y0, 0);
        sb.AppendLine("13: cart load " + count + " pieces of mail in " + (ROW_X.Length * 2) + " columns, top " + (top - TRAY_TOP).ToString("F2", Inv) + " m above the tray (" + (CART_Y + top).ToString("F2", Inv) + " m off the floor), " + lowCount + " team stacks on the lower tray; path " + PathLen.ToString("F3", Inv) + " m (straight " + Lead.ToString("F3", Inv) + ", turn radius " + P_R.ToString("F2", Inv) + "), stops at frame " + StopF);

        // the pusher (walks in place; the Timeline's clip moves the carrier; Anim01Pusher puts his hands on the handle and turns his head)
        var ppf = AssetDatabase.LoadAssetAtPath<GameObject>(Anim01GameBuild.PEOPLE + Anim01GameBuild.PUSHER_PREFAB + ".prefab"); if (ppf == null) return "missing " + Anim01GameBuild.PUSHER_PREFAB;
        var carrier = Child(grp.transform, "Pusher13"); carrier.transform.localPosition = PusherPos(0f); carrier.transform.localRotation = Quaternion.Euler(0, y0, 0);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(ppf, scene); inst.name = Anim01GameBuild.PUSHER_PREFAB + "_V01";
        var src = Path(Anim01GameBuild.PUSHER_PREFAB); var scale = src != null ? src.lossyScale : Vector3.one * 1.1f;
        inst.transform.SetParent(carrier.transform, false); inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = scale;
        var wan = inst.GetComponent<Animator>(); wan.applyRootMotion = false; wan.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var push = carrier.AddComponent<Anim01Pusher>(); push.animator = wan; push.gripLeft = gripL.transform; push.gripRight = gripR.transform; push.lookTarget = eyes.transform; push.look = 0f;
        sb.AppendLine("13: pusher " + Anim01GameBuild.PUSHER_PREFAB + " scale " + scale.ToString("F3"));
        grp.SetActive(false);

        // the fade to black: its own overlay canvas over the bars and the texts (V01_Text is not under the root; this one is,
        // so the Timeline's clip can key its alpha)
        var fc = new GameObject("V01_Fade", typeof(RectTransform), typeof(Canvas)); fc.layer = 5; fc.transform.SetParent(root.transform, false);
        var cv = fc.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 4100;
        var bl = new GameObject("Black", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); bl.layer = 5; bl.transform.SetParent(fc.transform, false);
        var brt = (RectTransform)bl.transform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
        var bimg = bl.GetComponent<Image>(); bimg.color = new Color(0f, 0f, 0f, 0f); bimg.raycastTarget = false;
        return null;
    }

    /// <summary>Shot 13's keys: one key at 0 (the shot's first values) and one a frame from the baked clip's last frame on.</summary>
    sealed class Keys13
    {
        public readonly List<EditorCurveBinding> b = new List<EditorCurveBinding>(); public readonly List<AnimationCurve> c = new List<AnimationCurve>();
        readonly int f0, f1;
        public Keys13(int from, int to) { f0 = from; f1 = to; }
        public void Float(string path, Type type, string prop, Func<float, float> f)
        {
            var keys = new List<Keyframe>(); keys.Add(new Keyframe(0f, f(0f))); float prev = f(0f), prev2 = prev;
            for (int k = f0; k <= f1; k++)
            {
                float t = k / 30f, v = f((k - f0) / 30f);
                if (keys.Count >= 2 && Mathf.Abs(v - prev) < 1e-7f && Mathf.Abs(prev - prev2) < 1e-7f) keys[keys.Count - 1] = new Keyframe(t, v);
                else keys.Add(new Keyframe(t, v));
                prev2 = prev; prev = v;
            }
            var arr = keys.ToArray();
            for (int i = 0; i < arr.Length; i++)
            {
                arr[i].inTangent = i > 0 ? (arr[i].value - arr[i - 1].value) / (arr[i].time - arr[i - 1].time) : 0f;
                arr[i].outTangent = i + 1 < arr.Length ? (arr[i + 1].value - arr[i].value) / (arr[i + 1].time - arr[i].time) : 0f;
            }
            b.Add(EditorCurveBinding.FloatCurve(path, type, prop)); c.Add(new AnimationCurve(arr));
        }
        public void Pos(string path, Func<float, Vector3> f)
        {
            Float(path, typeof(Transform), "m_LocalPosition.x", u => f(u).x); Float(path, typeof(Transform), "m_LocalPosition.y", u => f(u).y); Float(path, typeof(Transform), "m_LocalPosition.z", u => f(u).z);
        }
        public void Rot(string path, Func<float, Quaternion> f)
        {
            int n = f1 - f0; var q = new Quaternion[n + 1];
            for (int k = 0; k <= n; k++) { q[k] = f(k / 30f); if (k > 0 && Quaternion.Dot(q[k], q[k - 1]) < 0f) q[k] = new Quaternion(-q[k].x, -q[k].y, -q[k].z, -q[k].w); }
            Func<float, int> at = u => Mathf.Clamp(Mathf.RoundToInt(u * 30f), 0, n);
            Float(path, typeof(Transform), "m_LocalRotation.x", u => q[at(u)].x); Float(path, typeof(Transform), "m_LocalRotation.y", u => q[at(u)].y);
            Float(path, typeof(Transform), "m_LocalRotation.z", u => q[at(u)].z); Float(path, typeof(Transform), "m_LocalRotation.w", u => q[at(u)].w);
        }
        public void Into(AnimationClip clip) { clip.ClearCurves(); AnimationUtility.SetEditorCurves(clip, b.ToArray(), c.ToArray()); EditorUtility.SetDirty(clip); }
    }

    static AnimationClip WriteShot13(float fov)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIP13);
        if (clip == null) { clip = new AnimationClip { frameRate = 30 }; AssetDatabase.CreateAsset(clip, CLIP13); }
        int f0 = BakeEndFrame; var w = new Keys13(f0, Frames);
        string cam = "Cams/CM_" + (bakeShots + 1).ToString("00");
        w.Pos(cam, u => ViewAt(u).pos); w.Rot(cam, u => ViewRot(ViewAt(u))); w.Float(cam, typeof(Camera), "field of view", u => fov);
        w.Pos("Shot13/Cart13", u => { Vector3 p; float y; CartPose(u, out p, out y); return p; }); w.Rot("Shot13/Cart13", u => { Vector3 p; float y; CartPose(u, out p, out y); return Quaternion.Euler(0, y, 0); });
        string seg = "Shot13/Cart13/Load";
        for (int k = 0; k < SEGS; k++) { int kk = k; seg += "/Seg" + k; w.Rot(seg, u => { var sw = SwayAt(u, kk); return Quaternion.Euler(sw.x, 0f, sw.y); }); }
        w.Pos("Shot13/Pusher13", PusherPos); w.Rot("Shot13/Pusher13", u => Quaternion.Euler(0, PusherYaw(u), 0));
        w.Float("Shot13/Pusher13", typeof(Anim01Pusher), "look", LookAt13); w.Float("Shot13/Pusher13", typeof(Anim01Pusher), "lean", LeanAt13);
        w.Float("V01_Fade/Black", typeof(Image), "m_Color.a", u => FadeAtFrame(f0 + Mathf.RoundToInt(u * 30f)));
        w.Into(clip);
        return clip;
    }

    // ================================================================ timeline
    public static string Timeline()
    {
        if (EditorApplication.isPlaying) return "stop Play first";
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != SCENE) return "open " + SCENE + " first (Scene())";
        var sb = new StringBuilder(); var d = D();
        var pd = Find(DIRECTOR).GetComponent<PlayableDirector>(); var root = Find(ROOT); var canvas = Find(CANVAS).transform;
        var tl = AssetDatabase.LoadAssetAtPath<TimelineAsset>(TL);
        if (tl == null) { tl = ScriptableObject.CreateInstance<TimelineAsset>(); AssetDatabase.CreateAsset(tl, TL); }
        foreach (var t in new List<TrackAsset>(tl.GetRootTracks())) tl.DeleteTrack(t);
        tl.editorSettings.frameRate = 30; tl.durationMode = TimelineAsset.DurationMode.FixedLength; tl.fixedDuration = d.end;
        pd.playableAsset = tl; pd.extrapolationMode = DirectorWrapMode.Hold;

        // ---- cameras
        var brain = root.transform.Find("V01_Camera").GetComponent<CinemachineBrain>();
        var camTrack = tl.CreateTrack<CinemachineTrack>(null, "Cameras: " + d.shots.Length + " shots (Cinemachine)"); pd.SetGenericBinding(camTrack, brain);
        for (int i = 0; i < d.shots.Length; i++)
        {
            var c = camTrack.CreateClip<CinemachineShot>(); Dur(c, CutT(i), CutT(i + 1)); c.displayName = d.shots[i];
            var shot = (CinemachineShot)c.asset; shot.DisplayName = c.displayName; shot.VirtualCamera.exposedName = "v01_cam_" + (i + 1).ToString("00");
            pd.SetReferenceValue(shot.VirtualCamera.exposedName, root.transform.Find("Cams/CM_" + (i + 1).ToString("00")).GetComponent<CinemachineCamera>()); EditorUtility.SetDirty(shot);
        }

        // ---- the baked cutscene
        var stage = tl.CreateTrack<AnimationTrack>(null, "V01 baked in CharacterTest: Emilia (body, face), cups, crane, camera moves (one clip)"); pd.SetGenericBinding(stage, root.GetComponent<Animator>());
        stage.trackOffset = TrackOffset.ApplySceneOffsets;
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BAKE);
        var sc = stage.CreateClip(clip); sc.start = 0; sc.duration = d.end; sc.displayName = "V01 baked (whole scene; its last frame held through 13)"; ((AnimationPlayableAsset)sc.asset).removeStartOffset = false;
        ((AnimationPlayableAsset)sc.asset).loop = AnimationPlayableAsset.LoopMode.Off;

        // ---- shot 12: the hand clip carries its own crane and cup for the whole shot (board V->H-05), so ours are not drawn
        if (root.transform.Find("BodhiHands/BodhiArms_12") != null)
        {
            string offPath = DIR + "A_V01_Shot12_PropsOff.anim"; var offClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(offPath);
            if (offClip == null) { offClip = new AnimationClip { frameRate = 30 }; AssetDatabase.CreateAsset(offClip, offPath); }
            offClip.ClearCurves();
            // the whole length, stepped (drawn until the cut, then not): the value never falls back to whatever the scene held
            // the step half a frame before the cut frame: drawn on the last frame of 11, not on the first of 12
            float tOff = (float)(CutT(11) - 0.5 / 30.0); float inf = float.PositiveInfinity;
            var offStep = new AnimationCurve(new Keyframe(0f, 1f, inf, inf), new Keyframe(tOff, 0f, inf, inf), new Keyframe(d.end, 0f, inf, inf));
            foreach (string n in new[] { "PR_Crane", "PR_Cup_Bodhi" })
            {
                // what the baked clip itself says before the cut (the cup is already off in 06 and 09) stays as it is
                var mine = offStep; AnimationCurve baseCurve = null;
                foreach (var cb in AnimationUtility.GetCurveBindings(clip)) if (cb.path == "Props/" + n && cb.propertyName == "m_Enabled") baseCurve = AnimationUtility.GetEditorCurve(clip, cb);

                if (baseCurve != null && baseCurve.length > 0)
                {
                    var keys = new List<Keyframe>(); foreach (var k in baseCurve.keys) if (k.time < tOff - 1e-4f) keys.Add(new Keyframe(k.time, k.value > 0.5f ? 1f : 0f, inf, inf));
                    if (keys.Count == 0 || keys[0].time > 1e-4f) keys.Insert(0, new Keyframe(0f, baseCurve.Evaluate(0f) > 0.5f ? 1f : 0f, inf, inf));
                    keys.Add(new Keyframe(tOff, 0f, inf, inf)); keys.Add(new Keyframe(d.end, 0f, inf, inf)); mine = new AnimationCurve(keys.ToArray());
                    sb.AppendLine("  " + n + ": " + baseCurve.length + " keys of the baked clip kept before the cut");
                }
                // 08 end: the cup is in his hand from 44.0 s to the cut into 09 (the hand prefab's HandCup, board V->H-06)
                if (n == "PR_Cup_Bodhi" && root.transform.Find("BodhiHands/BodhiArms_08") != null)
                {
                    float x0 = TOAST_A - 0.5f / 30f, x1 = (float)CutT(8); var kk = new List<Keyframe>(mine.keys); float after = 1f;
                    foreach (var k in kk) if (k.time <= x1 + 1e-4f) after = k.value;      // what the curve says from the cut on (off in 09)
                    kk.RemoveAll(k => k.time >= x0 - 1e-4f && k.time <= x1 + 1e-4f);
                    kk.Add(new Keyframe(x0, 0f, inf, inf)); kk.Add(new Keyframe(x1, after, inf, inf)); kk.Sort((p, q) => p.time.CompareTo(q.time));
                    mine = new AnimationCurve(kk.ToArray());
                    sb.AppendLine("  " + n + ": not drawn " + TOAST_A.ToString("F2", Inv) + "-" + x1.ToString("F4", Inv) + " (08 end, in his hand), then " + (after > 0.5f ? "drawn" : "not drawn"));
                }
                offClip.SetCurve("Props/" + n, typeof(MeshRenderer), "m_Enabled", mine);
            }
            // r11 (user 11-16): "when she first carries it in, do not let it face straight ahead: show it first turned 30
            // degrees about Y; from then on handle it as now". Shot 01 only (the crane on her palm): the baked turn, turned
            // CRANE_CARRY_YAW more about the crane's own up axis on every frame; from the cut into 02 on the baked turn as it
            // is (the step 0.1 ms before the cut: the first frame of 02 never has the old value).
            if (Mathf.Abs(CRANE_CARRY_YAW) > 0.01f)
            {
                string[] rp = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" }; var bc = new AnimationCurve[4];
                foreach (var cb in AnimationUtility.GetCurveBindings(clip)) if (cb.path == "Props/PR_Crane" && cb.type == typeof(Transform)) for (int i = 0; i < 4; i++) if (cb.propertyName == rp[i]) bc[i] = AnimationUtility.GetEditorCurve(clip, cb);
                if (bc[0] == null || bc[1] == null || bc[2] == null || bc[3] == null) sb.AppendLine("crane carry yaw: the baked clip has no rotation for Props/PR_Crane, left out");
                else
                {
                    int cut = (int)CutFrame(1), last = Mathf.RoundToInt(d.end * 30f); float tStep = (float)CutT(1) - 1e-4f;
                    var ts = new List<float>(); var qs = new List<Quaternion>(); var carry = Quaternion.Euler(0f, CRANE_CARRY_YAW, 0f);
                    Func<float, Quaternion> baked = t => { var q = new Quaternion(bc[0].Evaluate(t), bc[1].Evaluate(t), bc[2].Evaluate(t), bc[3].Evaluate(t)); float m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return m > 1e-6f ? new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m) : Quaternion.identity; };
                    for (int f = 0; f < cut; f++) { ts.Add(f / 30f); qs.Add(baked(f / 30f) * carry); }
                    int stepAt = ts.Count; ts.Add(tStep); qs.Add(baked(cut / 30f));
                    for (int f = cut; f <= last; f++) { ts.Add(f / 30f); qs.Add(baked(f / 30f)); }
                    for (int i = 1; i < qs.Count; i++) if (Quaternion.Dot(qs[i - 1], qs[i]) < 0f) qs[i] = new Quaternion(-qs[i].x, -qs[i].y, -qs[i].z, -qs[i].w);
                    for (int c = 0; c < 4; c++)
                    {
                        var keys = new Keyframe[ts.Count];
                        for (int i = 0; i < ts.Count; i++)
                        {
                            float v = c == 0 ? qs[i].x : c == 1 ? qs[i].y : c == 2 ? qs[i].z : qs[i].w;
                            float vp = i > 0 ? (c == 0 ? qs[i - 1].x : c == 1 ? qs[i - 1].y : c == 2 ? qs[i - 1].z : qs[i - 1].w) : v, vn = i < ts.Count - 1 ? (c == 0 ? qs[i + 1].x : c == 1 ? qs[i + 1].y : c == 2 ? qs[i + 1].z : qs[i + 1].w) : v;
                            float tin = i > 0 ? (v - vp) / (ts[i] - ts[i - 1]) : 0f, tout = i < ts.Count - 1 ? (vn - v) / (ts[i + 1] - ts[i]) : 0f;
                            if (i == stepAt - 1) tout = inf; if (i == stepAt) tin = inf;      // held to the step, then the baked turn
                            keys[i] = new Keyframe(ts[i], v, tin, tout);
                        }
                        offClip.SetCurve("Props/PR_Crane", typeof(Transform), rp[c].Replace("m_LocalRotation", "localRotation"), new AnimationCurve(keys));
                    }
                    sb.AppendLine("crane carry yaw: shot 01 (frames 0-" + (cut - 1) + ") the baked turn + " + CRANE_CARRY_YAW.ToString("F1", Inv) + " deg about its own up; baked from " + CutT(1).ToString("F4", Inv) + " s on (" + ts.Count + " keys)");
                }
            }
            // r11: the hands chat's pinch (A_Bodhi_FP_V01_Crane) was made on the user's crane, whose tail stands steeper and
            // 4.6 cm higher. On the team's crane the closed fingertips are in the air over the tail (MCP 11-16: index 20 mm and
            // thumb 33 mm from the paper; 3 and 9 mm on the old one). While it is carried, the crane is moved inside his hand
            // (HELD_OFFSET, the mesh object under HandCrane) so that the tail 1 cm under its tip lies between the two
            // fingertips, 8.5 mm from each. On the letter and on the blotter it stands where the clip puts it: the move
            // blends in while the fingers close (clip frames HELD_IN) and out while it is set down (HELD_OUT).
            if (Anim01GameBuild.CRANE_MODEL == 4)
            {
                var held = root.transform.Find("BodhiHands/BodhiArms_12/HandCrane"); Transform heldMesh = held != null && held.childCount > 0 ? held.GetChild(0) : null;
                float a12 = 0f; foreach (var a in ARMS) if (a.name == "BodhiArms_12") a12 = a.a;
                if (heldMesh == null) sb.AppendLine("held crane: no mesh object under BodhiArms_12/HandCrane, left as the clip has it");
                else
                {
                    var p0 = heldMesh.localPosition; string hp = "BodhiHands/BodhiArms_12/HandCrane/" + heldMesh.name;
                    float t0 = a12 + HELD_IN[0] / 30f, t1 = a12 + HELD_IN[1] / 30f, t2 = a12 + HELD_OUT[0] / 30f, t3 = a12 + HELD_OUT[1] / 30f;
                    for (int c = 0; c < 3; c++)
                    {
                        float v0 = c == 0 ? p0.x : c == 1 ? p0.y : p0.z, v1 = v0 + (c == 0 ? HELD_OFFSET.x : c == 1 ? HELD_OFFSET.y : HELD_OFFSET.z);
                        var cv = new AnimationCurve(new Keyframe(0f, v0, 0f, 0f), new Keyframe(t0, v0, 0f, 0f), new Keyframe(t1, v1, 0f, 0f), new Keyframe(t2, v1, 0f, 0f), new Keyframe(t3, v0, 0f, 0f), new Keyframe(d.end, v0, 0f, 0f));
                        offClip.SetCurve(hp, typeof(Transform), c == 0 ? "localPosition.x" : c == 1 ? "localPosition.y" : "localPosition.z", cv);
                    }
                    sb.AppendLine("held crane: " + hp + " moved " + (HELD_OFFSET * 1000f).ToString("F1") + " mm in his hand " + t1.ToString("F3", Inv) + "-" + t2.ToString("F3", Inv) + " s (in from " + t0.ToString("F3", Inv) + ", out by " + t3.ToString("F3", Inv) + ")");
                }
            }
            EditorUtility.SetDirty(offClip);
            var ov = tl.CreateTrack<AnimationTrack>(stage, "08 end and shot 12: V01's Bodhi cup (and in 12 the crane) not drawn (they are in his hands)");
            var oc = ov.CreateClip(offClip); oc.start = 0; oc.duration = d.end; oc.displayName = "crane and cup in his hands"; oc.easeInDuration = 0; oc.easeOutDuration = 0;
            sb.AppendLine("shot 12 override: PR_Crane and PR_Cup_Bodhi renderers off " + CutT(11).ToString("F4", Inv) + "-" + d.end.ToString("F2", Inv));
        }

        // ---- the desk's front row: away in the inserts 06 and 09
        {
            var row = new List<GameObject>(); foreach (string n in FRONT_ROW) { var t = Path(n); if (t == null) sb.AppendLine("front row: no " + n); else row.Add(t.gameObject); }
            var notes = Path(FRONT_NOTES);
            if (notes != null) foreach (Transform c in notes)
            {
                var rr = c.GetComponentsInChildren<Renderer>(true); if (rr.Length == 0) continue; var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds);
                if (b.center.x > -2.65f && b.center.x < -0.55f && b.center.z > 2.0f && b.center.z < 2.65f) row.Add(c.gameObject);
            }
            var fg = tl.CreateTrack<GroupTrack>(null, "Desk front row (team trays, mail, labels): away in 06 and 09 (insert cheat)");
            double[] on = { 0, CutT(5), CutT(6), CutT(8), CutT(9), d.end };
            foreach (var go in row)
            {
                var act = tl.CreateTrack<ActivationTrack>(fg, go.name); pd.SetGenericBinding(act, go); act.postPlaybackState = ActivationTrack.PostPlaybackState.Revert;
                for (int i = 0; i < on.Length; i += 2) { var c = act.CreateDefaultClip(); Dur(c, on[i], on[i + 1]); c.displayName = "on the desk"; }
            }
            sb.AppendLine("desk front row: " + row.Count + " team objects off in 06 and 09");
            var lamp = Path(LAMP_09);
            if (lamp == null) sb.AppendLine("no " + LAMP_09);
            else
            {
                var act = tl.CreateTrack<ActivationTrack>(fg, "Desk lamp (mesh): away in 09"); pd.SetGenericBinding(act, lamp.gameObject); act.postPlaybackState = ActivationTrack.PostPlaybackState.Revert;
                var c1 = act.CreateDefaultClip(); Dur(c1, 0, CutT(8)); c1.displayName = "on the desk"; var c2 = act.CreateDefaultClip(); Dur(c2, CutT(9), d.end); c2.displayName = "on the desk";
                sb.AppendLine("desk lamp mesh off in 09 (children " + lamp.childCount + ", lights " + lamp.GetComponentsInChildren<Light>(true).Length + ")");
            }
        }

        // ---- Bodhi's hands
        var grp = tl.CreateTrack<GroupTrack>(null, "Bodhi's hands (hands chat's prefabs and clips)");
        foreach (var a in ARMS)
        {
            var t = root.transform.Find("BodhiHands/" + a.name); if (t == null) { sb.AppendLine("no " + a.name + " in the scene"); continue; }
            var ac = AssetDatabase.LoadAssetAtPath<AnimationClip>(BODHI + "Animations/" + a.clip + ".anim"); if (ac == null) { sb.AppendLine("missing hand clip " + a.clip); continue; }
            var act = tl.CreateTrack<ActivationTrack>(grp, a.name + " on"); pd.SetGenericBinding(act, t.gameObject); act.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;
            // shown on the cut frames; the clip keeps its own start (its timing against her is unchanged) and runs to the shown end
            // 12's hand stays where its clip leaves it through 13 (he looks away from the desk and back down to it)
            bool held = a.name == "BodhiArms_12"; float aEnd = held ? d.end : a.b;
            var on = act.CreateDefaultClip(); Dur(on, At(a.a), At(aEnd)); on.displayName = "in the picture";
            var at = tl.CreateTrack<AnimationTrack>(grp, a.name + ": " + a.clip); at.trackOffset = TrackOffset.ApplySceneOffsets; pd.SetGenericBinding(at, t.GetComponent<Animator>());
            var tc = at.CreateClip(ac); Dur(tc, a.a, Math.Max(aEnd, At(aEnd))); tc.displayName = a.clip; tc.easeInDuration = 0; tc.easeOutDuration = 0; ((AnimationPlayableAsset)tc.asset).removeStartOffset = false;
            if (held) ((AnimationPlayableAsset)tc.asset).loop = AnimationPlayableAsset.LoopMode.Off;
            sb.AppendLine("Bodhi hands: " + a.name + " " + a.clip + " shown " + on.start.ToString("F4", Inv) + "-" + on.end.ToString("F4", Inv) + ", clip " + tc.start.ToString("F4", Inv) + "-" + tc.end.ToString("F4", Inv) + " (clip " + ac.length.ToString("F2", Inv) + " s)");
        }

        // ---- shot 13
        double t13 = CutT(bakeShots);
        {
            var s13 = root.transform.Find("Shot13"); var emi = root.transform.Find("Emilia");
            if (s13 == null) sb.AppendLine("no Shot13 in the scene (Scene() first)");
            else
            {
                var g13 = tl.CreateTrack<GroupTrack>(null, "Shot 13 (made here): the cart piled with mail, its pusher, the POV's look and sigh, the fade to black");
                var c13 = WriteShot13(Fov13(clip));
                var ov13 = tl.CreateTrack<AnimationTrack>(stage, "13: the POV camera, the cart's path and sway, the pusher's path and head, the fade (one clip)");
                var oc13 = ov13.CreateClip(c13); oc13.start = 0; oc13.duration = d.end; oc13.displayName = "shot 13 keys"; oc13.easeInDuration = 0; oc13.easeOutDuration = 0; ((AnimationPlayableAsset)oc13.asset).removeStartOffset = false;
                var on13 = tl.CreateTrack<ActivationTrack>(g13, "Shot13 on (the cart, the pusher)"); pd.SetGenericBinding(on13, s13.gameObject); on13.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;
                var o1 = on13.CreateDefaultClip(); Dur(o1, t13, d.end); o1.displayName = "in the room";
                if (emi != null)
                {
                    // she stands where 12 left her (at the door, 5.9 m to his right): in 13 he looks that way
                    var eAct = tl.CreateTrack<ActivationTrack>(g13, "Emilia: not in 13 (she has left)"); pd.SetGenericBinding(eAct, emi.gameObject); eAct.postPlaybackState = ActivationTrack.PostPlaybackState.Revert;
                    var e1 = eAct.CreateDefaultClip(); Dur(e1, 0, t13); e1.displayName = "in the room";
                }
                var walk = Anim01GameBuild.LoadClip(Anim01GameBuild.WALK, "A_Walk_F_Masc"); var wanim = s13.Find("Pusher13") != null ? s13.Find("Pusher13").GetComponentInChildren<Animator>(true) : null;
                if (walk == null || wanim == null) sb.AppendLine("13: missing walk clip " + Anim01GameBuild.WALK + " or the pusher: he does not walk");
                else
                {
                    var wt = tl.CreateTrack<AnimationTrack>(g13, "13: the pusher's walk (in place, slowed to his own speed in pieces of 6 frames: faster on the turn's outside, down to a stop)");
                    wt.trackOffset = TrackOffset.ApplyTransformOffsets; wt.position = Vector3.zero; wt.rotation = Quaternion.identity; pd.SetGenericBinding(wt, wanim);
                    float wv = Anim01GameBuild.walkV; const int PIECE = 6; var pv = new List<float>(); double adv = 0;
                    for (int a = 0; a < StopF; a += PIECE) { int b = Math.Min(a + PIECE, StopF); float v = 0f; for (int k = a; k < b; k++) v += PusherSpeedF(k); v /= b - a; pv.Add(v); adv += (b - a) / 30.0 * (v / wv); }
                    double walkPhase0 = ((STOP_PHASE - adv) % walk.length + walk.length) % walk.length, phase = walkPhase0;
                    Action<int, int, float> seg = (fa, fb, v) =>
                    {
                        float ts = Mathf.Max(0.001f, v / wv);
                        var wc = wt.CreateClip(walk); Dur(wc, t13 + fa / 30.0, t13 + fb / 30.0); wc.timeScale = ts; wc.clipIn = phase % walk.length; wc.displayName = v > 0f ? "walk x" + ts.ToString("0.##", Inv) : "stands (the walk held)";
                        wc.easeInDuration = 0; wc.easeOutDuration = 0;
                        var ap = (AnimationPlayableAsset)wc.asset; ap.removeStartOffset = true; ap.applyFootIK = true; ap.loop = AnimationPlayableAsset.LoopMode.On;
                        phase += (fb - fa) / 30.0 * ts;
                    };
                    for (int i = 0; i < pv.Count; i++) seg(i * PIECE, Math.Min((i + 1) * PIECE, StopF), pv[i]); seg(StopF, TAIL_F, 0f);
                    sb.AppendLine("13: walk clip " + walk.length.ToString("F3", Inv) + " s at " + wv.ToString("F3", Inv) + " m/s, starts " + walkPhase0.ToString("F3", Inv) + " s in, stands still " + (phase % walk.length).ToString("F3", Inv) + " s in");
                }
                sb.AppendLine("shot 13: " + t13.ToString("F4", Inv) + "-" + d.end.ToString("F4", Inv) + " s (" + TAIL_F + " frames), the fade from frame " + (Frames - 1 - Mathf.RoundToInt(FADE_S * 30f)));
            }
        }

        // ---- texts
        Func<string, CaptionTextTrack> textTrack = n => { var t = tl.CreateTrack<CaptionTextTrack>(null, n); pd.SetGenericBinding(t, canvas.Find(n.Substring(0, n.IndexOf(':'))).GetComponent<TMP_Text>()); return t; };
        Action<CaptionTextTrack, double, double, string> addText = (t, a, b, x) => { var c = t.CreateClip<CaptionTextClip>(); Dur(c, a, b); ((CaptionTextClip)c.asset).text = x; c.displayName = x; EditorUtility.SetDirty(c.asset); };
        // (the baked spans end with the baked clip; 13's texts follow: the sounds as captions, English, until there is sound)
        int be = BakeEndFrame;
        var line = textTrack("Line: subtitles"); foreach (var s in d.text.Line.spans) addText(line, s.a / 30.0, Math.Min(s.b, be) / 30.0, s.text);
        addText(line, t13, t13 + 2.2, "<i>[cart wheels, a heavy cart]</i>");
        addText(line, t13 + SIGH_A + 0.1, t13 + SIGH_A + 1.5, "<color=#9ED1FF>Bodhi</color>   <i>(sighs)</i>");
        var note = textTrack("Note: stage directions (review only)"); foreach (var s in d.text.Note.spans) addText(note, s.a / 30.0, Math.Min(s.b, be) / 30.0, s.text.Replace(" (his hand: not in this version yet)", ""));
        addText(note, t13, d.end, "<i>A coworker wheels in a cart piled high with mail and looks at Bodhi. Bodhi sighs.</i>");
        var step = textTrack("Step: shot names (review only)"); for (int i = 0; i < d.shots.Length; i++) addText(step, CutT(i), CutT(i + 1), d.shots[i]);

        sb.AppendLine("clips held past the end: " + Anim01GameBuild.HoldPastEnd(tl, d.end));
        sb.AppendLine(Ch1Sound.Apply("V01", tl, pd, root));         // 11-16: the environment sounds (Ch1Sound.cs)
        EditorUtility.SetDirty(tl); AssetDatabase.SaveAssets();
        bool saved = EditorSceneManager.SaveScene(scene);
        sb.AppendLine("timeline " + TL + ", tracks " + tl.outputTrackCount + ", saved " + saved);
        return sb.ToString();
    }

    public static string Rebuild()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlaying) return "busy";
        string a = Scene(); if (!a.Contains("saved True")) return a;
        return a + "----" + Environment.NewLine + Timeline();
    }

    /// <summary>Reopens animate3 from disk: sampling in Edit mode poses the scene and switches team objects off.</summary>
    public static string Reload()
    {
        if (EditorApplication.isPlaying) return "stop Play first";
        var s = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        return "reopened " + s.path + ", dirty " + s.isDirty;
    }

    // ================================================================ sampling in Edit mode
    static PlayableDirector Director() { var pd = Find(DIRECTOR).GetComponent<PlayableDirector>(); pd.RebuildGraph(); return pd; }
    public static void PoseAt(PlayableDirector pd, double t)
    {
        var r = Find(ROOT); if (!r.activeSelf) r.SetActive(true); var cv = Find(CANVAS); if (!cv.activeSelf) cv.SetActive(true);
        var look = r.GetComponentInChildren<V01Look>(true); if (look != null) look.Apply(true);
        pd.time = Math.Min(t, D().end - 1e-4); pd.Evaluate();
        var smile = r.GetComponentInChildren<V01SmileEyes>(true); if (smile != null) smile.Apply();
        // 13: the pusher's hands go on the handle and his head turns after the walk pose is written (in Play: Anim01Pusher.LateUpdate)
        foreach (var p in r.GetComponentsInChildren<Anim01Pusher>(false)) if (p.isActiveAndEnabled) p.Apply(true);
    }
    static List<SkinnedMeshRenderer> Skins() { var root = Find(ROOT); return root != null ? new List<SkinnedMeshRenderer>(root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) : new List<SkinnedMeshRenderer>(); }

    public sealed class Shooter
    {
        public Camera cam; Canvas canvas; CanvasScaler scaler; System.Reflection.MethodInfo handle; GameObject go; bool text; TMP_Text[] texts; Material over; Image fade; Material fadeMat;
        public Shooter(bool withText)
        {
            text = withText; var ft = Find(ROOT).transform.Find("V01_Fade/Black"); fade = ft != null ? ft.GetComponent<Image>() : null;
            var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var mainCam = Camera.main; var cg = Find(CANVAS); canvas = cg.GetComponent<Canvas>(); scaler = cg.GetComponent<CanvasScaler>(); handle = typeof(CanvasScaler).GetMethod("Handle", BF);
            texts = cg.GetComponentsInChildren<TMP_Text>(true);
            go = new GameObject("_tmpV01Cam") { hideFlags = HideFlags.HideAndDontSave }; cam = go.AddComponent<Camera>(); cam.CopyFrom(mainCam); cam.enabled = false;
            var uacd = mainCam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (uacd != null) { var d = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); d.renderPostProcessing = uacd.renderPostProcessing; d.antialiasing = uacd.antialiasing; d.antialiasingQuality = uacd.antialiasingQuality; d.renderShadows = uacd.renderShadows; }
            if (text) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; Plane(); } else canvas.enabled = false;
            // The bars are painted straight into the picture (Bars), not drawn from the canvas plane 3 cm in front of the lens:
            // in r7b three frames (16.97, 24.13, 26.87 s) came out without them (user 11-13 22:50 "flashing").
            if (text) foreach (var img in cg.GetComponentsInChildren<Image>(true)) if (img.name.StartsWith("Letterbox_") && img.enabled) { bars.Add(img); img.enabled = false; }
        }
        readonly List<Image> bars = new List<Image>(); Material barMat;
        void Bars(RenderTexture rt)
        {
            if (bars.Count == 0) return;
            if (barMat == null) { barMat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave }; barMat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always); barMat.SetInt("_Cull", 0); barMat.SetInt("_ZWrite", 0); }
            RenderTexture.active = rt; GL.PushMatrix(); GL.LoadOrtho(); barMat.SetPass(0); GL.Begin(GL.QUADS); GL.Color(Color.black);
            foreach (var b in bars)
            {
                var r = (RectTransform)b.transform; Vector2 a = r.anchorMin, z = r.anchorMax;
                GL.Vertex3(a.x, a.y, 0); GL.Vertex3(a.x, z.y, 0); GL.Vertex3(z.x, z.y, 0); GL.Vertex3(z.x, a.y, 0);
            }
            GL.End(); GL.PopMatrix();
        }
        public void Plane() { if (text) canvas.planeDistance = cam.nearClipPlane * 1.02f; }
        /// <summary>The text pass's canvas distance: 0.3 m, or farther behind a narrow lens so that the picture there stays at
        /// least 12 cm high (a 13 deg lens leaves 7 cm at 0.3 m and TextMeshPro draws filled boxes: V02 06, Anim01 04, 11-14).</summary>
        float TextPlane() { return Mathf.Min(Mathf.Max(0.3f, 0.06f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)), cam.farClipPlane * 0.5f); }
        public void ToShot(double t)
        {
            var c = Find(ROOT).transform.Find("Cams/CM_" + (ShotAt(t) + 1).ToString("00")).GetComponent<CinemachineCamera>();
            cam.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation); var lens = c.GetComponent<V01CamLens>(); if (lens != null) lens.Copy();
            cam.fieldOfView = c.Lens.FieldOfView; cam.nearClipPlane = 0.03f; Plane();
        }
        /// <summary>Two passes, as in Anim01GameBuild: the bars with the picture on a plane just behind the near plane (nothing
        /// comes in front of them), then the text alone from 0.3 m on a clear background, laid over.</summary>
        public void Render(RenderTexture rt)
        {
            if (!text) { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; RenderTexture.active = rt; return; }
            var on = new bool[texts.Length]; for (int i = 0; i < texts.Length; i++) { on[i] = texts[i].enabled; texts[i].enabled = false; }
            cam.targetTexture = rt; Plane(); handle.Invoke(scaler, null); Canvas.ForceUpdateCanvases();
            cam.Render(); Bars(rt);
            bool any = false; for (int i = 0; i < texts.Length; i++) { texts[i].enabled = on[i]; any |= on[i] && texts[i].gameObject.activeInHierarchy && !string.IsNullOrEmpty(texts[i].text); }
            if (any)
            {
                if (over == null) over = new Material(Shader.Find("Hidden/Anim01/TextOver")) { hideFlags = HideFlags.HideAndDontSave };
                var others = new List<Graphic>(); foreach (var g in canvas.GetComponentsInChildren<Graphic>(false)) if (!(g is TMP_Text) && g.enabled) { others.Add(g); g.enabled = false; }
                var d = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); bool post = d != null && d.renderPostProcessing;
                int mask = cam.cullingMask; var flags = cam.clearFlags; var bg = cam.backgroundColor;
                var rt2 = RenderTexture.GetTemporary(rt.descriptor);
                cam.cullingMask = 1 << 5; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0f, 0f, 0f, 0f); if (d != null) d.renderPostProcessing = false;
                canvas.planeDistance = TextPlane(); handle.Invoke(scaler, null); Canvas.ForceUpdateCanvases(); foreach (var x in texts) if (x.enabled) x.ForceMeshUpdate(); Canvas.ForceUpdateCanvases();
                cam.targetTexture = rt2; cam.Render();
                Graphics.Blit(rt2, rt, over); RenderTexture.ReleaseTemporary(rt2);
                cam.cullingMask = mask; cam.clearFlags = flags; cam.backgroundColor = bg; if (d != null) d.renderPostProcessing = post;
                foreach (var g in others) g.enabled = true; Plane();
            }
            // 13's fade to black: an overlay canvas in Play (over the bars and the texts); here laid over the finished frame
            if (fade != null && fade.color.a > 0.001f) { if (fadeMat == null) fadeMat = Anim01GameBuild.FadeMaterial(); Anim01GameBuild.FadeOver(rt, fade.color.a, fadeMat); }
            cam.targetTexture = null; RenderTexture.active = rt;
        }
        public void Done()
        {
            if (text) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; handle.Invoke(scaler, null); } else canvas.enabled = true;
            if (over != null) UnityEngine.Object.DestroyImmediate(over); if (fadeMat != null) UnityEngine.Object.DestroyImmediate(fadeMat);
            foreach (var b in bars) if (b != null) b.enabled = true; if (barMat != null) UnityEngine.Object.DestroyImmediate(barMat);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    /// <summary>Contact sheet. times: "1.0,2.5,..."; view: "" = the shot camera, or "x,y,z,ax,ay,az,fov" (one for all cells
    /// or one per cell, separated by ";"). Written to docs/status_shots/unity/outName (or a full path).</summary>
    public static string Sheet(string times, string outName, int cols, int cellW, string view = "", bool text = true)
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        var ts = new List<double>(); foreach (var s in times.Split(',')) if (s.Trim().Length > 0) ts.Add(double.Parse(s.Trim(), Inv));
        var pd = Director(); var skins = Skins(); foreach (var s in skins) s.forceMatrixRecalculationPerRender = true;
        PoseAt(pd, ts[0]);
        var sh = new Shooter(text);
        int rows = (ts.Count + cols - 1) / cols, cellH = cellW * 9 / 16;
        var rt = new RenderTexture(cellW, cellH, 24); rt.antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
        var sheet = new Texture2D(cellW * cols, cellH * rows, TextureFormat.RGB24, false);
        var fill = new Color[sheet.width * sheet.height]; for (int i = 0; i < fill.Length; i++) fill[i] = Color.black; sheet.SetPixels(fill);
        string[] views = view.Split(';'); var log = new StringBuilder();
        for (int n = 0; n < ts.Count; n++)
        {
            double t = ts[n]; PoseAt(pd, t);
            string vw = (views.Length == ts.Count ? views[n] : views[0]).Trim();
            if (vw.Length > 0) { var fp = vw.Split(','); var fv = new float[7]; for (int i = 0; i < 7; i++) fv[i] = float.Parse(fp[i].Trim(), Inv); sh.cam.transform.position = new Vector3(fv[0], fv[1], fv[2]); sh.cam.transform.LookAt(new Vector3(fv[3], fv[4], fv[5])); sh.cam.fieldOfView = fv[6]; sh.cam.nearClipPlane = 0.03f; sh.Plane(); }
            else sh.ToShot(t);
            sh.Render(rt);
            sheet.ReadPixels(new Rect(0, 0, cellW, cellH), (n % cols) * cellW, (rows - 1 - n / cols) * cellH);
            log.AppendLine(t.ToString("F2", Inv) + " shot " + (ShotAt(t) + 1).ToString("00"));
        }
        RenderTexture.active = null;
        for (int x = 0; x < sheet.width; x++) for (int r = 1; r < rows; r++) sheet.SetPixel(x, r * cellH, Color.white);
        for (int y = 0; y < sheet.height; y++) for (int c = 1; c < cols; c++) sheet.SetPixel(c * cellW, y, Color.white);
        sheet.Apply();
        string path = outName.Contains(":") ? outName : System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../../ImPossible-Characters/docs/status_shots/unity", outName));
        File.WriteAllBytes(path, sheet.EncodeToPNG());
        sh.Done(); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(sheet);
        foreach (var s in skins) s.forceMatrixRecalculationPerRender = false;
        Reload();   // the sampled state is not marked dirty: put the scene back so nothing of it can be saved (11-14)
        return "wrote " + path + "\n" + log;
    }

    /// <summary>Renders frames [from, from + count) at 30 fps to dir/f_00000.jpg. Edit mode.</summary>
    public static string Movie(string dir, int from, int count, int width = 1920)
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Directory.CreateDirectory(dir);
        var pd = Director(); var skins = Skins(); foreach (var s in skins) s.forceMatrixRecalculationPerRender = true;
        PoseAt(pd, from / 30.0);
        var sh = new Shooter(true);
        int height = width * 9 / 16;
        var rt = new RenderTexture(width, height, 24); rt.antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        int last = Mathf.Min(from + count, Frames), done = 0; string again = "";
        for (int f = from; f < last; f++)
        {
            double t = f / 30.0;
            // the bars are black on every frame: one drawn without them (a failed text pass, Anim01GameBuild.BarsBlack) is drawn again
            for (int tries = 0; ; tries++)
            {
                PoseAt(pd, t); sh.ToShot(t); sh.Render(rt);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); RenderTexture.active = null;
                if (Anim01GameBuild.BarsBlack(tex) || tries >= 3) { if (tries > 0) again += f + (Anim01GameBuild.BarsBlack(tex) ? "" : "!") + " "; break; }
            }
            File.WriteAllBytes(System.IO.Path.Combine(dir, "f_" + f.ToString("00000") + ".jpg"), tex.EncodeToJPG(93));
            done++;
        }
        sh.Done(); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
        foreach (var s in skins) s.forceMatrixRecalculationPerRender = false;
        Reload();   // as Sheet()
        return "frames " + from + ".." + (from + done - 1) + " of " + Frames + ", " + sw.ElapsedMilliseconds + " ms, drawn again (no bars the first time; ! = still none): " + (again.Length > 0 ? again.Trim() : "none");
    }
}
