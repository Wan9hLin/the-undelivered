// Anim02, the S10 epilogue as an in-game animation: blockout r1 (ImPossible-Characters/docs/shots/anim02.md; user
// 2026-11-26: "build it as planned": the whole S10 picture becomes ours, Worth Delivering 20 s, Later 26 s, with Bodhi's
// first-person hands, the stamp that hesitates over the hand-written letter, Emilia's bag, the blue-house letter on the
// Later pile, the paper crane; no time-lapse).
//
// Two Timelines, one per ending, over the same scene objects (root "Anim02", saved switched off):
//   TL_Anim02_Worth  W1 the fifth basket, W2 the work, W3 the hand-written letter, W4 into the basket, W5 Emilia's bag,
//                    W6 pull back
//   TL_Anim02_Later  L1 the fifth basket, L2 the work, L3 the hand-written letter, L4 the coworker, L5 the basket,
//                    L6 his face, L7 the hands, L8 the clock, L9 pull back
// The team's S10 flow runs underneath (Anim02Bridge on "InGameFlow"); the coworker, both recorded lines, their captions,
// the room tone and the clock's tick are the team's own. Nothing of the team's is changed except that PostOffice.unity
// gains our objects (as it holds V01, Anim01 and V02).
// Blockout: the hands play the existing clips. Where the plan needs a new hand clip (W3 the stamp put down, W4 both hands
// carry the envelope, L3 one hand slides it away) a stand-in plays and the review note says so.
//
// Run through UnityMCP execute_code, all in Edit mode:
//   Anim02GameBuild.Rebuild()                       scene objects, both Timelines, the bridge; saves PostOffice.unity
//   Anim02GameBuild.Sheet("Worth", "1,4,7", path)   contact sheet through the shot cameras (Edit-mode stand-in for the
//                                                   S10 state; the coworker is posed roughly); reloads the scene
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ImPossible.PostOffice.H5;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

public static class Anim02GameBuild
{
    public const string DIR = "Assets/InGameAnimation/Anim02/";
    public const string SCENE = "Assets/Scenes/PostOffice.unity";
    public const string ROOT = "Anim02", CANVAS = "Anim02_Text", CAMERA = "Anim02_Camera", FLOW = "InGameFlow";
    const string BODHI = "Assets/InGameAnimation/Characters/Bodhi/";
    const string ARMS = BODHI + "Prefabs/PF_Bodhi_FPArms_Anim01.prefab";
    const string FONT = "Assets/Fonts/AlegreyaSans-Bold SDF.asset";
    const string SOUND = "Assets/PostOffice/Sound/";
    const string MIXER = "Assets/Shared/H1/H1SharedAudio.mixer";
    const string TIME_CARD = "8:43 a.m.";   // S1OpeningController.FormatOpeningTimeLabel() (the team's S10 entry card)
    public const float FADE_IN = 1f, FADE_OUT = 2f;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ---------------------------------------------------------------- places (game metres, PostOffice.unity)
    internal static readonly Vector3 WORK = new Vector3(-1.42f, 1.5141f, 3.185f), WORK_AIM = new Vector3(-1.42f, 0.68f, 2.633f);   // the seated work camera (BodhiAutoStamp)
    static readonly Vector3 ARMS_POS = new Vector3(-1.42f, 0.808f, 3.3531f);
    static readonly Vector3 PILE = new Vector3(-1.382f, 0.87f, 3.065f);            // the top of the letter pile
    static readonly Vector3 BASKET = new Vector3(-2.474f, 0.87f, 2.963f);          // the fifth basket
    // Bodhi's look at the work: 4.5 deg lower than the game's work camera, so the letter under the hands clears the lower bar
    static readonly Vector3 POV_AIM = new Vector3(-1.42f, 0.639f, 2.70f);
    static readonly Vector3 FACE = new Vector3(-2.60f, 1.60f, 1.60f);              // the coworker where he stands, collar height (the team's look target is 1.578 high)
    static readonly Vector3 FACE_CU = new Vector3(-2.606f, 1.80f, 1.60f);          // between his chin and eyes (our model's head bone is 1.774 high)
    static readonly Vector3 CLOCK = new Vector3(-0.185f, 1.03f, 2.935f);           // the red desk clock
    static readonly Vector3 BAG_POS = new Vector3(-3.01f, 0.812f, 2.93f);          // Emilia's bag: the desk's right end, beside the fifth basket (declared before CAMS, which uses it)
    const float MAT_Y = 0.812f;                                                    // the green mat's top

    // ---------------------------------------------------------------- cameras
    struct Cam { public string id; public Vector3 pos; public Quaternion rot; public float vfov, near; }
    static float Vfov(float mm) { return 2f * Mathf.Atan(12f / mm) * Mathf.Rad2Deg; }
    static Cam CA(string id, Vector3 pos, Vector3 aim, float vfov, float near = 0.02f) { return new Cam { id = id, pos = pos, rot = Quaternion.LookRotation(aim - pos, Vector3.up), vfov = vfov, near = near }; }
    static Cam CE(string id, Vector3 pos, Vector3 euler, float vfov, float near = 0.02f) { return new Cam { id = id, pos = pos, rot = Quaternion.Euler(euler), vfov = vfov, near = near }; }
    const int C_BASKET = 0, C_POV = 1, C_LETTER = 2, C_PAN = 3, C_BAG = 4, C_PULL = 5, C_RISE = 6, C_BASKETTOP = 7, C_FACE = 8, C_HANDS = 9, C_CLOCK = 10, C_COWORKER = 11;
    static readonly Cam[] CAMS = {
        // the team's own basket introduction camera (S10 anchors "Basket Introduction Camera")
        CE("Basket", new Vector3(-2.13f, 1.15f, 3.43f), new Vector3(31f, 222f, 0f), 60f),
        CA("POV", WORK, POV_AIM, 60f),
        // a long lens from Bodhi's eyes onto the top letter: the address fills the picture
        CA("Letter", WORK, PILE, 24f),
        CA("Pan", WORK, POV_AIM, 60f),                                     // W4: turns from the work to the fifth basket (stage clip)
        CA("Bag", BAG_POS + new Vector3(0.36f, 0.68f, 0.82f), BAG_POS + new Vector3(0.03f, 0.03f, 0.13f), 36f),   // from the bag's front
        // W6 / L9: rises over the desk looking down; the picture's lower edge stays on the desk's near edge, so Bodhi's
        // forearms come in from below and his body never shows (stage clip)
        CE("Pull", new Vector3(-1.50f, 1.90f, 3.30f), new Vector3(68f, 180f, 0f), 50f),
        CA("Rise", WORK, POV_AIM, 50f),                                    // L4: lifts from the desk to the coworker (stage clip)
        // over the basket, square to the letter that lies in it (the basket stands at 38 deg)
        CA("BasketTop", new Vector3(-2.16f, 1.80f, 3.35f), new Vector3(-2.47f, 0.92f, 2.97f), 28f),
        CA("Face", WORK + new Vector3(0f, 0.05f, 0f), FACE_CU, 24f),
        // from Bodhi's left, low: the left hand near, the stamp in the right hand, the "Later" basket behind them
        CA("Hands", new Vector3(-0.70f, 1.20f, 3.26f), new Vector3(-1.75f, 0.88f, 3.00f), 23f),
        // the red clock with the paper crane in front of it
        CA("Clock", new Vector3(-1.05f, 1.30f, 3.75f), new Vector3(-0.45f, 0.93f, 2.98f), 30f),
        // L4 (r2): from Bodhi's eyes, the coworker from the belt up with the envelope he holds before his chest
        CA("Coworker", WORK + new Vector3(0f, 0.02f, 0f), new Vector3(-2.56f, 1.53f, 1.60f), 35f),
    };
    static readonly Vector3 PULL_END = new Vector3(-1.60f, 3.50f, 2.90f); const float PULL_END_PITCH = 78f;

    // ---------------------------------------------------------------- the two endings
    internal struct Seg { public int a, b; public string clip; public float f0, speed; public bool loop; public int blend; }
    static Seg S(int a, int b, string clip, float f0, bool loop = false, int blend = 0) { return new Seg { a = a, b = b, clip = clip, f0 = f0, speed = 1f, loop = loop, blend = blend }; }
    static Seg Hold(int a, int b, string clip, float f0) { return new Seg { a = a, b = b, clip = clip, f0 = f0, speed = 0.001f }; }
    internal struct Sfx { public int f; public string clip; public float vol; }
    static Sfx X(int f, string clip, float vol = 1f) { return new Sfx { f = f, clip = clip, vol = vol }; }
    const string THUD = "SFX_STAMP_IMPACT", PICK = "SFX_LETTER_PICKUP", LAND = "SFX_BASKET_DROP", DROP = "SFX_LETTER_DROP", FLIP = "SFX_LETTER_FLIP";
    // Work_A strikes at clip frame 13, grabs at 32, lets go at 49, the letter lands at 62; Work_B 14 / 32 / 49 / 61 (docs/24)
    const int A_THUD = 13, A_GRAB = 32, A_LAND = 62, B_THUD = 14, B_GRAB = 32, B_LAND = 61;
    public const int PLACE_AT = 250;     // Worth: the timeline frame where the Place clip starts (W4 cuts in at 255, its frame 5)

    public sealed class End
    {
        public string id; public bool worth; public int frames;
        public int[] cut; public string[] shot, name, note; public int[] cam;
        internal Seg[] arm; public int[] armsOn, ordinary, handWritten, landedReturn, landedHold, carryOn;
        internal Sfx[] sfx;
        public float carryFrom, carryTo;        // seconds: the hand-written envelope leaves the pile, lies in the basket
        public float teamFade, teamHold, teamReturn, teamSorting, dialogueAt;
        public string Director { get { return "Timeline_Anim02_" + id; } }
        public string TL { get { return DIR + "TL_Anim02_" + id + ".playable"; } }
        public string Stage { get { return DIR + "A_Stage_Anim02_" + id + ".anim"; } }
        public float Length { get { return frames / 30f; } }
    }

    static readonly End WORTH = new End
    {
        id = "Worth", worth = true, frames = 600,
        cut = new[] { 0, 90, 180, 255, 345, 405, 600 },
        shot = new[] { "W1", "W2", "W3", "W4", "W5", "W6" },
        name = new[] { "W1  The fifth basket", "W2  The work", "W3  The hand-written letter", "W4  Into the basket", "W5  Emilia's bag", "W6  Pull back" },
        note = new[] { "", "", "", "", "", "" },
        cam = new[] { C_BASKET, C_POV, C_LETTER, C_PAN, C_BAG, C_PULL },
        arm = new[] {
            S(90, 180, "Work_A", 0f),                          // W2: thud 3.43 s, the toss lands in Return 5.07
            S(180, 189, "Work_A", 0f), Hold(189, 210, "Work_A", 9f),   // W3: the stamp lifts off the hand-written letter and waits 0.7 s
            S(204, PLACE_AT, "Stop", 0f, false, 6),            // ... and is put down (it stands from Stop's frame 40 = 8.13 s)
            // W4 (r2): from that pose the right hand takes the envelope and lays it into the basket (Anim02HandClip)
            S(PLACE_AT, 345, "Place", 0f),
            S(405, 600, "Work_B", 0f, true),                   // W6: back at work, two thuds (13.97, 16.97), tosses into Hold
        },
        armsOn = new[] { 90, 345, 405, 600 },
        ordinary = new[] { 90, 180, 405, 600 }, handWritten = new[] { 180, 255 },
        landedReturn = new[] { 180, 600 }, landedHold = new[] { 495, 600 }, carryOn = new[] { 255, 600 },
        carryFrom = 8.6f, carryTo = 10.2f,     // (Worth: the envelope follows Anim02HandClip.LetterAt instead)
        sfx = new[] { X(90 + A_THUD, THUD), X(90 + A_GRAB, PICK), X(90 + A_LAND, LAND),
            X(PLACE_AT + Anim02HandClip.F_GRIP, PICK, 0.6f), X(PLACE_AT + Anim02HandClip.F_LAND, DROP, 0.5f), X(366, THUD, 0.6f),
            X(405 + B_THUD, THUD), X(405 + B_GRAB, PICK), X(405 + B_LAND, LAND), X(495 + B_THUD, THUD), X(495 + B_GRAB, PICK), X(495 + B_LAND, LAND) },
        // the team's flow underneath reaches its pullback at 13.5 s: entry 5.02 + letters 7.48 + its 1 s hold
        teamFade = 3f, teamHold = 0.52f, teamReturn = 1.5f, teamSorting = 9f, dialogueAt = -1f,
    };

    static readonly End LATER = new End
    {
        id = "Later", worth = false, frames = 780,
        cut = new[] { 0, 90, 180, 240, 330, 372, 429, 507, 606, 780 },
        shot = new[] { "L1", "L2", "L3", "L4", "L5", "L6", "L7", "L8", "L9" },
        name = new[] { "L1  The fifth basket", "L2  The work", "L3  The hand-written letter", "L4  The coworker", "L5  The basket", "L6  His face", "L7  The hands", "L8  The clock", "L9  Pull back" },
        note = new[] { "", "", "", "", "", "", "", "", "" },
        cam = new[] { C_BASKET, C_POV, C_LETTER, C_COWORKER, C_BASKETTOP, C_FACE, C_HANDS, C_CLOCK, C_PULL },
        arm = new[] {
            S(90, 180, "Work_A", 0f),
            S(180, 188, "Work_A", 0f), Hold(188, 209, "Work_A", 8f),   // L3: the stamp lifts a little, no wait: the envelope is slid away
            S(203, 217, "Work_A", 76f, false, 6),              // ... and the stamp comes down on the next letter
            Hold(217, 330, "Work_A", 0f),                      // L4: the hands lie still while he looks up
            // L7: he stamps as he starts to answer (thud 14.77) and the hand stays on the stamp while he speaks
            // (the toss would swing the left sleeve across this camera: Play still 16.2 s of the first run)
            S(429, 445, "Work_B", 0f), Hold(445, 507, "Work_B", 16f),
            S(606, 780, "Work_B", 16f, true),                  // L9: the hands go on: the stamped letter is tossed (lands 21.7), then the next (thud 23.13)
        },
        armsOn = new[] { 90, 330, 429, 507, 606, 780 },
        ordinary = new[] { 90, 180, 190, 330, 429, 507, 606, 780 }, handWritten = new[] { 180, 190 },
        landedReturn = new[] { 180, 780 }, landedHold = new[] { 680, 780 }, carryOn = new[] { 190, 240 },
        carryFrom = 6.3333f, carryTo = 7.5f,
        sfx = new[] { X(90 + A_THUD, THUD), X(90 + A_GRAB, PICK), X(90 + A_LAND, LAND), X(192, FLIP),
            X(429 + B_THUD, THUD),
            X(606 + B_GRAB - 16, PICK), X(606 + B_LAND - 16, LAND), X(680 + B_THUD, THUD), X(680 + B_GRAB, PICK), X(680 + B_LAND, LAND) },
        // the team's flow underneath: entry 1.1 s, letters 2.5 s each; the first letter lands in the fifth basket at 4.34 s
        // (the coworker starts walking), all four are done at 7.58 s, the question starts at 8.0 s (Anim02Bridge)
        teamFade = 0.5f, teamHold = 0.1f, teamReturn = 0.5f, teamSorting = 7.5f, dialogueAt = 8f,
    };

    public static End Get(string id) { return string.Equals(id, "Later", StringComparison.OrdinalIgnoreCase) ? LATER : WORTH; }
    public static int ShotAt(End e, double t) { int f = (int)Math.Floor(t * 30.0 + 1e-6), i = 0; while (i < e.shot.Length - 1 && f >= e.cut[i + 1]) i++; return i; }
    static float T(End e, int shot) { return e.cut[shot] / 30f; }

    // ---------------------------------------------------------------- what moves (the stage clip samples these 30 times a second)
    static float Smooth(float a, float b, float t) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - a) / Mathf.Max(1e-4f, b - a))); }
    static float Linear(float a, float b, float t) { return Mathf.Clamp01((t - a) / Mathf.Max(1e-4f, b - a)); }

    static void CamAt(End e, int cam, float t, out Vector3 pos, out Quaternion rot)
    {
        var c = CAMS[cam]; pos = c.pos; rot = c.rot;
        int shot = Array.IndexOf(e.cam, cam); if (shot < 0) return;
        float a = T(e, shot), b = T(e, shot + 1);
        switch (cam)
        {
            case C_BASKET: pos = c.pos + (c.rot * Vector3.forward) * 0.05f * Linear(a, b, t); break;                 // a 5 cm push-in
            case C_CLOCK: pos = c.pos + (c.rot * Vector3.forward) * 0.10f * Linear(a, b, t); break;
            case C_FACE: pos = c.pos + (c.rot * Vector3.forward) * 0.03f * Linear(a, b, t); break;
            case C_BAG: pos = c.pos + (c.rot * Vector3.forward) * 0.04f * Linear(a, b, t); break;
            case C_COWORKER: pos = c.pos + (c.rot * Vector3.forward) * 0.05f * Linear(a, b, t); break;
            case C_PAN:
                {   // W4: the head turns once, slowly, from the work to the fifth basket (1.7 s) and leans towards it, then rests
                    // (r2: it follows the hand: the grip is at 9.4 s, the envelope is over the basket at 10.5 s)
                    float k = Smooth(a + 0.85f, a + 2.25f, t);
                    pos = c.pos + (Anim02HandClip.LEAN + new Vector3(0f, 0.02f, 0f)) * k;      // the head goes with the body
                    // (r2: aimed past the basket, 51 deg to his right: turned all the way to it, 71 deg, the picture's lower
                    // right corner showed his own shoulder and side)
                    rot = Quaternion.Slerp(c.rot, Quaternion.LookRotation(BASKET + new Vector3(0f, 0f, -0.30f) - pos, Vector3.up), k);
                    break;
                }
            case C_RISE:
                {   // L4: the eyes lift from the desk to the coworker (1.4 s)
                    float k = Smooth(a + 0.1f, a + 1.5f, t);
                    rot = Quaternion.Slerp(c.rot, Quaternion.LookRotation(FACE - pos, Vector3.up), k);
                    break;
                }
            case C_PULL:
                {
                    float k = Smooth(a, b, t);
                    pos = Vector3.Lerp(c.pos, PULL_END, k);
                    rot = Quaternion.Slerp(c.rot, Quaternion.Euler(PULL_END_PITCH, 180f, 0f), k);
                    break;
                }
        }
    }

    // the hand-written envelope: on the pile, then an arc into the fifth basket (the still pose it is saved with)
    static Vector3 carryP0, carryP1; static Quaternion carryR0, carryR1;
    static void CarryAt(End e, float t, out Vector3 pos, out Quaternion rot)
    {
        if (e.worth) { Anim02HandClip.LetterSample(t * 30f - PLACE_AT, carryP0, carryR0, carryP1, carryR1, out pos, out rot); return; }
        float k = Smooth(e.carryFrom, e.carryTo, t);
        pos = Vector3.Lerp(carryP0, carryP1, k) + Vector3.up * (0.002f + (e.worth ? 0.12f : 0.03f) * Mathf.Sin(Mathf.PI * k));
        if (k >= 1f) pos = carryP1;
        rot = Quaternion.Slerp(carryR0, carryR1, k);
    }

    public static float FadeAt(End e, float t)
    {
        float x = t < FADE_IN ? 1f - t / FADE_IN : Mathf.Clamp01((t - (e.Length - FADE_OUT)) / FADE_OUT);
        return Anim01GameBuild.FadeAlpha(x);
    }

    // ---------------------------------------------------------------- helpers
    static GameObject RootGo(string name)
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (go.name == name) return go;
        return null;
    }
    static Transform PathT(string path)
    {
        int s = path.IndexOf('/'); var root = RootGo(s < 0 ? path : path.Substring(0, s));
        return root == null ? null : s < 0 ? root.transform : root.transform.Find(path.Substring(s + 1));
    }
    static GameObject Child(Transform parent, string name) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
    internal static Transform Deep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = Deep(c, name); if (f != null) return f; }
        return null;
    }
    internal static AnimationClip ArmClip(string n)
    {
        if (n == "Place") return AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim02HandClip.CLIP);     // made by Anim02HandClip.Build
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(BODHI + "Animations/A_Bodhi_FP_Anim01_" + n + ".anim");
    }
    static string J(Vector3 v) { return "(" + v.x.ToString("F3", Inv) + ", " + v.y.ToString("F3", Inv) + ", " + v.z.ToString("F3", Inv) + ")"; }
    static Bounds RendBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true); var b = new Bounds(go.transform.position, Vector3.zero);
        for (int i = 0; i < rs.Length; i++) { if (i == 0) b = rs[i].bounds; else b.Encapsulate(rs[i].bounds); }
        return b;
    }

    /// <summary>A copy of a team object that only draws: its transforms, meshes, materials and 3D texts. Scripts, colliders,
    /// audio and the like are taken off the copy (the team's object is only read). World pose kept.</summary>
    static GameObject StillCopy(GameObject src, Transform parent, string name)
    {
        var go = UnityEngine.Object.Instantiate(src); go.name = name; go.SetActive(true);
        go.transform.SetParent(parent, true); go.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
        for (int pass = 0; pass < 4; pass++)
        {
            bool any = false;
            foreach (var c in go.GetComponentsInChildren<Component>(true))
            {
                if (c == null || c is Transform || c is MeshFilter || c is MeshRenderer || c is TMP_Text || c is CanvasRenderer) continue;
                UnityEngine.Object.DestroyImmediate(c); any = true;
            }
            if (!any) break;
        }
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
        return go;
    }

    static TextMeshProUGUI MakeText(Transform canvas, string name, Vector2 aMin, Vector2 aMax, float size, Color col, TextAlignmentOptions align, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)); go.layer = 5; go.transform.SetParent(canvas, false);
        var rt = (RectTransform)go.transform; rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
        var t = go.GetComponent<TextMeshProUGUI>(); if (font != null) t.font = font; t.fontSize = size; t.color = col; t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false; t.text = "";
        return t;
    }

    static void Span(TimelineClip c, double a, double b)
    {
        c.start = a; double d = b - a;
        while (a + d > b) d -= 1e-12;
        c.duration = d;
    }

    // ---------------------------------------------------------------- curve writing (30 fps samples, linear keys)
    sealed class Writer
    {
        readonly int frames;
        public readonly List<EditorCurveBinding> b = new List<EditorCurveBinding>(); public readonly List<AnimationCurve> c = new List<AnimationCurve>();
        public Writer(int frames) { this.frames = frames; }
        public void Float(string path, Type type, string prop, Func<float, float> f)
        {
            var keys = new List<Keyframe>(frames + 1); float prev = 0, prev2 = 0;
            for (int k = 0; k <= frames; k++)
            {
                float t = k / 30f, v = f(t);
                if (k >= 2 && Mathf.Abs(v - prev) < 1e-6f && Mathf.Abs(prev - prev2) < 1e-6f) keys[keys.Count - 1] = new Keyframe(t, v);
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
            Float(path, typeof(Transform), "m_LocalPosition.x", t => f(t).x); Float(path, typeof(Transform), "m_LocalPosition.y", t => f(t).y); Float(path, typeof(Transform), "m_LocalPosition.z", t => f(t).z);
        }
        public void Rot(string path, Func<float, Quaternion> f)
        {
            var q = new Quaternion[frames + 1];
            for (int k = 0; k <= frames; k++) { q[k] = f(k / 30f); if (k > 0 && Quaternion.Dot(q[k], q[k - 1]) < 0f) q[k] = new Quaternion(-q[k].x, -q[k].y, -q[k].z, -q[k].w); }
            Func<float, int> at = t => Mathf.Clamp(Mathf.RoundToInt(t * 30f), 0, frames);
            Float(path, typeof(Transform), "m_LocalRotation.x", t => q[at(t)].x); Float(path, typeof(Transform), "m_LocalRotation.y", t => q[at(t)].y);
            Float(path, typeof(Transform), "m_LocalRotation.z", t => q[at(t)].z); Float(path, typeof(Transform), "m_LocalRotation.w", t => q[at(t)].w);
        }
        public void Into(AnimationClip clip) { clip.ClearCurves(); AnimationUtility.SetEditorCurves(clip, b.ToArray(), c.ToArray()); EditorUtility.SetDirty(clip); }
    }

    // ================================================================ scene
    public static string Scene()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "busy: playing " + EditorApplication.isPlaying + ", compiling " + EditorApplication.isCompiling;
        var sb = new StringBuilder();
        var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (active.isDirty) return "the open scene has unsaved changes: tell the user first";
        active = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);     // from disk: sampling leaves team objects switched without marking the scene
        if (!AssetDatabase.IsValidFolder(DIR + "Props")) AssetDatabase.CreateFolder(DIR.TrimEnd('/'), "Props");
        foreach (string old in new[] { ROOT, WORTH.Director, LATER.Director })
        { var go = RootGo(old); if (go != null) { UnityEngine.Object.DestroyImmediate(go); sb.AppendLine("removed " + old); } }

        var s10 = UnityEngine.Object.FindFirstObjectByType<PostOfficeS10Scene>(FindObjectsInactive.Include);
        var opening = RootGo("S1 Opening");
        if (s10 == null || opening == null) return "the team's S10 scene component or \"S1 Opening\" is missing";

        foreach (var e in new[] { WORTH, LATER })
        {
            var dirGo = new GameObject(e.Director); var pd = dirGo.AddComponent<PlayableDirector>();
            pd.playOnAwake = false; pd.extrapolationMode = DirectorWrapMode.Hold; pd.timeUpdateMode = DirectorUpdateMode.GameTime;
        }
        var root = new GameObject(ROOT); root.AddComponent<Animator>();

        // our own camera for the Cinemachine track (the team's Main Camera is left alone); its Camera stays off until the bridge plays
        var main = Camera.main;
        var camGo = Child(root.transform, CAMERA); var cam = camGo.AddComponent<Camera>(); if (main != null) cam.CopyFrom(main); cam.enabled = false;
        var uacdMain = main != null ? main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
        var uacd = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (uacdMain != null) { uacd.renderPostProcessing = uacdMain.renderPostProcessing; uacd.antialiasing = uacdMain.antialiasing; uacd.antialiasingQuality = uacdMain.antialiasingQuality; uacd.renderShadows = uacdMain.renderShadows; }
        camGo.AddComponent<CinemachineBrain>();
        var cams = Child(root.transform, "Cameras");
        foreach (var c in CAMS)
        {
            var go = Child(cams.transform, "CM_A02_" + c.id); go.transform.localPosition = c.pos; go.transform.localRotation = c.rot;
            var cm = go.AddComponent<CinemachineCamera>(); var lens = cm.Lens; lens.FieldOfView = c.vfov; lens.NearClipPlane = c.near; lens.FarClipPlane = 200f; cm.Lens = lens; cm.Priority = 0;
        }

        // Bodhi's arms (the Anim01 prefab: no team code on it; it carries the real Return stamp and letter)
        var armsPf = AssetDatabase.LoadAssetAtPath<GameObject>(ARMS); if (armsPf == null) return "missing " + ARMS;
        var arms = (GameObject)PrefabUtility.InstantiatePrefab(armsPf, active); arms.name = "BodhiArms";
        arms.transform.SetParent(root.transform, false); arms.transform.localPosition = ARMS_POS; arms.transform.localRotation = Quaternion.Euler(0, 180, 0); arms.transform.localScale = Vector3.one;
        var an = arms.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var workA = ArmClip("Work_A"); var workB = ArmClip("Work_B"); if (workA == null || workB == null) return "missing the Work_A / Work_B arm clips";
        var handLetter = Deep(arms.transform, "HandLetter"); var ordinary = handLetter != null && handLetter.childCount > 0 ? handLetter.GetChild(0) : null;
        if (ordinary == null) return "the arms prefab has no HandLetter visual";
        ordinary.name = "Letter_Ordinary";

        var props = Child(root.transform, "Props");
        // where a tossed letter lies: still copies of the hand letter at the clips' landing frames
        workA.SampleAnimation(arms, A_LAND / 30f);
        var landedReturn = StillCopy(ordinary.gameObject, props.transform, "Landed_Return"); landedReturn.SetActive(false);
        workB.SampleAnimation(arms, B_LAND / 30f);
        var landedHold = StillCopy(ordinary.gameObject, props.transform, "Landed_Hold"); landedHold.SetActive(false);
        sb.AppendLine("landed copies: Return " + J(RendBounds(landedReturn).center) + ", Hold " + J(RendBounds(landedHold).center));
        // the hand letter at rest on the pile (Work_A frame 0)
        workA.SampleAnimation(arms, 0f);
        var restB = RendBounds(ordinary.gameObject);
        float step = Mathf.Max(0.006f, restB.size.y);
        sb.AppendLine("hand letter at rest " + J(restB.center) + " size " + J(restB.size) + " eul " + J(ordinary.eulerAngles));

        // the pile under the hand letter (the team's pile is not drawn: its letters move with the flow underneath)
        var pile = Child(props.transform, "Pile"); var rng = new System.Random(20261126); int n = 0;
        for (float y = restB.center.y - step; y > MAT_Y + step * 0.4f; y -= step)
        {
            var c = StillCopy(ordinary.gameObject, pile.transform, "Pile_" + n);
            float yaw = (float)(rng.NextDouble() * 8.0 - 4.0), dx = (float)(rng.NextDouble() * 0.012 - 0.006), dz = (float)(rng.NextDouble() * 0.012 - 0.006);
            c.transform.RotateAround(restB.center, Vector3.up, yaw);
            c.transform.position += new Vector3(dx, y - restB.center.y, dz);
            n++;
        }
        sb.AppendLine("pile: " + n + " letters under the hand letter, step " + step.ToString("F4", Inv));

        // the hand-written envelope: the team's own delivered letter ("Undelivered / No such address"), once as the hand
        // letter's second look (on the pile) and once as a prop that travels into the basket
        var authored = s10.secondDeliveredLetter; var authoredFirst = s10.deliveredLetter;
        if (authored == null || authoredFirst == null || s10.worthSecondDeliveredLetter == null || s10.worthDeliveredLetter == null) return "the team's delivered letters are not set on PostOfficeS10Scene";
        var hw = StillCopy(authored, props.transform, "Letter_HandWritten");
        hw.transform.rotation = Quaternion.Euler(270f, 0f, 0f);     // upright for Bodhi (the team's lies at the basket's 39 deg)
        var hb = RendBounds(hw); hw.transform.position += new Vector3(restB.center.x - hb.center.x, restB.max.y - hb.max.y, restB.center.z - hb.center.z);
        carryP0 = hw.transform.position; carryR0 = hw.transform.rotation;
        var carry = StillCopy(hw, props.transform, "Letter_Carry"); carry.SetActive(false);
        // the same envelope as the next letter on the pile, seen while the hands toss the one before it (the hand letter is away)
        var next = StillCopy(hw, props.transform, "Letter_Next"); next.SetActive(false);
        hw.transform.SetParent(handLetter, true); hw.SetActive(false);
        sb.AppendLine("hand-written letter on the pile " + J(carryP0) + ", box " + J(RendBounds(carry).size));

        // the three other stamps where they stand, and the Return stamp at home for the shots without the arms
        var stamps = Child(props.transform, "Stamps");
        foreach (var name in new[] { "DeliverStamp", "HoldStamp", "CloseStamp", "ReturnStamp" })
        {
            var t = opening.transform.Find(name); if (t == null) { sb.AppendLine("not found S1 Opening/" + name); continue; }
            var c = StillCopy(t.gameObject, stamps.transform, name == "ReturnStamp" ? "Return_Home" : name);
            if (name == "ReturnStamp") c.SetActive(false);
        }

        // ---- per ending: what lies in the fifth basket, Emilia's bag (Worth Delivering), the blue-house letter (Later)
        var worthOnly = Child(props.transform, "WorthOnly"); var laterOnly = Child(props.transform, "LaterOnly");
        var keptW = StillCopy(s10.worthDeliveredLetter, worthOnly.transform, "Kept_First");
        var landW = s10.worthSecondDeliveredLetter.transform;
        WORTH_LAND_P = landW.position; WORTH_LAND_R = landW.rotation;
        // Later (user 2026-11-26 r2): the blue-house letter lies on top of the Later pile in L1 and in L5, without Emilia's
        // note (her note is the one stuck beside the basket's "Later" label). It lies where the team's flow puts its second
        // letter; the first kept letter is under it. The hand-written envelope no longer comes here: the coworker holds it.
        var blueSrc = PathT("S06EmiliaObj/BlueHouseLetter");
        var landL = s10.secondDeliveredLetter.transform;
        if (blueSrc != null)
        {
            var blue = StillCopy(blueSrc.gameObject, laterOnly.transform, "BlueHouse_Top");
            for (int i = blue.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(blue.transform.GetChild(i).gameObject);
            blue.transform.SetPositionAndRotation(landL.position, landL.rotation * Quaternion.Euler(0f, 0f, -5f));
            sb.AppendLine("blue-house letter on top of the Later pile " + J(RendBounds(blue).center) + " eul " + J(blue.transform.eulerAngles));
        }
        else sb.AppendLine("S06EmiliaObj/BlueHouseLetter not found: no blue-house letter on the Later pile");
        StillCopy(s10.deliveredLetter, laterOnly.transform, "Kept_First");
        // the envelope the coworker holds (Anim02Hold puts it in his right hand)
        var held = StillCopy(carry, laterOnly.transform, "Letter_Held"); held.SetActive(true);
        // away from the desk lamp the paper turns grey beside his toon-lit body: this copy carries its own light
        foreach (var hr in held.GetComponentsInChildren<Renderer>(true)) if (hr.sharedMaterial != null) hr.sharedMaterial = HeldMat(hr.sharedMaterial);
        var cwFollow = s10.coworker != null ? s10.coworker.GetComponentInChildren<HumanoidPoseFollow>(true) : null;
        if (cwFollow != null && cwFollow.target != null)
        {
            var hold = laterOnly.AddComponent<Anim02Hold>(); hold.model = cwFollow.target; hold.letter = held.transform; hold.eyePoint = WORK;
            // the face's forward in the head bone's frame, from the model prefab's rest pose
            var asset = PrefabUtility.GetCorrespondingObjectFromSource(cwFollow.target.gameObject); var rest = asset != null ? asset.transform : cwFollow.target.transform;
            var headBone = Deep(rest, "mixamorig:Head");
            if (headBone != null) hold.faceLocal = Quaternion.Inverse(headBone.rotation) * (rest.rotation * Vector3.forward);
            // the open hand: the fingers' local rotations in the rest pose
            hold.fingerRest = RestLocals(cwFollow.target, rest, Anim02Hold.Fingers); hold.thumbRest = RestLocals(cwFollow.target, rest, Anim02Hold.ThumbBones);
            // r3: the left arm hangs relaxed (its rest pose rotations in the model root's frame)
            hold.leftArmRest = RestInRoot(cwFollow.target, rest, Anim02Hold.LeftArm);
            sb.AppendLine("coworker hold: left arm rest " + (hold.leftArmRest != null ? hold.leftArmRest.Length : 0) + " bones");
            sb.AppendLine("coworker hold: rest pose fingers " + (hold.fingerRest != null ? hold.fingerRest.Length : 0) + ", thumb " + (hold.thumbRest != null ? hold.thumbRest.Length : 0));
            // his face: expressions and the three mouth frames while he speaks (CharacterFaceDriver on our model; it also blinks)
            if (cwFollow.target.GetComponent<CharacterFaceDriver>() == null) { cwFollow.target.gameObject.AddComponent<CharacterFaceDriver>(); sb.AppendLine("added CharacterFaceDriver to the coworker's model"); }
            sb.AppendLine("coworker hold: model " + cwFollow.target.name + " scale " + cwFollow.target.transform.lossyScale.y.ToString("F2", Inv) + ", face forward in the head frame " + J(hold.faceLocal) + (headBone == null ? " (head bone not found)" : ""));
        }
        else sb.AppendLine("the coworker has no HumanoidPoseFollow model: he cannot hold the envelope");
        LATER_LAND_P = carryP0 + new Vector3(-0.75f, 0.03f, -0.12f); LATER_LAND_R = carryR0 * Quaternion.Euler(0f, 0f, 10f);     // slid out of the picture, to the coworker's side
        sb.Append(Bag(worthOnly.transform));
        worthOnly.SetActive(false); laterOnly.SetActive(false);

        // what the team's flow moves underneath is not drawn while Anim02 is on
        var stage = root.AddComponent<Anim02Stage>(); stage.searchRoot = opening.transform;
        stage.hide = new[] { s10.deliveredLetter, s10.secondDeliveredLetter, s10.worthDeliveredLetter, s10.worthSecondDeliveredLetter };
        // the small book stack on the desk's right end lies where Emilia's bag is put: not drawn while the bag is on
        var books = Nearest("Book_Stack.005 (2)", new Vector3(-2.89f, 0.86f, 2.91f));
        if (books != null) { stage.whenOn = worthOnly; stage.hideWhenOn = new[] { books }; sb.AppendLine("hidden with the bag: " + books.name + " at " + J(RendBounds(books).center)); }
        else sb.AppendLine("book stack on the desk's right end not found (the bag may overlap it)");

        // sound: one source on the team mixer's SFX group (the game's volume settings reach it)
        var sfxGo = Child(root.transform, "Audio_Sfx"); var src = sfxGo.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0f;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(MIXER)) { var g = o as AudioMixerGroup; if (g != null && g.name == "SFX") src.outputAudioMixerGroup = g; }
        if (src.outputAudioMixerGroup == null) sb.AppendLine("mixer group SFX not found in " + MIXER + " (our sounds play on the master)");

        // text: bars, the time card, the review labels, the fade
        var canvasGo = new GameObject(CANVAS, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); canvasGo.layer = 5;
        var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 4000;
        var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        foreach (var bar in new[] { "Bar_Top", "Bar_Bottom" })
        {
            var bg = new GameObject(bar, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); bg.layer = 5; bg.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)bg.transform; bool top = bar == "Bar_Top";
            rt.anchorMin = new Vector2(0, top ? 0.92f : 0f); rt.anchorMax = new Vector2(1, top ? 1f : 0.08f); rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = bg.GetComponent<Image>(); img.color = Color.black; img.raycastTarget = false;
        }
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT);
        MakeText(canvasGo.transform, "TimeCard", new Vector2(0.25f, 0.09f), new Vector2(0.75f, 0.19f), 66, Color.white, TextAlignmentOptions.Center, font);
        var grey = new Color(0.62f, 0.62f, 0.62f);
        MakeText(canvasGo.transform, "ShotLabel", new Vector2(0.012f, 0.92f), new Vector2(0.45f, 1f), 24, grey, TextAlignmentOptions.MidlineLeft, font);
        MakeText(canvasGo.transform, "Note", new Vector2(0.40f, 0.92f), new Vector2(0.988f, 1f), 22, new Color(0.95f, 0.78f, 0.40f), TextAlignmentOptions.MidlineRight, font);
        {
            var fg = new GameObject("Fade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); fg.layer = 5; fg.transform.SetParent(canvasGo.transform, false);
            var frt = (RectTransform)fg.transform; frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            var fimg = fg.GetComponent<Image>(); fimg.color = new Color(0f, 0f, 0f, 1f); fimg.raycastTarget = false;
        }
        canvasGo.transform.SetParent(root.transform, false);

        EditorSceneManager.MarkSceneDirty(active);
        return sb.ToString();
    }
    static Vector3 WORTH_LAND_P, LATER_LAND_P; static Quaternion WORTH_LAND_R, LATER_LAND_R;

    // Emilia's bag (the team's S06 model and the three letters that lie in it, still copies) on the desk's right end beside
    // the fifth basket: packed, the flap lifted a little by the letters that look out from under it. The team's bag is
    // 0.6 m across with its strap, so ours is a little smaller to lie on the desk's end; the small book stack that lies
    // there is not drawn while the bag is (Anim02Stage.hideWhenOn).
    const float BAG_FRONT_YAW = 10f, BAG_SCALE = 0.8f, BAG_FLAP_LIFT = -9f;     // the flap's hinge turns about its local X; the team opens it to -110
    static readonly float[] BAG_OUT = { 0.080f, 0.092f, 0.145f }, BAG_FAN = { -16f, 14f, 3f }, BAG_SIDE = { -0.075f, 0.085f, 0.0f };   // A, B, C (the lowest)
    static string Bag(Transform parent)
    {
        var src = PathT("S06EmiliaObj/bag"); if (src == null) return "S06EmiliaObj/bag not found: no bag\n";
        // the model lies flat; its local +Y points from the buckle to the flap's hinge
        Vector3 front = -(src.rotation * Vector3.up); front.y = 0f; front.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, front);
        var body = src.GetComponent<Renderer>().bounds;
        var holder = Child(parent, "Bag");
        holder.transform.SetPositionAndRotation(new Vector3(body.center.x, body.min.y, body.center.z), Quaternion.LookRotation(front, Vector3.up));
        var bag = StillCopy(src.gameObject, holder.transform, "Bag_Model");
        var flap = bag.transform.Find("Prop_Emilia_Bag_Flap");
        float top = body.max.y; Vector3 edge = body.center + front * 0.15f;
        if (flap != null)
        {
            var mb = flap.GetComponent<MeshFilter>().sharedMesh.bounds;
            edge = flap.TransformPoint(new Vector3(mb.center.x, mb.min.y, mb.center.z));     // the middle of the flap's free edge
            top = flap.GetComponent<Renderer>().bounds.min.y;
            flap.localRotation = flap.localRotation * Quaternion.Euler(BAG_FLAP_LIFT, 0f, 0f);
        }
        // user 2026-11-26 r2: not the three letters of the story (cinema, hotel, blue house: delivered by now) and no notes
        // of Emilia's: three other envelopes of new designs (tools/ingame/anim02_letters.ps1), each already marked
        // "Undelivered" in the game's red hand
        int k = 0; string[] names = { "A", "B", "C" };
        var like = AssetDatabase.LoadAssetAtPath<Material>("Assets/PostalOfficeART/Textures/new letters/Materials/S10_Delivery_Undelivered.mat");
        var template = PathT("S06EmiliaObj/Q1Letter");
        for (int i = 0; i < names.Length; i++)
        {
            if (template == null || like == null) break;
            var c = StillCopy(template.gameObject, holder.transform, "Bag_Letter_" + names[i]);
            for (int j = c.transform.childCount - 1; j >= 0; j--) UnityEngine.Object.DestroyImmediate(c.transform.GetChild(j).gameObject);
            c.GetComponent<Renderer>().sharedMaterial = LetterMat(names[i], like);
            var mf = c.GetComponent<MeshFilter>(); float half = mf != null ? mf.sharedMesh.bounds.size.y * c.transform.lossyScale.y * 0.5f : 0.086f;
            // under the flap, its front edge BAG_OUT past the flap's; the three fanned
            Vector3 centre = edge + front * (BAG_OUT[i] - half) + side * BAG_SIDE[i];
            centre.y = top + 0.001f + 0.0085f * (names.Length - 1 - i);
            var lb = RendBounds(c);     // the letter with its note
            var own = c.GetComponent<Renderer>(); Vector3 from = own != null ? own.bounds.center : lb.center;
            c.transform.position += centre - from;
            c.transform.RotateAround(centre - front * 0.20f, Vector3.up, BAG_FAN[i]);
            k++;
        }
        var b0 = RendBounds(holder);
        holder.transform.localScale = Vector3.one * BAG_SCALE;
        holder.transform.SetPositionAndRotation(BAG_POS, Quaternion.Euler(0f, BAG_FRONT_YAW, 0f));
        var b1 = RendBounds(holder);
        return "bag: the team's model with its letters is " + J(b0.size) + " as it lies on the cart (body top " + body.max.y.ToString("F3", Inv) + ", flap underside " + top.ToString("F3", Inv) + "); ours x" + BAG_SCALE.ToString("F2", Inv) + " at " + J(b1.center) + " box " + J(b1.size) + ", " + k + " letters\n";
    }

    static readonly Color HELD_GLOW = new Color(0.26f, 0.20f, 0.14f);     // linear: the held envelope's own light

    static Material LetterMat(string id, Material like)
    {
        string path = DIR + "Props/M_A02_Letter_" + id + ".mat";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(DIR + "Props/T_A02_Letter_" + id + ".png");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(like); AssetDatabase.CreateAsset(m, path); }
        m.CopyPropertiesFromMaterial(like);
        if (tex != null) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Quaternion[] RestLocals(Animator model, Transform rest, HumanBodyBones[] bones)
    {
        var q = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            var b = model.GetBoneTransform(bones[i]); var r = b != null ? Deep(rest, b.name) : null;
            if (r == null) return null;
            q[i] = r.localRotation;
        }
        return q;
    }

    static Quaternion[] RestInRoot(Animator model, Transform rest, HumanBodyBones[] bones)
    {
        var q = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            var b = model.GetBoneTransform(bones[i]); var r = b != null ? Deep(rest, b.name) : null;
            if (r == null) return null;
            q[i] = Quaternion.Inverse(rest.rotation) * r.rotation;
        }
        return q;
    }

    static Material HeldMat(Material like)
    {
        string path = DIR + "Props/M_A02_Letter_Held.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(like); AssetDatabase.CreateAsset(m, path); }
        m.CopyPropertiesFromMaterial(like);
        var tex = like.HasProperty("_BaseMap") ? like.GetTexture("_BaseMap") : like.mainTexture;
        if (m.HasProperty("_EmissionColor"))
        {
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.EnableKeyword("_EMISSION");     // (flags None: the keyword was off again after the save)
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", HELD_GLOW);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Nearest(string name, Vector3 at)
    {
        GameObject best = null; float d = 1e9f;
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name != name) continue;
            var r = t.GetComponentInChildren<Renderer>(true); float dd = ((r != null ? r.bounds.center : t.position) - at).sqrMagnitude;
            if (dd < d) { d = dd; best = t.gameObject; }
        }
        return best;
    }

    // ================================================================ timelines
    public static string Timelines()
    {
        if (EditorApplication.isPlaying) return "stop Play first";
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != SCENE || RootGo(ROOT) == null) return "run Scene() first";
        var sb = new StringBuilder();
        foreach (var e in new[] { WORTH, LATER }) sb.Append(Timeline(e));
        return sb.ToString();
    }

    static string Timeline(End e)
    {
        var sb = new StringBuilder(); sb.AppendLine("---- " + e.id + " (" + e.frames + " frames, " + e.Length.ToString("F2", Inv) + " s)");
        var root = RootGo(ROOT); var pd = RootGo(e.Director).GetComponent<PlayableDirector>(); var canvas = root.transform.Find(CANVAS);
        var tl = AssetDatabase.LoadAssetAtPath<TimelineAsset>(e.TL);
        if (tl == null) { tl = ScriptableObject.CreateInstance<TimelineAsset>(); AssetDatabase.CreateAsset(tl, e.TL); }
        foreach (var t in new List<TrackAsset>(tl.GetRootTracks())) tl.DeleteTrack(t);
        tl.editorSettings.frameRate = 30; tl.durationMode = TimelineAsset.DurationMode.FixedLength; tl.fixedDuration = e.frames / 30.0;
        pd.playableAsset = tl; pd.extrapolationMode = DirectorWrapMode.Hold;
        double end = e.frames / 30.0;

        Func<string, string, bool, CaptionTextTrack> textTrack = (name, target, fade) =>
        { var t = tl.CreateTrack<CaptionTextTrack>(null, name); t.fade = fade; pd.SetGenericBinding(t, canvas.Find(target).GetComponent<TMP_Text>()); return t; };
        Action<CaptionTextTrack, double, double, string, bool> addText = (t, a, b, x, fade) =>
        {
            var c = t.CreateClip<CaptionTextClip>(); Span(c, a, b); ((CaptionTextClip)c.asset).text = x; c.displayName = x;
            if (fade) { c.easeInDuration = 0.3; c.easeOutDuration = 0.3; }
            EditorUtility.SetDirty(c.asset);
        };

        // ---- review labels: the shot name (top bar, left) and the stand-in notes (top bar, right)
        var label = textTrack("Shot labels (review only)", "ShotLabel", false);
        var note = textTrack("Stand-in notes (review only)", "Note", false);
        for (int i = 0; i < e.shot.Length; i++)
        {
            addText(label, e.cut[i] / 30.0, e.cut[i + 1] / 30.0, e.name[i], false);
            if (!string.IsNullOrEmpty(e.note[i])) addText(note, e.cut[i] / 30.0, e.cut[i + 1] / 30.0, e.note[i], false);
        }

        // ---- cameras
        var brain = root.transform.Find(CAMERA).GetComponent<CinemachineBrain>();
        var camTrack = tl.CreateTrack<CinemachineTrack>(null, "Cameras: " + e.shot.Length + " shots (Cinemachine)"); pd.SetGenericBinding(camTrack, brain);
        for (int i = 0; i < e.shot.Length; i++)
        {
            var cam = CAMS[e.cam[i]];
            var c = camTrack.CreateClip<CinemachineShot>(); Span(c, e.cut[i] / 30.0, e.cut[i + 1] / 30.0); c.displayName = e.shot[i] + " " + cam.id;
            var shot = (CinemachineShot)c.asset; shot.DisplayName = c.displayName; shot.VirtualCamera.exposedName = "anim02_" + e.id + "_cam_" + e.shot[i];
            pd.SetReferenceValue(shot.VirtualCamera.exposedName, root.transform.Find("Cameras/CM_A02_" + cam.id).GetComponent<CinemachineCamera>()); EditorUtility.SetDirty(shot);
        }

        // ---- stage: camera moves, the hand-written envelope's path, the fade
        var stage = tl.CreateTrack<AnimationTrack>(null, "Stage: camera moves, the envelope's path, the fade (one clip)"); pd.SetGenericBinding(stage, root.GetComponent<Animator>());
        var stageClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(e.Stage);
        if (stageClip == null) { stageClip = new AnimationClip { frameRate = 30 }; AssetDatabase.CreateAsset(stageClip, e.Stage); }
        WriteStage(e, stageClip);
        var sc = stage.CreateClip(stageClip); sc.start = 0; sc.duration = end; sc.displayName = "Stage keys"; ((AnimationPlayableAsset)sc.asset).removeStartOffset = false;

        // ---- Bodhi's arms
        var arms = root.transform.Find("BodhiArms").gameObject;
        var armTrack = tl.CreateTrack<AnimationTrack>(null, "Bodhi's arms (existing clips; stand-ins where a new clip is planned)"); pd.SetGenericBinding(armTrack, arms.GetComponent<Animator>());
        TimelineClip last = null;
        foreach (var s in e.arm)
        {
            var clip = ArmClip(s.clip); if (clip == null) return "missing arm clip " + s.clip;
            var c = armTrack.CreateClip(clip); Span(c, s.a / 30.0, s.b / 30.0); c.timeScale = s.speed; c.clipIn = s.f0 / 30.0;
            c.displayName = s.clip + (s.speed < 0.01f ? " held at f" : " from f") + s.f0.ToString("0.#", Inv);
            var ap = (AnimationPlayableAsset)c.asset; ap.removeStartOffset = false; ap.loop = s.loop ? AnimationPlayableAsset.LoopMode.On : AnimationPlayableAsset.LoopMode.Off;
            if (s.blend > 0 && last != null) { c.blendInDuration = s.blend / 30.0; last.blendOutDuration = s.blend / 30.0; }
            last = c;
        }
        Func<string, GameObject, int[], ActivationTrack.PostPlaybackState, int> onTrack = (name, go, spans, post) =>
        {
            if (go == null) { sb.AppendLine("not found for an activation track: " + name); return 0; }
            var tr = tl.CreateTrack<ActivationTrack>(null, name); pd.SetGenericBinding(tr, go); tr.postPlaybackState = post;
            for (int i = 0; i + 1 < spans.Length; i += 2) { var c = tr.CreateDefaultClip(); Span(c, spans[i] / 30.0, spans[i + 1] / 30.0); c.displayName = "on"; }
            return spans.Length / 2;
        };
        var off = ActivationTrack.PostPlaybackState.Inactive;
        onTrack("Bodhi's arms on (off in the shots without the desk)", arms, e.armsOn, off);
        // the Return stamp at home while the arms (and the stamp in the hand) are away
        var home = new List<int>(); int at = 0;
        for (int i = 0; i + 1 < e.armsOn.Length; i += 2) { if (e.armsOn[i] > at) { home.Add(at); home.Add(e.armsOn[i]); } at = e.armsOn[i + 1]; }
        if (at < e.frames) { home.Add(at); home.Add(e.frames); }
        onTrack("The Return stamp at home (while the arms are off)", root.transform.Find("Props/Stamps/Return_Home").gameObject, home.ToArray(), off);
        var handLetter = Deep(arms.transform, "HandLetter");
        onTrack("Hand letter: an ordinary letter", handLetter.Find("Letter_Ordinary").gameObject, e.ordinary, ActivationTrack.PostPlaybackState.Active);
        onTrack("Hand letter: the hand-written envelope (on the pile)", handLetter.Find("Letter_HandWritten").gameObject, e.handWritten, off);
        onTrack("The hand-written envelope is the next letter on the pile (while the one before it is tossed)", root.transform.Find("Props/Letter_Next").gameObject, new[] { 90 + A_GRAB + 4, 180 }, off);
        onTrack("The hand-written envelope on its way and in the fifth basket", root.transform.Find("Props/Letter_Carry").gameObject, e.carryOn, off);
        onTrack("The letter that landed in Return stays", root.transform.Find("Props/Landed_Return").gameObject, e.landedReturn, off);
        onTrack("The letter that landed in Hold stays", root.transform.Find("Props/Landed_Hold").gameObject, e.landedHold, off);
        onTrack(e.worth ? "Worth Delivering only: the kept letter in the basket, Emilia's bag" : "Later only: the blue-house letter and the kept letter on the pile",
            root.transform.Find("Props/" + (e.worth ? "WorthOnly" : "LaterOnly")).gameObject, new[] { 0, e.frames }, off);

        if (!e.worth) sb.Append(CoworkerTracks(e, tl, pd, root, onTrack));

        // ---- the time card (the team's entry card text, in ours while the picture fades in)
        var card = textTrack("Time card (fade 0.3 s)", "TimeCard", true);
        addText(card, 0.2, 2.6, TIME_CARD, true);

        // ---- sound: the hands' own stamp and paper sounds (the team's files); the room, the tick and the voices are the team's flow
        var audio = tl.CreateTrack<AudioTrack>(null, "Sound: stamp and paper (the team's files, at the hand clips' frames)");
        pd.SetGenericBinding(audio, root.transform.Find("Audio_Sfx").GetComponent<AudioSource>());
        var second = tl.CreateTrack<AudioTrack>(null, "Sound: stamp and paper (overlaps)");
        pd.SetGenericBinding(second, root.transform.Find("Audio_Sfx").GetComponent<AudioSource>());
        double free = -1; int placed = 0;
        var order = new List<Sfx>(e.sfx); order.Sort((x, y) => x.f.CompareTo(y.f));
        foreach (var x in order)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SOUND + x.clip + ".wav"); if (clip == null) { sb.AppendLine("sound not found " + x.clip); continue; }
            double a = x.f / 30.0; if (a >= end - 0.05) continue;
            var tr = a >= free ? audio : second;
            var c = tr.CreateClip(clip); c.start = a; c.duration = Math.Min(clip.length, end + 0.5 - a); c.displayName = x.clip;
            { var so = new SerializedObject(c.asset); so.FindProperty("m_ClipProperties.volume").floatValue = Mathf.Clamp01(x.vol); so.ApplyModifiedPropertiesWithoutUndo(); }
            if (tr == audio) free = c.end;
            placed++;
        }
        sb.AppendLine("sounds placed " + placed + ", clips held past the end " + Anim01GameBuild.HoldPastEnd(tl, end));
        EditorUtility.SetDirty(tl); EditorUtility.SetDirty(pd);
        foreach (var t in tl.GetRootTracks()) { int n = 0; foreach (var c in t.GetClips()) n++; sb.AppendLine("  [" + t.GetType().Name + "] " + t.name + ": " + n); }
        return sb.ToString();
    }

    // Later: the envelope shows in the coworker's hand once he stands there (he arrives at 7.7 s, behind the L3 picture),
    // and his face: he reads it, asks with his eyes still on it, looks up at Bodhi on the question's last word
    const int HELD_FROM = 232; const float ASK_FROM = 8.0f, ASK_TO = 10.9f, LOOK_UP = 10.1f;
    static CharacterFaceExpression Face(string name, bool holdBlink, params object[] w)
    {
        string path = DIR + "FE_A02_" + name + ".asset";
        var fe = AssetDatabase.LoadAssetAtPath<CharacterFaceExpression>(path);
        if (fe == null) { fe = ScriptableObject.CreateInstance<CharacterFaceExpression>(); AssetDatabase.CreateAsset(fe, path); }
        fe.displayName = name; fe.holdBlink = holdBlink; fe.smileEyes = false;
        fe.weights = new CharacterFaceExpression.Weight[w.Length / 2];
        for (int i = 0; i < fe.weights.Length; i++) fe.weights[i] = new CharacterFaceExpression.Weight { name = (string)w[i * 2], value = Convert.ToSingle(w[i * 2 + 1], Inv) };
        EditorUtility.SetDirty(fe); return fe;
    }
    static string CoworkerTracks(End e, TimelineAsset tl, PlayableDirector pd, GameObject root, Func<string, GameObject, int[], ActivationTrack.PostPlaybackState, int> onTrack)
    {
        var hold = root.transform.Find("Props/LaterOnly").GetComponent<Anim02Hold>();
        if (hold == null || hold.model == null) return "no coworker hold: no face track\n";
        onTrack("The hand-written envelope in the coworker's hand", root.transform.Find("Props/LaterOnly/Letter_Held").gameObject, new[] { HELD_FROM, e.frames }, ActivationTrack.PostPlaybackState.Inactive);
        var driver = hold.model.GetComponent<CharacterFaceDriver>(); if (driver == null) return "the coworker's model has no CharacterFaceDriver\n";
        var read = Face("Reading", false, "eyeLookDownLeft", 0.75f, "eyeLookDownRight", 0.75f, "browInnerUp", 0.15f, "mouthSmileLeft", 0.12f, "mouthSmileRight", 0.12f);
        var ask = Face("Ask", false, "mouthSmileLeft", 0.45f, "mouthSmileRight", 0.45f, "browInnerUp", 0.35f, "browOuterUpLeft", 0.3f, "browOuterUpRight", 0.3f, "cheekSquintLeft", 0.2f, "cheekSquintRight", 0.2f);
        var ft = tl.CreateTrack<CharacterFaceTrack>(null, "Coworker's face: reads, asks (mouth frames), looks up with a small smile"); pd.SetGenericBinding(ft, driver);
        Action<double, double, CharacterFaceExpression, float, bool, string> face = (a, b, x, amount, talk, name) =>
        {
            var c = ft.CreateClip<CharacterFaceClip>(); Span(c, a, b); c.displayName = name;
            var fc = (CharacterFaceClip)c.asset; fc.expression = x; fc.intensity = amount; fc.talking = talk; EditorUtility.SetDirty(fc);
        };
        face(HELD_FROM / 30.0, ASK_FROM, read, 1f, false, "reads");
        face(ASK_FROM, LOOK_UP, read, 1f, true, "asks, eyes on the envelope");
        face(LOOK_UP, ASK_TO, ask, 1f, true, "asks, looks up");
        face(ASK_TO, e.frames / 30.0, ask, 0.75f, false, "listens");
        return "coworker: face track on " + driver.name + ", envelope in his hand from " + (HELD_FROM / 30f).ToString("F2", Inv) + " s\n";
    }

    static void WriteStage(End e, AnimationClip clip)
    {
        var w = new Writer(e.frames);
        carryP1 = e.worth ? WORTH_LAND_P : LATER_LAND_P; carryR1 = e.worth ? WORTH_LAND_R : LATER_LAND_R;
        foreach (int cam0 in e.cam)
        {
            int cam = cam0; string path = "Cameras/CM_A02_" + CAMS[cam].id;
            w.Pos(path, t => { Vector3 p; Quaternion q; CamAt(e, cam, t, out p, out q); return p; });
            w.Rot(path, t => { Vector3 p; Quaternion q; CamAt(e, cam, t, out p, out q); return q; });
        }
        w.Pos("Props/Letter_Carry", t => { Vector3 p; Quaternion q; CarryAt(e, t, out p, out q); return p; });
        w.Rot("Props/Letter_Carry", t => { Vector3 p; Quaternion q; CarryAt(e, t, out p, out q); return q; });
        w.Float(CANVAS + "/Fade", typeof(Image), "m_Color.a", t => FadeAt(e, t));
        if (!e.worth)
        {   // Anim02Hold: the arm comes up as he arrives (behind the L3 picture) and goes down during the clock shot (L8)
            float down0 = T(e, 7) + 1.4f, down1 = T(e, 7) + 2.6f;
            w.Float("Props/LaterOnly", typeof(Anim02Hold), "raise", t => Smooth(7.0f, 7.6f, t) * (1f - Smooth(down0, down1, t)));
            w.Float("Props/LaterOnly", typeof(Anim02Hold), "grip", t => Smooth(7.0f, 7.5f, t));
            w.Float("Props/LaterOnly", typeof(Anim02Hold), "idle", t => Smooth(7.0f, 7.6f, t) * (1f - Smooth(down0, down1, t)));
            w.Float("Props/LaterOnly", typeof(Anim02Hold), "head", t => Smooth(7.2f, 7.8f, t));
            w.Float("Props/LaterOnly", typeof(Anim02Hold), "look", t => Smooth(LOOK_UP, LOOK_UP + 0.9f, t));
        }
        w.Into(clip);
    }

    // ================================================================ the flow
    /// <summary>Puts Anim02Bridge on "InGameFlow" (beside the Chapter 1 bridge) and fills its references.</summary>
    public static string Flow()
    {
        var sb = new StringBuilder();
        var go = RootGo(FLOW); if (go == null) { go = new GameObject(FLOW); sb.AppendLine("made " + FLOW); }
        var bridge = go.GetComponent<Anim02Bridge>(); if (bridge == null) bridge = go.AddComponent<Anim02Bridge>();
        var root = RootGo(ROOT);
        bridge.ending = UnityEngine.Object.FindFirstObjectByType<PostOfficeS10Controller>(FindObjectsInactive.Include);
        bridge.root = root; bridge.viewCamera = root.transform.Find(CAMERA).GetComponent<Camera>(); bridge.text = root.transform.Find(CANVAS).GetComponent<Canvas>();
        bridge.reviewOnly = new[] { root.transform.Find(CANVAS + "/ShotLabel").gameObject, root.transform.Find(CANVAS + "/Note").gameObject };
        bridge.fadeSeconds = FADE_OUT;
        foreach (var e in new[] { WORTH, LATER })
        {
            var x = e.worth ? bridge.worth : bridge.later;
            x.director = RootGo(e.Director).GetComponent<PlayableDirector>();
            x.teamEntryFade = e.teamFade; x.teamEntryHold = e.teamHold; x.teamEntryReturn = e.teamReturn; x.teamSortingSeconds = e.teamSorting; x.dialogueAt = e.dialogueAt;
        }
        EditorUtility.SetDirty(bridge);
        sb.AppendLine("bridge on " + go.name + ": team controller " + (bridge.ending != null ? bridge.ending.name : "MISSING") + ", Worth " + bridge.worth.director.duration.ToString("F2", Inv) + " s, Later " + bridge.later.director.duration.ToString("F2", Inv) + " s");
        return sb.ToString();
    }

    /// <summary>Edit mode: scene objects, both Timelines and the bridge again from the numbers; saves the scene.</summary>
    public static string Rebuild()
    {
        string a = Scene(); if (RootGo(ROOT) == null) return a;
        var s10b = RootGo("S10Basket"); var rimT = s10b != null ? s10b.transform.Find("S10_FifthBasket/Basket_Rim") : null;
        a += Anim02HandClip.Build(RootGo(ROOT).transform.Find("BodhiArms").gameObject, carryP0, carryR0, WORTH_LAND_P, WORTH_LAND_R, rimT);
        string b = Timelines(); string c = Flow();
        var root = RootGo(ROOT); root.SetActive(false);     // saved switched off, as V01's, Anim01's and V02's roots are
        AssetDatabase.SaveAssets();
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        return a + b + c + "saved " + saved + " " + scene.path;
    }

    public static string Reload()
    {
        if (EditorApplication.isPlaying) return "stop Play first";
        var s = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        return "reopened " + s.path + ", dirty " + s.isDirty;
    }

    // ================================================================ pictures in Edit mode
    /// <summary>The S10 state the team's flow sets at run time, roughly, for the Edit-mode pictures (never saved).</summary>
    static string PreviewState(End e)
    {
        var s = UnityEngine.Object.FindFirstObjectByType<PostOfficeS10Scene>(FindObjectsInactive.Include);
        bool worth = e.worth;
        s.laterEndingNote.SetActive(!worth); s.laterEndingLetters.SetActive(!worth); s.worthEndingNote.SetActive(worth); s.worthEndingLetters.SetActive(worth);
        s.fifthBasket.SetActive(true);
        foreach (var p in s.hiddenDeskProps) if (p != null) p.SetActive(false);
        foreach (var name in new[] { "S06EmiliaObj", "Character_BusinessMan_Suit_01" }) { var g = RootGo(name); if (g != null) g.SetActive(false); }
        var crane = PathT("S1 Opening/Paper Crane Table"); if (crane != null) crane.gameObject.SetActive(true);
        if (s.coworker == null) return "no coworker";
        s.coworker.SetActive(!worth);
        if (worth || s.coworkerApproach == null) return "";
        // the listening pose, then the place he stands (the clip may key the root)
        var cw = UnityEngine.Object.FindFirstObjectByType<PostOfficeS10Coworker>(FindObjectsInactive.Include);
        if (cw != null && cw.listening != null) cw.listening.SampleAnimation(s.coworker, 0f);
        s.coworker.transform.SetPositionAndRotation(s.coworkerApproach.position, s.coworkerApproach.rotation);
        var follow = s.coworker.GetComponentInChildren<HumanoidPoseFollow>(true);
        string log = "coworker at " + J(s.coworker.transform.position);
        if (follow != null && follow.source != null && follow.target != null && follow.source.avatar != null && follow.target.avatar != null)
        {
            // as HumanoidPoseFollow does every frame in Play (its own copy, with the hips put back on the floor)
            var bind = typeof(HumanoidPoseFollow).GetMethod("BindHipsHeight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            float hs = bind != null ? (float)bind.Invoke(null, new object[] { follow.source }) : 0f, ht = bind != null ? (float)bind.Invoke(null, new object[] { follow.target }) : 0f;
            var h1 = new HumanPoseHandler(follow.source.avatar, follow.source.transform); var h2 = new HumanPoseHandler(follow.target.avatar, follow.target.transform);
            var pose = new HumanPose();
            HumanoidPoseFollow.Copy(h1, h2, follow.source, follow.target, ref pose, hs > 0.01f && ht > 0.01f ? ht / hs : 0f);
            h1.Dispose(); h2.Dispose();
            var head = follow.target.GetBoneTransform(HumanBodyBones.Head);
            log += ", our model at " + J(follow.target.transform.position) + ", head " + (head != null ? J(head.position) : "?");
        }
        return log;
    }

    struct Pic { public double t; public bool custom; public Vector3 pos, aim; public float vfov; }
    static Vector3 V3(string s) { var p = s.Split(','); return new Vector3(float.Parse(p[0].Trim(), Inv), float.Parse(p[1].Trim(), Inv), float.Parse(p[2].Trim(), Inv)); }

    /// <summary>Contact sheet through the shot cameras. times: "1.0,2.5,..." (seconds of that ending's Timeline). The bars
    /// and the fade are drawn into each cell; the texts are not (the log lists the shot of each cell). Written to
    /// outPath (a full path). Ends with Reload().</summary>
    public static string Sheet(string ending, string times, string outPath, int cols = 4, int cellW = 640)
    {
        var list = new List<Pic>();
        foreach (var s in times.Split(',')) if (s.Trim().Length > 0) list.Add(new Pic { t = double.Parse(s.Trim(), Inv) });
        return Render(Get(ending), list, outPath, cols, cellW);
    }

    /// <summary>Camera trials: spec = "t; px,py,pz; ax,ay,az; vfov | ..." (a cell with only t uses the shot's camera).</summary>
    public static string Probe(string ending, string spec, string outPath, int cols = 3, int cellW = 640)
    {
        var list = new List<Pic>();
        foreach (var item in spec.Split('|'))
        {
            var p = item.Split(';'); if (p[0].Trim().Length == 0) continue;
            var pic = new Pic { t = double.Parse(p[0].Trim(), Inv) };
            if (p.Length >= 4) { pic.custom = true; pic.pos = V3(p[1]); pic.aim = V3(p[2]); pic.vfov = float.Parse(p[3].Trim(), Inv); }
            list.Add(pic);
        }
        return Render(Get(ending), list, outPath, cols, cellW);
    }

    static string Render(End e, List<Pic> ts, string outPath, int cols, int cellW)
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != SCENE) return "open " + SCENE + " first";
        if (scene.isDirty) return "the scene has unsaved changes";
        var root = RootGo(ROOT); if (root == null) return "no " + ROOT + " in the scene: Rebuild() first";
        string state = PreviewState(e);
        root.SetActive(true);
        var stage = root.GetComponent<Anim02Stage>(); stage.Apply();
        var canvas = root.transform.Find(CANVAS).GetComponent<Canvas>(); canvas.enabled = false;
        var fade = root.transform.Find(CANVAS + "/Fade").GetComponent<Image>();
        var pd = RootGo(e.Director).GetComponent<PlayableDirector>(); pd.RebuildGraph();
        var skins = UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var s in skins) s.forceMatrixRecalculationPerRender = true;
        var mainCam = Camera.main;
        var go = new GameObject("_tmpAnim02Cam") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); cam.CopyFrom(mainCam); cam.enabled = false;
        var uacd = mainCam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (uacd != null) { var d = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); d.renderPostProcessing = uacd.renderPostProcessing; d.antialiasing = uacd.antialiasing; d.antialiasingQuality = uacd.antialiasingQuality; d.renderShadows = uacd.renderShadows; }
        int rows = (ts.Count + cols - 1) / cols, cellH = cellW * 9 / 16, bar = Mathf.RoundToInt(cellH * 0.08f);
        var rt = new RenderTexture(cellW, cellH, 24); rt.antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
        var cell = new Texture2D(cellW, cellH, TextureFormat.RGB24, false);
        var sheet = new Texture2D(cellW * cols, cellH * rows, TextureFormat.RGB24, false);
        var fill = new Color[sheet.width * sheet.height]; for (int i = 0; i < fill.Length; i++) fill[i] = Color.black; sheet.SetPixels(fill);
        var log = new StringBuilder(); if (state.Length > 0) log.AppendLine(state);
        for (int n = 0; n < ts.Count; n++)
        {
            double t = ts[n].t; pd.time = t; pd.Evaluate(); stage.Apply();
            if (!e.worth) { PreviewState(e); var hold = root.transform.Find("Props/LaterOnly").GetComponent<Anim02Hold>(); if (hold != null) hold.Apply(); }
            int shot = ShotAt(e, t); var def = CAMS[e.cam[shot]]; var cm = root.transform.Find("Cameras/CM_A02_" + def.id);
            if (ts[n].custom)
            {
                cam.transform.SetPositionAndRotation(ts[n].pos, Quaternion.LookRotation(ts[n].aim - ts[n].pos, Vector3.up)); cam.fieldOfView = ts[n].vfov; cam.nearClipPlane = 0.02f;
            }
            else { cam.transform.SetPositionAndRotation(cm.position, cm.rotation); cam.fieldOfView = def.vfov; cam.nearClipPlane = def.near; }
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            RenderTexture.active = rt; cell.ReadPixels(new Rect(0, 0, cellW, cellH), 0, 0); RenderTexture.active = null;
            var px = cell.GetPixels(); float keep = Mathf.Pow(1f - Mathf.Clamp01(fade.color.a), 1f / 2.2f);
            for (int y = 0; y < cellH; y++)
            {
                bool inBar = y < bar || y >= cellH - bar;
                for (int x = 0; x < cellW; x++) { int i = y * cellW + x; px[i] = inBar ? Color.black : px[i] * keep; }
            }
            sheet.SetPixels((n % cols) * cellW, (rows - 1 - n / cols) * cellH, cellW, cellH, px);
            log.AppendLine(t.ToString("F2", Inv) + " s  " + (ts[n].custom ? "trial camera " + J(ts[n].pos) + " -> " + J(ts[n].aim) + " vfov " + ts[n].vfov.ToString("F1", Inv) + " eul " + J(cam.transform.eulerAngles) : e.name[shot]) + (fade.color.a > 0.01f ? "  (fade " + fade.color.a.ToString("F2", Inv) + ")" : ""));
        }
        for (int x = 0; x < sheet.width; x++) for (int r = 1; r < rows; r++) sheet.SetPixel(x, r * cellH, Color.white);
        for (int y = 0; y < sheet.height; y++) for (int c = 1; c < cols; c++) sheet.SetPixel(c * cellW, y, Color.white);
        sheet.Apply();
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outPath));
        File.WriteAllBytes(outPath, sheet.EncodeToPNG());
        foreach (var s in skins) if (s != null) s.forceMatrixRecalculationPerRender = false;
        stage.Restore(); canvas.enabled = true;
        rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(cell); UnityEngine.Object.DestroyImmediate(sheet); UnityEngine.Object.DestroyImmediate(go);
        Reload();
        return "wrote " + outPath + "\n" + log;
    }
}
