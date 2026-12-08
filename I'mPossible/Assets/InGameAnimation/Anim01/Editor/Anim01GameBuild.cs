// Anim01 "The Day Disappears", r2 in the game project (docs/shots/anim01.md §14; user 2026-11-13 14:50 and 15:05):
// 40 s, shot in Assets/Scenes/PostOffice_animate3.unity (a copy of the team's PostOffice_animate2, which stays as it
// is) with the real props. Same camera grammar as the CharacterTest blockout r1 (Assets/01_Scenes/Anim01 there), plus
// a window shot where the light through the windows moves and darkens (25.0-31.0 s). Bodhi's arms are the hands chat's
// PF_Bodhi_FPArms_Anim01 (no team code) with the team's real stamp and letter meshes swapped in on this scene's
// instance only; the cup/cheers hands are not used (user). People: the scene's Synty characters, bodies only.
// r3 (user's review of r2, 11-13 20:00, docs/shots/anim01.md §15-§16): fewer repeated stamping shots; new shots of the
// desk clock, the sorting wall, a coworker with the Service_Cart (empty in, full out) and the desk lamp coming on;
// mail of several colours lying all over the desk that thins out to a clean desk; a tall dense pile that drops in
// jumps while the light races; letters tossed into the Hold tray too (Work_B); the W light at one speed; the tossed
// letter stays in the tray; nothing draws over the bars; the user's new paper crane.
// r4 (11-14, board H->V-14 and H->V-15, docs/sync/anim01_sip_handoff.md): shot 01 opens with the hand picking the stamp
// up (PickStamp, where Enter was); shot 02 is the hands chat's coffee sip (Sip): the cup follows the hand's own path
// (BodhiFPSetup.SipCupPos / SipCupYaw, every frame) and is out of the picture 0.8 s, so shot 02 is 13 frames longer
// (3.0-5.0333 s) and everything after it is 13 frames later: 40.433 s, 1213 frames. A tossed letter lands at Work_A
// f62 / Work_B f61 (were 61 / 59).
// r7 (user 11-15, docs/shots/anim01.md §23): shot 11 is seen through V02 01's first camera, so the cut into V02 shows one
// picture (camera, hands, cup, crane, the letters in the trays); in the fast shots T and 09 the cup and the paper crane jump
// on the time-lapse frames as the side stamps do (the crane falls over on its side, stands up again and ends on the cup's
// lid, where V02 finds it); the crane is the user's model made low poly (SM_PaperCrane_v3: 120 flat faces, one colour).
// r8 (user 11-15 14:58): every strike leaves a stamp mark on the letter (DELIVERABLE green, HOLD amber, RETURN deep red,
// UNDELIVERABLE bright red; drawn on Higgsfield after the team's stamped letter cards), see MARK.
// Everything this file adds lives under the scene root "Anim01" and in Assets/InGameAnimation/Anim01/.
// Run through UnityMCP execute_code (all in Edit mode; Play mode would start the team's game flow):
//   Anim01GameBuild.Rebuild()                 scene objects and the Timeline from the numbers in this file, saves animate3
//   Anim01GameBuild.Sheet(times, out, ...)    contact sheet through the shot cameras (or a given view)
//   Anim01GameBuild.Movie(dir, from, count)   frames to dir/f_00000.jpg (then tools/shots/frames_to_mp4.py)
//   Anim01GameBuild.Check()                   docs/checks/ingame/anim01_r3_unity.json
//   Anim01GameBuild.Reload()                  reopens animate3 from disk (drops what the sampling changed)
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

public static class Anim01GameBuild
{
    public const string DIR = "Assets/InGameAnimation/Anim01/";
    public const string SCENE = "Assets/Scenes/PostOffice_animate3.unity";
    const string SRC_SCENE = "Assets/Scenes/PostOffice_animate2.unity";
    public const string TL = DIR + "TL_Anim01.playable";
    const string STAGE_CLIP = DIR + "A_Stage_Anim01.anim";
    public const string ROOT = "Anim01", DIRECTOR = "Timeline_Anim01", CANVAS = "Anim01_Text";
    const string BODHI = "Assets/InGameAnimation/Characters/Bodhi/";
    const string ARMS = BODHI + "Prefabs/PF_Bodhi_FPArms_Anim01.prefab", ARMS_GAME = BODHI + "Prefabs/PF_Bodhi_FPArms.prefab";
    const string FONT = "Assets/Fonts/AlegreyaSans-Bold SDF.asset";
    public const string WALK = "Assets/_Anim01_Local/A_Walk_F_Masc.fbx";   // Synty humanoid walk, a local copy outside our git
    public const string PEOPLE = "Assets/Resources/Polygons/PolygonCity/Prefabs/Characters/";
    public const int FRAMES = 1213;                   // r4: 13 frames more in shot 02 (r3: 1200)
    public const float END = FRAMES / 30f;            // 40.4333 s
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ---------------------------------------------------------------- shots (frames at 30 fps), r3
    public static readonly int[] CUT_F = { 0, 90, 151, 229, 265, 313, 343, 427, 445, 463, 481, 541, 589, 703, 775, 859, 1027, 1075, 1213 };
    public static readonly string[] SHOT = { "01", "02", "C1", "03", "04", "05", "E", "07a", "07b", "07d", "08", "K", "T", "09", "C2", "W", "L", "11" };
    static readonly int[] SHOT_CAM = { 0, 1, 10, 2, 3, 4, 11, 5, 6, 7, 0, 12, 13, 8, 14, 9, 15, 16 };   // r7: 11 on POV_Evening (was POV_Work)
    static readonly string[] SHOT_NAME = { "01  POV, the work", "02  The cup", "C1  The empty cart", "03  Low side", "04  Top down", "05  In the tray", "E  The sorting wall",
        "07a  Fist", "07b  The trays", "07d  Impact", "08  POV, noon", "K  The clock", "T  The pile", "09  Still life", "C2  The full cart", "W  The window light", "L  The lamp", "11  POV, evening" };
    // where the shots start, in seconds (the time of day, the desk and the captions hang on these). Whole frames over 30,
    // so that they equal the curve samples' k / 30f (TimesOffFrames). r4: each 13 frames later than r3's 4.6, 7.2, 8.4,
    // 8.8, 10.0, 11.0, 13.8, 14.4, 15.0, 15.6, 17.6, 19.2, 23.0, 25.4, 28.2, 33.8, 34.4, 35.4: now 5.033, 7.633, 8.833,
    // 9.233, 10.433, 11.433, 14.233, 14.833, 15.433, 16.033, 18.033, 19.633, 23.433, 25.833, 28.633, 34.233, 34.833, 35.833
    const float T_C1 = 151 / 30f, T_03 = 229 / 30f, T_04 = 265 / 30f, T_04THUD = 277 / 30f, T_05 = 313 / 30f, T_E = 343 / 30f, T_07 = 427 / 30f, T_07b = 445 / 30f, T_07d = 463 / 30f, T_08 = 481 / 30f,
        T_K = 541 / 30f, T_T = 589 / 30f, T_09 = 703 / 30f, T_C2 = 775 / 30f, T_W = 859 / 30f, T_L = 1027 / 30f, T_LAMP = 1045 / 30f, T_11 = 1075 / 30f;
    /// <summary>How many of the shot times are not exactly a curve sample's k / 30f (0 = none).</summary>
    public static int TimesOffFrames()
    {
        int bad = 0;
        foreach (float t in new[] { T_C1, T_03, T_04, T_04THUD, T_05, T_E, T_07, T_07b, T_07d, T_08, T_K, T_T, T_09, T_C2, T_W, T_L, T_LAMP, T_11, END })
            if (!Same(Mathf.RoundToInt(t * 30f) / 30f, t)) bad++;
        return bad;
    }
    // through float parameters, as the curve writer hands f(k / 30f) its time: Mono keeps a float expression wider than 32 bits until then
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static bool Same(float a, float b) { return a == b; }

    // ---------------------------------------------------------------- cameras (game metres; r1 numbers, then looked at in the real room)
    struct Cam { public string id; public Vector3 pos, aim, up; public float vfov, near; }
    static float Vfov(float mm) { return 2f * Mathf.Atan(12f / mm) * Mathf.Rad2Deg; }
    static Cam C(string id, float px, float py, float pz, float ax, float ay, float az, float vfov, bool vertical = false, float near = 0.02f)
    { return new Cam { id = id, pos = new Vector3(px, py, pz), aim = new Vector3(ax, ay, az), vfov = vfov, up = vertical ? new Vector3(0, 0, -1) : Vector3.up, near = near }; }
    // the game's seated work camera: the last frame of V01 and the first of V02 (docs/24, BodhiAutoStamp)
    static readonly Vector3 WORK = new Vector3(-1.42f, 1.5141f, 3.185f), WORK_AIM = new Vector3(-1.42f, 0.68f, 2.633f);
    static readonly Cam[] CAMS = {
        C("POV_Work", WORK.x, WORK.y, WORK.z, WORK_AIM.x, WORK_AIM.y, WORK_AIM.z, 60f),
        C("02_CupInsert", -2.78f, 0.92f, 3.44f, -1.93f, 0.905f, 2.99f, Vfov(85)),
        // 03, 07d, 09 (r3, user 11-13 20:00 "raise the angle so the stacked letters' gaps do not show"): the lens went up
        // (03 by 10 cm, 07d and 09 by 15-16 cm) and looks down on the pile's top instead of along its side; the pile itself
        // is Anim01's dense one now. 03 could not go higher: at 1.03 the raised stamp sat between the lens and the pile.
        C("03_SideLow", -2.10f, 0.95f, 3.33f, -1.26f, 0.93f, 2.90f, Vfov(35)),
        C("04_TopMacro", -1.382f, 1.75f, 3.065f, -1.382f, 0.868f, 3.065f, Vfov(100), true),
        // 05: inside the Return tray, the lens 5 mm under where the letter lands (the tray's top paper is off in 05 to make room)
        // (11-13 18:31: tilted 20 deg toward Bodhi's side: straight up showed only the real ceiling and its lamp until the
        // letter covered the lens; now the top of the back wall shows and the letter comes in sooner. His head stays 36 deg
        // off the axis, out of frame. Side views of the tray are blocked by the box walls. r3: near plane 3 -> 2 mm, so the
        // bars' plane (2 % behind it) stays in front of the letter, whose near corner comes to 3.1 mm.)
        C("05_BasketUp", -1.586f, 0.940f, 2.357f, -1.586f, 1.880f, 2.699f, Vfov(24), true, 0.002f),
        C("07a_Fist", -2.10f, 1.00f, 3.36f, -1.45f, 1.03f, 3.08f, Vfov(85)),
        // 07b (r3): moved between the Return and the Hold tray so a letter landing in either shows (was over Return only)
        C("07b_BasketTop", -1.26f, 2.45f, 2.30f, -1.26f, 0.92f, 2.36f, Vfov(35), true),
        C("07d_ImpactLow", -1.80f, 0.99f, 3.17f, -1.382f, 0.875f, 3.065f, Vfov(35)),
        C("09_StillLife", -2.45f, 1.06f, 3.25f, -1.51f, 0.875f, 2.908f, Vfov(50)),
        // W (11-13 18:28): beside the coworkers' desks, the windows on the left of the frame and the shafts crossing the
        // room to the far shelves; Bodhi's desk is behind the camera (chosen from 8 candidates, docs/shots/anim01.md §14)
        C("W_WindowLight", 0.20f, 1.60f, 2.60f, 2.60f, 0.80f, -3.60f, Vfov(31)),
        // ---- r3 (user 11-13 20:00): the cart, the sorting wall, the clock, the tall pile, the lamp
        // C1: low, in front of Bodhi's desk, looking into the room; the empty cart rolls through the frame from left to
        // right (the pusher from the hips down)
        C("C1_CartIn", -0.20f, 0.45f, 1.85f, -0.20f, 0.52f, -1.00f, Vfov(24)),
        // E: a dolly along the wall of pigeonholes (Sorting_Bay_01-08), 2 m in the shot, the stamping heard from behind
        C("E_SortingWall", 3.40f, 1.50f, -2.40f, -1.00f, 1.40f, -4.67f, 40f),
        C("K_Clock", -0.62f, 1.12f, 3.50f, -0.185f, 1.03f, 2.935f, Vfov(85)),
        // T: behind the right end of the desk, wide, toward the windows; the tall pile on the right of the frame, Bodhi's
        // hands at the left edge, the windows and their shafts behind. The frame's left edge runs between his right elbow
        // and shoulder and its top edge under where his head would be (11-13 21:10: at lens height 1.05 looking level, one
        // head point was in the top left corner; now 1.15 and 7.8 deg down)
        C("T_Pile", -2.80f, 1.15f, 3.45f, -1.407f, 0.879f, 2.041f, Vfov(28)),
        // C2 (11-13 21:10, chosen from 3 views): low, in front of Bodhi's desk and to the side of the cart's path; the two
        // loaded trays in the middle, the pusher beside them from the chest down, then his back as he walks to the door
        C("C2_CartOut", -0.80f, 0.78f, 1.70f, -3.60f, 0.90f, -2.20f, 40f),
        C("L_Lamp", -2.05f, 1.30f, 3.40f, -2.74f, 1.22f, 2.53f, Vfov(60)),
        // 11 (r7, user 11-15 "match the camera at the cut too"): V02 01's first camera (CM_01 of A_V02_Bake.anim at 0 s: the lens
        // 6.6 cm higher and 9.5 cm further back than POV_Work, 4.9 deg further down, 52 deg). Scene() takes the pose and the
        // lens from the bake itself (V02FirstCam); these numbers are the fallback.
        C("POV_Evening", -1.42f, 1.58f, 3.28f, -1.42f, 1.58f - 0.87789f, 3.28f - 0.47886f, 52f, false, 0.03f),
    };
    /// <summary>V02 01's camera on its first frame (r7: shot 11 ends on the same picture), from V02's baked clip.</summary>
    public static bool V02FirstCam(out Vector3 pos, out Quaternion rot, out float vfov)
    {
        pos = Vector3.zero; rot = Quaternion.identity; vfov = 0f;
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/InGameAnimation/V02/A_V02_Bake.anim"); if (clip == null) return false;
        string[] props = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w", "field of view" };
        var v = new float[props.Length]; int n = 0;
        foreach (var b in AnimationUtility.GetCurveBindings(clip))
        { if (b.path != "Cams/CM_01") continue; int i = Array.IndexOf(props, b.propertyName); if (i < 0) continue; v[i] = AnimationUtility.GetEditorCurve(clip, b).Evaluate(0f); n++; }
        if (n < props.Length) return false;
        pos = new Vector3(v[0], v[1], v[2]); rot = new Quaternion(v[3], v[4], v[5], v[6]).normalized; vfov = v[7];
        return true;
    }
    static Quaternion Look(Cam c) { return Quaternion.LookRotation(c.aim - c.pos, c.up); }
    // camera moves on the stage clip. linear: one speed from the first frame of the shot to the last (a dolly, a
    // time-lapse); otherwise eased
    struct Move { public int cam; public float a, b; public Vector3 off; public bool linear; }
    static Move[] Moves()
    {
        return new[] {
            new Move { cam = 2, a = T_03, b = T_04, off = (CAMS[2].aim - CAMS[2].pos).normalized * 0.05f },                    // 03 a 5 cm push-in
            new Move { cam = 11, a = T_E, b = T_07, off = new Vector3(-1.8f, 0f, 0f), linear = true },                          // E 1.8 m along the wall
            new Move { cam = 12, a = T_K, b = T_T, off = (CAMS[12].aim - CAMS[12].pos).normalized * 0.04f, linear = true },     // K a 4 cm push-in
            new Move { cam = 9, a = T_W, b = T_L, off = (CAMS[9].aim - CAMS[9].pos).normalized * 0.15f, linear = true },        // W a 15 cm push-in
            new Move { cam = 15, a = T_L, b = T_11, off = (CAMS[15].aim - CAMS[15].pos).normalized * 0.03f, linear = true },    // L a 3 cm push-in
        };
    }

    // ---------------------------------------------------------------- what Anim01 hides while it runs (Anim01Look puts it back)
    static readonly string[] HIDE = {
        "S1 Opening/Letter Pile", "S1 Opening/ReturnStamp",    // Bodhi's arms carry their own letter and stamp; the pile is Anim01's dense one (r3)
        "Character_BusinessMan_Suit_01", "Character_Male_Jacket_01", "S1 Opening/NPCs",       // the scene's people: only the game flow poses them; faces
        "H4 S06 Emilia Bag", "S06EmiliaObj", "S10Basket/S10_FifthBasket" };                  // later chapters' things (S06, S10)
    const string TRAY_TOP_PAPER = "box2/Mail_Stack_3 (2)/Mail_Stack_3_Model/Mail_Stack_3_ROOT/Paper_7";   // off in 05 (the lens sits there)
    const string CLOCK = "H3 Chapter Flow/Clock/QuartzClock_FBX";                                             // the desk clock (team S1TimePassage)
    static readonly string[] WINDOW_GLASS = {
        "PostalOffice_MODELS/Window_1/Arched_Window_Model/Arched_Window_ROOT/Blue_Window_Glass",
        "PostalOffice_MODELS/Window_2/Arched_Window_Model/Arched_Window_ROOT/Blue_Window_Glass" };          // the openings (glass off in the scene)
    const string SHAFT_SHADER = "Anim01/LightShaft", SHAFT_MAT = DIR + "Props/M_Anim01_LightShaft.mat";
    static Material ShaftMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(SHAFT_MAT);
        var sh = Shader.Find(SHAFT_SHADER); if (sh == null) return null;
        if (m == null) { m = new Material(sh) { name = "M_Anim01_LightShaft" }; AssetDatabase.CreateAsset(m, SHAFT_MAT); }
        m.shader = sh; m.SetFloat("_Soft", 0.35f); m.SetFloat("_Near", 1.0f); m.SetFloat("_Falloff", 1.3f); EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- props: the V01 end spots (docs/shots/crane01.md §13, board H->V-03)
    static readonly Vector3 CUP0 = new Vector3(-1.97f, 0.81f, 2.97f), CUP1 = new Vector3(-1.95f, 0.81f, 2.97f);
    const float CUP_YAW1 = -70f, CUP_SCALE = 1.875f;
    // shot 02 (3.0-5.0333 s), r4: the cup is in his hand (the hands chat's clip A_Bodhi_FP_Anim01_Sip, board H->V-15). It
    // leaves the picture at 3.733 s, is out of it 0.8 s while he drinks and stands on the desk again at 4.767 s (CUP1,
    // yaw -70). Its path is the clip's own, frame by frame: BodhiFPSetup.SipCupPos / SipCupYaw (before the clip CUP0
    // and yaw 0, after it CUP1 and -70). r3's own path (T_LIFT 3.6, T_GONE 3.9, T_BACK 4.0, T_DOWN 4.35, CUP_UP) is gone.
    const float T_DOWN = 4.7833f;   // the set-down sound (the clip's f53.5)
    // heading: 60 deg until 11-13 21:20; the hands chat's shot 12 clip (user OK 20:56) sets the crane down at 105 deg (board H->V-07)
    static readonly Vector3 CRANE = new Vector3(-1.76f, 0.812f, 3.02f); const float CRANE_YAW = 105f;
    // the paper crane (every mesh: wings along X, head to +Z, origin = the belly's lowest point, wingspan 19.4-19.5 cm):
    //   1  the first crane (SM_Crane01_PaperCrane.asset, fitted to the team's box per axis)
    //   2  the user's new model (11-13 20:00, Characters/prop/PaperCrane.blend, tools/shots/papercrane_export.py: 17,902
    //      smooth triangles with a colour map and a normal map)
    //   3  r7 (user 11-15 "the crane alone looks photoreal in the scene; make it look like a low poly model"): the user's
    //      model collapsed to 120 triangles, every face flat, one flat colour (the middle of its colour map, #7CC2F5), no maps
    //      (tools/shots/papercrane_lowpoly_export.py, docs/checks/ingame/papercrane_v3.json: the user's vertices lie within
    //      2.65 mm of it). V01 and V02 take the same (CraneMesh, CraneMaterial). The other two stay in Props/.
    //   4  r9 (user 11-16 "use the team's Paper Crane Table again; handle it as the crane is handled now"): the team's own
    //      crane (the scene's "S1 Opening/Paper Crane Table/Crane": mesh "Crane" of PostalOfficeART/Models/origami-crane.fbx,
    //      40 triangles, with the team's ruled-paper material). The team's file is only read: TeamCraneMesh() writes our copy
    //      of its mesh in the convention above (Props/SM_PaperCrane_Team.asset), at the wingspan the hands, the palm and the
    //      desk spots were made for (19.4 cm; the team's object in the scene is 38.5 cm wide), resting on a flat top.
    //      Head and tail (MCP 11-16): the end whose tip is folded down (the beak) is the head = the mesh's +Y = +Z in the
    //      team's object and in our copy; the straight spike at the other end is the tail.
    public const int CRANE_MODEL = 4;
    public const string TEAM_CRANE_FBX = "Assets/PostalOfficeART/Models/origami-crane.fbx", TEAM_CRANE_MESH = DIR + "Props/SM_PaperCrane_Team.asset";
    public const float CRANE_SPAN = 0.194f;
    public static Mesh CraneMesh()
    {
        if (CRANE_MODEL == 4) return TeamCraneMesh(false);
        if (CRANE_MODEL == 1) return AssetDatabase.LoadAssetAtPath<Mesh>(DIR + "Props/SM_Crane01_PaperCrane.asset");
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(DIR + (CRANE_MODEL == 2 ? "Props/SM_PaperCrane_v2.fbx" : "Props/SM_PaperCrane_v3.fbx"))) { var m = o as Mesh; if (m != null) return m; }
        return null;
    }
    public static Material CraneMaterial()
    {
        if (CRANE_MODEL == 4) { foreach (var o in AssetDatabase.LoadAllAssetsAtPath(TEAM_CRANE_FBX)) { var m = o as Material; if (m != null) return m; } return null; }
        return PropMat(CRANE_MODEL == 1 ? "M_Prop_Crane01_Paper" : CRANE_MODEL == 2 ? "M_Prop_PaperCrane_v2" : "M_Prop_PaperCrane_v3");
    }
    /// <summary>The first crane is fitted per axis; the user's model keeps its own proportions (v2 scaled to 19.4 cm as before,
    /// v3 is exported in game metres and used as it is); the copy of the team's crane is written in game metres.</summary>
    public static Vector3 CraneScale(Mesh m)
    {
        Vector3 cb = m.bounds.size;
        return CRANE_MODEL == 1 ? new Vector3(0.194f / cb.x, 0.075f / cb.y, 0.160f / cb.z) : CRANE_MODEL == 2 ? Vector3.one * (0.194f / cb.x) : Vector3.one;
    }
    /// <summary>Our copy of the team's crane mesh, in the crane convention (wings along X, head to +Z, origin under the
    /// body on the surface it stands on). The team's mesh has the wings on X, the length on Y (head +Y) and up on Z; its
    /// object in the scene turns it (270, 180, 0), which is (x, y, z) -> (-x, z, y), and so does this. It is scaled to
    /// CRANE_SPAN and tipped about the wing axis until the feet under the neck and under the tail stand at one height
    /// (as authored the neck's feet hang 5 mm higher). Normals turn with it, UVs and triangles are the team's.</summary>
    public static Mesh TeamCraneMesh(bool rebuild)
    {
        var have = AssetDatabase.LoadAssetAtPath<Mesh>(TEAM_CRANE_MESH);
        if (have != null && !rebuild) return have;
        Mesh src = null; foreach (var o in AssetDatabase.LoadAllAssetsAtPath(TEAM_CRANE_FBX)) { var m = o as Mesh; if (m != null && m.name == "Crane") src = m; }
        if (src == null) return null;
        float s = CRANE_SPAN / src.bounds.size.x; var sv = src.vertices; var sn = src.normals; int n = sv.Length;
        var v = new Vector3[n]; var nr = new Vector3[n];
        for (int i = 0; i < n; i++) { v[i] = new Vector3(-sv[i].x, sv[i].z, sv[i].y) * s; nr[i] = i < sn.Length ? new Vector3(-sn[i].x, sn[i].z, sn[i].y) : Vector3.up; }
        // the tilt at which the lowest point of the front half (the neck's feet) and of the back half (the tail's) are level
        Func<float, float> off = a => { var q = Quaternion.Euler(a, 0f, 0f); float lf = 9f, lb = 9f; foreach (var p in v) { var r = q * p; if (p.z > 0f) lf = Mathf.Min(lf, r.y); else lb = Mathf.Min(lb, r.y); } return lf - lb; };
        float lo = -15f, hi = 15f; bool up = off(hi) > off(lo);
        for (int k = 0; k < 40; k++) { float mid = 0.5f * (lo + hi); if ((off(mid) > 0f) == up) hi = mid; else lo = mid; }
        float tilt = Mathf.Abs(off(0.5f * (lo + hi))) < 1e-5f ? 0.5f * (lo + hi) : 0f; var tq = Quaternion.Euler(tilt, 0f, 0f);
        float low = 9f; for (int i = 0; i < n; i++) { v[i] = tq * v[i]; nr[i] = (tq * nr[i]).normalized; low = Mathf.Min(low, v[i].y); }
        for (int i = 0; i < n; i++) v[i].y -= low;
        var mesh = have != null ? have : new Mesh(); mesh.Clear(); mesh.name = "SM_PaperCrane_Team";
        mesh.vertices = v; mesh.normals = nr; mesh.uv = src.uv; mesh.triangles = src.triangles; mesh.RecalculateBounds(); mesh.RecalculateTangents();
        if (have == null) AssetDatabase.CreateAsset(mesh, TEAM_CRANE_MESH); else EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();
        teamCraneNote = "team crane copy: x" + s.ToString("F4", Inv) + " of the mesh (the team's object: x16.157), tilt " + tilt.ToString("F3", Inv) + " deg, box " + mesh.bounds.size.ToString("F4") + ", " + n + " vertices, " + (src.triangles.Length / 3) + " triangles";
        fallLift = -1f;
        return mesh;
    }
    public static string teamCraneNote = "";

    // ---------------------------------------------------------------- r7 (user 11-15): the cup and the crane in T and 09
    // "In T (the pile, fast forward) only the stamps move with time; let the paper crane and the coffee cup change their place
    // and angle a little too: the crane falls over on its side once, gets back up, then goes on top of the coffee cup." They
    // jump on the side stamps' time-lapse frames (STAMP_T) with stepped keys (Writer jump: no in-between pose in Play). The
    // crane then stays on the lid to the end, and V02 opens with the cup and the crane where Anim01 leaves them (PropsEnd).
    // The cup slides toward Bodhi's side only (the Undeliverable stamp stands 3 cm behind it and moves away from it).
    struct CupStep { public int f; public float dx, dz, yaw; }          // from frame f on: the sip's end spot + (dx, 0, dz), heading yaw
    static readonly CupStep[] CUP_STEPS = {
        new CupStep { f = 611, dx = 0.004f, dz = 0.008f, yaw = -58f },   // 20.37 s
        new CupStep { f = 638, dx = -0.006f, dz = 0.016f, yaw = -84f },  // 21.27 s
        new CupStep { f = 664, dx = 0.002f, dz = 0.012f, yaw = -52f },   // 22.13 s; still from here on (the crane comes on top)
    };
    // the crane: pose 0 upright on the blotter at CRANE + (dx, 0, dz), 1 lying on its side there, 2 on the cup's lid
    struct CraneStep { public int f, pose; public float dx, dz, yaw; }
    static readonly CraneStep[] CRANE_STEPS = {
        new CraneStep { f = 598, pose = 0, dx = -0.004f, dz = 0.006f, yaw = 114f },   // 19.93 s: nudged
        new CraneStep { f = 625, pose = 1, dx = -0.020f, dz = 0.012f, yaw = 140f },   // 20.83 s: fallen over (at 96 its tail lay 2 cm in the cup, MCP 11-15)
        new CraneStep { f = 638, pose = 1, dx = -0.026f, dz = 0.020f, yaw = 72f },    // 21.27 s: still down, pushed round
        new CraneStep { f = 652, pose = 0, dx = -0.010f, dz = 0.012f, yaw = 90f },    // 21.73 s: up again
        new CraneStep { f = 679, pose = 0, dx = -0.014f, dz = 0.004f, yaw = 101f },   // 22.63 s
        new CraneStep { f = 691, pose = 2, yaw = 128f },                              // 23.03 s: on the cup (T's last jump)
        new CraneStep { f = 734, pose = 2, yaw = 113f },                              // 24.47 s (09)
        new CraneStep { f = 761, pose = 2, yaw = 100f },                              // 25.37 s: head toward the desk, so to the end
    };
    // pose 1: where the crane comes to rest when tipped 55 deg about its head-to-tail axis (Unity physics on the v3 mesh's
    // convex hull, MCP 11-15), as a turn from upright at heading 0; the heading turns it about the vertical and its lowest
    // point is put on the blotter
    // r9, the team's crane (MCP 11-16, the same test on its copy's convex hull): it is flatter and comes to rest leaning
    // on one wing tip and the two feet of that side, 29.7 deg from upright (tipped 75 deg it ends on its back)
    static readonly Quaternion FALL_Q = (CRANE_MODEL == 4 ? new Quaternion(0.00793f, -0.01050f, -0.25590f, 0.96661f) : new Quaternion(-0.40518f, -0.11364f, -0.36077f, 0.83232f)).normalized;
    const float BLOTTER_Y = 0.8115f, ABOVE = 0.0005f;   // the green blotter's top (MCP 11-14); props stand 0.5 mm above what holds them (CRANE.y)
    static float fallLift = -1f, lidTop = -1f;
    static float FallLift() { if (fallLift < 0f) { var m = CraneMesh(); var sc = CraneScale(m); float low = 0f; foreach (var v in m.vertices) low = Mathf.Min(low, (FALL_Q * Vector3.Scale(v, sc)).y); fallLift = -low; } return fallLift; }
    /// <summary>The cup's lid top over its base: the takeaway cup's mesh at the scale Scene() gives it (its top is flat out to 6 cm).</summary>
    public static float LidTop()
    {
        if (lidTop < 0f) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(DIR + "Props/SM_Crane01_TakeawayCup.fbx")) { var m = o as Mesh; if (m != null) lidTop = m.bounds.max.y * 0.104f * CUP_SCALE / m.bounds.size.y; }
        return lidTop;
    }
    public static Vector3 CupPos(float t)
    {
        var p = BodhiFPSetup.SipCupPos(t - BodhiFPSetup.SipStartS); int f = Mathf.RoundToInt(t * 30f);
        for (int i = CUP_STEPS.Length - 1; i >= 0; i--) if (f >= CUP_STEPS[i].f) return p + new Vector3(CUP_STEPS[i].dx, 0f, CUP_STEPS[i].dz);
        return p;
    }
    public static float CupYaw(float t)
    {
        int f = Mathf.RoundToInt(t * 30f);
        for (int i = CUP_STEPS.Length - 1; i >= 0; i--) if (f >= CUP_STEPS[i].f) return CUP_STEPS[i].yaw;
        return BodhiFPSetup.SipCupYaw(t - BodhiFPSetup.SipStartS);
    }
    /// <summary>The crane at t (r7): at home until T, the time-lapse jumps in T and 09, then on the cup's lid to the end.</summary>
    public static void CraneAt(float t, out Vector3 pos, out Quaternion rot)
    {
        int f = Mathf.RoundToInt(t * 30f), k = -1; for (int i = 0; i < CRANE_STEPS.Length; i++) if (f >= CRANE_STEPS[i].f) k = i;
        if (k < 0) { pos = CRANE; rot = Quaternion.Euler(0f, CRANE_YAW, 0f); return; }
        var s = CRANE_STEPS[k]; var turn = Quaternion.Euler(0f, s.yaw, 0f);
        if (s.pose == 2) { pos = CupPos(t) + new Vector3(0f, LidTop() + ABOVE, 0f); rot = turn; return; }
        if (s.pose == 1) { pos = new Vector3(CRANE.x + s.dx, BLOTTER_Y + ABOVE + FallLift(), CRANE.z + s.dz); rot = turn * FALL_Q; return; }
        pos = new Vector3(CRANE.x + s.dx, CRANE.y, CRANE.z + s.dz); rot = turn;
    }
    public static int CranePoseAt(float t) { int f = Mathf.RoundToInt(t * 30f), p = 0; foreach (var s in CRANE_STEPS) if (f >= s.f) p = s.pose; return p; }
    /// <summary>The frames where the cup or the crane jumps (the stage clip holds the old pose up to half a frame before).</summary>
    public static bool IsPropStep(int f) { foreach (var s in CUP_STEPS) if (s.f == f) return true; foreach (var s in CRANE_STEPS) if (s.f == f) return true; return false; }
    /// <summary>Where Anim01 leaves the cup and the crane: V02 opens with them there.</summary>
    public static void PropsEnd(out Vector3 cupPos, out float cupYaw, out Vector3 cranePos, out Quaternion craneRot)
    { cupPos = CupPos(END); cupYaw = CupYaw(END); CraneAt(END, out cranePos, out craneRot); }

    // ---------------------------------------------------------------- Bodhi's arms: one clip per shot (both arms the same frame:
    // the arms hang on a spine that turns up to 9.3 deg in the loop, so split arms would miss the letter; board V->H-01).
    // frames: segment start, segment end, clip, the clip frame at the segment start, speed. Work_A strikes at f13, Work_B
    // at f14; grab f32, release f49; lands f62 (A) / f61 (B) (hands chat 11-14 06:23; were 61 / 59). Shot 09 runs the loop at 3x (one thud a second, the room
    // fast-forwards); shot 11 at 0.81x. r6 (user 11-15: "the end of Anim01 and the start of V02 should show the same hands"):
    // 11 ends with both hands at rest. Work_A's hands and stamp are exactly at their f0 pose from f83 to f90 (f80 for the right
    // hand; MCP 11-15), and V02 01 opens on A_Bodhi_FP_V02_Flinch f0 = Work_A f0. Until r5 11 ended on f12, the stamp 8-10 cm up.
    struct Seg { public int a, b; public string clip; public float f0, speed; public bool loop; }
    static Seg S(int a, int b, string clip, float f0, float speed = 1f, bool loop = true) { return new Seg { a = a, b = b, clip = clip, f0 = f0, speed = speed, loop = loop }; }
    // r3 (user 11-13 20:00 "he throws every letter into one tray"): Work_A tosses into Return, Work_B into Hold (hands
    // chat, docs/24); r2 ran every shot that shows a toss on Work_A. Now 03, 07b, 07d and the noon POV 08 are Work_B,
    // and the fast shots T and 09 alternate A and B loop by loop (1 s a loop at 3x; the loops start one clip frame in,
    // so the strike falls on a whole frame: 4 frames after each loop's start).
    static readonly Seg[] ARM = {
        S(0, 35, "PickStamp", 0f, 1f, false), // 01: the right hand picks the Return stamp up off the desk (f0 = V01's last frame, f35 = Work_A f0; board H->V-14)
        S(35, 90, "Work_A", 0f),              // 01: thud f13 = 1.6 s, grab 2.2, release 2.8; the cut 3.0 comes while the letter flies (it would land at 3.23)
        S(90, 151, "Sip", 0f, 1f, false),     // 02: the coffee sip (f0-61): the left hand rests on the desk, the Return stamp stands in its place (board H->V-15)
        S(229, 265, "Work_B", 2f),            // 03: thud 8.03 s, grab 8.63; the cut 8.83 comes before the raised stamp swings in front of the lens
        S(265, 313, "Work_A", 1f),            // 04: thud 9.23 s (the light steps to late morning), grab 9.87, release on the cut 10.43
        S(313, 343, "Work_A", 46f),           // 05: release 10.53 s, lands on the lens 10.97
        S(427, 445, "Work_A", 13f),           // 07a: thud on the cut 14.23
        S(445, 463, "Work_B", 49f),           // 07b: release on the cut 14.83, lands in Hold 15.23
        S(463, 481, "Work_B", 14f),           // 07d: thud on the cut 15.43
        S(481, 541, "Work_B", 14f),           // 08: thud on the cut 16.03, grab 16.63, release 17.2, lands in Hold 17.6
        S(589, 619, "Work_A", 1f, 3f), S(619, 649, "Work_B", 2f, 3f), S(649, 679, "Work_A", 1f, 3f), S(679, 703, "Work_B", 2f, 3f),   // T: 3x
        S(703, 733, "Work_A", 1f, 3f), S(733, 763, "Work_B", 2f, 3f), S(763, 775, "Work_A", 1f, 3f),                                   // 09: 3x
        S(1075, 1213, "Work_A", 66.55f, 0.81f), // 11 (r6): the hands come back from a toss, thud on f1120 (37.33 s), lands in Return 39.37, both hands at rest from f1207 (40.23 s) to the end (clip f88.3 at 40.43 s; the next loop would start at 40.50)
    };
    // r6, shot 11: the hand letter is away from the pile from the shot start to the loop start (f1104, it lies in the Return
    // tray) and from the grab (f1143) to the end. Stack_B (a still copy of the hand letter in its place on the pile, 09's
    // third letter) is on then, so the pile never shows the letter vanish and come back, and Anim01 ends on the same picture
    // as V02 01's first frame: hands at rest, the stamp on a letter on the pile.
    public const int F11_BACK = 1104, F11_LIFT = 1143, F11_REST = 1207;
    // the arms are on only where the desk is in frame (off in C1, E, K, C2, W, L)
    static readonly int[] ARMS_ON = { 0, 151, 229, 343, 427, 541, 589, 775, 1075, 1213 };
    public static readonly int[] THUD_SEEN_F = { 48, 241, 277, 427, 463, 481, 593, 623, 653, 683, 707, 737, 767, 1120 };
    public static readonly int[] THUD_HEARD_F = { 151, 445, 859 };   // sound only: the cut carries an off-screen thud caption
    // a tossed letter stays in its tray (user 11-13 20:00: the letter vanished a second after it landed, when the loop
    // put it back on the pile): a still copy at the landing pose, from the first landing on (frames). Return's is off in
    // 05, where the lens sits in that spot. Hold's first landing on screen is 07b (445 + 61 - 49). r4: the first toss into
    // Return is let go at 2.8 s and the cut to 02 comes while it flies (Work_A stops there), so its copy is on from that
    // cut (r3: from the landing, f96) and does not pop up inside 02.
    const int LANDED_RETURN_F = 90, LANDED_HOLD_F = 457, F_05A = 313, F_05B = 343;

    // ---------------------------------------------------------------- r8 (user 11-15 14:58): the stamps leave marks
    // Four rubber-stamp imprints drawn on Higgsfield (gpt_image_2_6, text prompt only) after the team's stamped letter cards
    // (a box, bold sans capitals, worn ink), cut apart and coloured by tools/shots/stamp_marks_split.ps1 (record
    // docs/checks/ingame/anim01_stamp_marks.json). Each mark is a thin grid mesh laid on the letter's top, MARK_ABOVE over it,
    // in the letter mesh's own space (MarkMesh): under the hand letter's visual it is on from each strike to the end of that
    // loop (MarkSpans, Timeline), under the still copies in the trays it is always on (and V02 copies those with it).
    public static readonly string[] MARK = { "Deliverable", "Hold", "Return", "Undeliverable" };
    const string MARK_TEX = DIR + "Props/T_Prop_StampMark_", MARK_MAT = DIR + "Props/M_Prop_StampMark_", MARK_MESH = DIR + "Props/SM_StampMark_";
    const float MARK_ABOVE = 0.0003f, MARK_H = 0.04f, MARK_INSET = 0.008f;   // m: over the paper, the box height, in from the pad's and the letter's edges
    const float MARK_CELL = 0.002f, MARK_BRIDGE = 0.0025f;   // m: the grid step; the highest step a triangle may bridge (the flap's 1.5 mm, not the seal's 5)
    // the mark of each ARM segment's letter (index into MARK, -1: no strike). Work_A tosses into Return and Work_B into Hold,
    // so a letter seen landing carries its tray's word; 03 and 07d (Work_B) and 07a (Work_A) show no toss: Deliverable,
    // Deliverable, Undeliverable, so all four marks are seen.
    static readonly int[] ARM_MARK = { -1, 2, -1, 0, 2, 2, 3, 1, 0, 1, 2, 1, 2, 1, 2, 1, 2, 2 };
    const int STRIKE_A = 13, STRIKE_B = 14;   // the clip frame where the pad lies on the letter (Work_A, Work_B)

    // ---------------------------------------------------------------- r5 (user 11-14 14:35)
    // The fade: V01's new last shot (13, the cart) fades to black over 0.6 s; Anim01 opens from black as long.
    public const float FADE_IN = 0.6f;
    // Shot 09 ("the top letter is refilled after each stamp; stack the three letters and stamp the one beneath"). The loop
    // takes the hand letter back to the pile's top on its first frame; three loops show in 09 (the third up to the grab).
    // Now three letters lie on the pile when 09 opens: the hand letter and two still copies of it under it (Stack_A,
    // Stack_B). On each loop start the arms come down one letter and the hand letter stands where the copy was (the copy
    // goes off on that frame), so nothing appears and the pile is one letter lower after each toss. The whole arms are
    // lifted for it (two letters in the first loop, one in the second, none in the third: the hands chat's clips are not
    // touched and the third loop is at the usual height). A tossed letter is not drawn from its landing to the next loop
    // start: it would lie one or two letters above the still copy that stays in the tray (Landed_Return / Landed_Hold).
    public const int F09_A = 703, F09_B = 733, F09_C = 763, F09_END = 775, F09_LAND1 = 724, F09_LAND2 = 753;
    static readonly Vector3 ARMS_POS = new Vector3(-1.42f, 0.808f, 3.3531f);
    static float letterStep = -1f;
    /// <summary>The hand letter's height as it lies on the pile (Work_A f0), in metres: one letter down the pile.</summary>
    public static float LetterStep()
    {
        if (letterStep > 0f) return letterStep;
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ARMS); var clip = ArmClip("Work_A");
        if (pf != null && clip != null)
        {
            var tmp = (GameObject)UnityEngine.Object.Instantiate(pf); tmp.hideFlags = HideFlags.HideAndDontSave;
            tmp.transform.SetPositionAndRotation(ARMS_POS, Quaternion.Euler(0, 180, 0)); clip.SampleAnimation(tmp, 0f);
            foreach (var t in tmp.GetComponentsInChildren<Transform>(true)) if (t.name == "HandLetter") { var r = t.GetComponentInChildren<MeshRenderer>(true); if (r != null) letterStep = r.bounds.size.y; }
            UnityEngine.Object.DestroyImmediate(tmp);
        }
        if (letterStep <= 0f) letterStep = 0.0082f;
        return letterStep;
    }
    /// <summary>How far the arms stand above their usual place (metres): the letters still on the pile above its usual top.</summary>
    public static float LiftAt(float t) { int f = Mathf.RoundToInt(t * 30f); return f >= F09_A && f < F09_B ? 2f * LetterStep() : f >= F09_B && f < F09_C ? LetterStep() : 0f; }

    // ---------------------------------------------------------------- the time of day (Anim01Look; the team's S1TimePassage
    // cue offsets from the authored sun 27.0 / 245.1, and the team S02 evening: sun (1, 0.67, 0.40) x 3 at (18, 235, 0), lamp 2.2)
    struct Day { public float pitch, yaw, sun, lamp, haze, shaft; public Color col, back, lampCol; }
    static Day D(float pitch, float yaw, float sun, Color col, Color back, float haze, float shaft, float lamp = 2.1f)
    { return new Day { pitch = pitch, yaw = yaw, sun = sun, col = col, back = back, haze = haze, shaft = shaft, lamp = lamp, lampCol = new Color(1f, 0.758f, 0.431f) }; }
    static readonly Day AM = D(30.0f, 248.1f, 11f, new Color(1f, 0.96f, 0.90f), new Color(0.80f, 0.86f, 0.96f), 0.45f, 0.10f);
    static readonly Day LATE_AM = D(33.5f, 252.1f, 11f, new Color(1f, 0.98f, 0.94f), new Color(0.84f, 0.89f, 0.97f), 0.42f, 0.08f);
    static readonly Day NOON = D(37.0f, 256.1f, 11f, Color.white, new Color(0.88f, 0.92f, 0.98f), 0.40f, 0.06f);
    // W (11-13 18:26, user 15:05 "the sunlight angle moving, more cinematic"): the sun sweeps 13 deg down and 16 deg round
    // in W's 6 s, so the window patches slide about 4 m over the floor and climb the far shelves, and the shafts turn gold
    // r3: the afternoon sits lower (29 / 245.5) so the fast shot T sweeps the sun 8 deg down and 10.6 deg round, and W
    // takes it the rest of the way (11 deg, 10.5 deg) at one speed
    static readonly Day AFTERNOON = D(29.0f, 245.5f, 9.0f, new Color(1f, 0.88f, 0.72f), new Color(0.95f, 0.94f, 0.95f), 0.10f, 0.13f);
    static readonly Day GOLDEN = D(23.5f, 242.0f, 6.5f, new Color(1f, 0.76f, 0.50f), Color.white, 0f, 0.22f, 2.15f);
    static readonly Day EVENING = new Day { pitch = 18f, yaw = 235f, sun = 3f, col = new Color(1f, 0.67f, 0.40f), back = new Color(0.55f, 0.45f, 0.47f), haze = 0f, shaft = 0f, lamp = 2.2f, lampCol = new Color(1f, 0.76f, 0.43f) };
    // the desk lamp (r3, user 11-13 20:00 "toward evening the bulb of Desk_lamp_01 comes on"): off by day so that it can
    // come on (the team keeps its light at 2.1 all day); at T_LAMP the bulb lights and the light flicks up to the team's
    // evening value 2.2
    const float LAMP_DAY = 0f;
    public static float LampAt(float t) { if (t < T_LAMP) return LAMP_DAY; float u = t - T_LAMP; return u < 0.07f ? 2.7f : u < 0.17f ? 1.5f : 2.2f; }
    public static float BulbAt(float t) { return t < T_LAMP ? 0f : 1f; }
    // The other three stamps on the desk (user 11-13 21:35: "in the fast stamping, 19-25 s, let the other stamps shift
    // back and forth a little too, as if all of them were in use"). They jump to a new spot at STAMP_T (one or two of
    // them at a time, like things caught between time-lapse frames) and are back where the scene has them at the cut to
    // C2. SIDE_MOVES: per stamp, per step (x shift m, turn deg, z shift m); the directions keep each one clear of its
    // neighbours (Deliverable and Hold stand 1 cm apart, Undeliverable has the cup 3 cm behind it).
    static readonly string[] SIDE_STAMPS = { "S1 Opening/DeliverStamp", "S1 Opening/HoldStamp", "S1 Opening/CloseStamp" };
    static readonly float[] STAMP_T = { 19.9333f, 20.3667f, 20.8333f, 21.2667f, 21.7333f, 22.1333f, 22.6333f, 23.0333f, 23.5667f, 24.0333f, 24.4667f, 24.9333f, 25.3667f };
    static readonly float[][] SIDE_MOVES =
    {
        new[] { 0.022f, 14f, 0.012f,  0.022f, 14f, 0.012f,  0.006f, -9f, 0.028f,  0.006f, -9f, 0.028f,  0.030f, 22f, 0.004f,  0.030f, 22f, 0.004f,  0.012f, 5f, 0.020f,
                0.012f, 5f, 0.020f,  0.028f, -12f, 0.026f,  0.028f, -12f, 0.026f,  0.004f, 17f, 0.010f,  0.018f, -6f, 0.030f,  0.018f, -6f, 0.030f },
        new[] { 0f, 0f, 0f,  -0.020f, -16f, -0.014f,  -0.020f, -16f, -0.014f,  -0.006f, 11f, -0.026f,  -0.006f, 11f, -0.026f,  -0.028f, -24f, -0.006f,  -0.028f, -24f, -0.006f,
                -0.012f, 8f, -0.022f,  -0.012f, 8f, -0.022f,  -0.026f, -13f, -0.010f,  -0.026f, -13f, -0.010f,  -0.008f, 19f, -0.024f,  -0.022f, -7f, -0.004f },
        new[] { -0.018f, 12f, -0.016f,  -0.018f, 12f, -0.016f,  -0.030f, -15f, -0.004f,  -0.030f, -15f, -0.004f,  -0.008f, 20f, -0.026f,  -0.008f, 20f, -0.026f,  -0.024f, -8f, -0.012f,
                -0.024f, -8f, -0.012f,  -0.004f, 16f, -0.028f,  -0.016f, -19f, -0.008f,  -0.016f, -19f, -0.008f,  -0.028f, 9f, -0.022f,  -0.028f, 9f, -0.022f },
    };
    public static float StampStepAt(float t) { if (t < T_T || t >= T_C2) return 0f; int k = 0; foreach (float x in STAMP_T) if (t >= x - 1e-4f) k++; return k; }
    static Day Mix(Day a, Day b, float s)
    {
        return new Day { pitch = Mathf.Lerp(a.pitch, b.pitch, s), yaw = Mathf.Lerp(a.yaw, b.yaw, s), sun = Mathf.Lerp(a.sun, b.sun, s), lamp = Mathf.Lerp(a.lamp, b.lamp, s), haze = Mathf.Lerp(a.haze, b.haze, s),
            shaft = Mathf.Lerp(a.shaft, b.shaft, s), col = Color.Lerp(a.col, b.col, s), back = Color.Lerp(a.back, b.back, s), lampCol = Color.Lerp(a.lampCol, b.lampCol, s) };
    }

    // the desk clock (minutes after midnight; the team's cue times 9:16 = 556, 10:48 = 648, 12:03 = 723, evening 17:47 = 1067).
    // It steps with the light (on the 04 thud and the 07 cuts, where it is not in frame), spins up in its close-up K,
    // and runs on through T, 09 and W.
    public static float ClockAt(float t)
    {
        if (t < T_04THUD) return Mathf.Lerp(554f, 556f, t / T_04THUD);                          // 9:14 -> 9:16
        if (t < T_07) return Mathf.Lerp(648f, 650f, (t - T_04THUD) / (T_07 - T_04THUD));         // 10:48
        if (t < T_08) return t < T_07b ? 670f : t < T_07d ? 690f : 710f;                         // a step on each 07 cut
        if (t < T_K) return Mathf.Lerp(723f, 724f, (t - T_08) / (T_K - T_08));                   // 12:03
        if (t < T_T) { float u = (t - T_K) / (T_T - T_K); return 724f + 146f * u * u; }         // K (the clock close-up): the hands spin up, 12:04 -> 14:30, the minute hand 2.4 turns
        if (t < T_C2) return Mathf.Lerp(870f, 950f, (t - T_T) / (T_C2 - T_T));                   // T, 09: -> 15:50
        if (t < T_W) return Mathf.Lerp(950f, 952f, (t - T_C2) / (T_W - T_C2));                   // C2: real time
        if (t < T_L) return Mathf.Lerp(952f, 1067f, (t - T_W) / (T_L - T_W));                    // W: -> 17:47 at one speed
        return 1067f;                                                                             // the team's evening clock (S02)
    }
    static float Smooth(float a, float b, float t) { float s = Mathf.Clamp01((t - a) / (b - a)); return s * s * (3f - 2f * s); }
    public static string DayName(float t) { return t < T_04THUD ? "AM" : t < T_07 ? "LATE_AM" : t < T_08 ? "NOON_STEP" : t < T_T ? "NOON" : t < T_09 ? "T: noon to afternoon, fast" : t < T_W ? "AFTERNOON" : t < T_L ? "W afternoon to evening" : "EVENING (S02)"; }
    static Day DayAt(float t)
    {
        Day d;
        if (t < T_04THUD) d = AM;                                  // steps on the 04 thud (the stamp fills the frame)
        else if (t < T_07) d = LATE_AM;
        else if (t < T_08) { int k = t < T_07b ? 1 : t < T_07d ? 2 : 3; d = Mix(LATE_AM, NOON, k / 3.5f); }   // a step on each 07 cut
        else if (t < T_T) d = NOON;                                // 08 and the clock close-up K
        // T (user 11-13 20:00: "the pile drops in jumps; if lighting shows in the background, let the light pass quickly"):
        // the sun goes from noon to the afternoon in T's 3.8 s at one speed (8 deg down, 10.6 deg round: the window
        // shafts behind the pile swing across the room), and the shafts are stronger so that they read
        else if (t < T_09) { d = Mix(NOON, AFTERNOON, (t - T_T) / (T_09 - T_T)); d.shaft += 0.09f; }
        else if (t < T_W) d = AFTERNOON;                           // 09, C2
        else if (t < T_L)
        {
            // W (user 11-13 20:00: "the light eases in and out and stops once in the middle; make it linear from the first
            // frame to the last"): the sun's angles go at one speed through the whole shot. The colour and the strengths
            // pass through the golden light half way (two straight lines, no stop).
            float s = (t - T_W) / (T_L - T_W);
            d = s < 0.5f ? Mix(AFTERNOON, GOLDEN, s * 2f) : Mix(GOLDEN, EVENING, (s - 0.5f) * 2f);
            d.pitch = Mathf.Lerp(AFTERNOON.pitch, EVENING.pitch, s); d.yaw = Mathf.Lerp(AFTERNOON.yaw, EVENING.yaw, s);
        }
        else d = EVENING;
        d.lamp = LampAt(t); d.lampCol = EVENING.lampCol;
        return d;
    }

    // ---------------------------------------------------------------- r3: the mail on Bodhi's desk (user 11-13 20:00)
    // deskLevel: how much of the mail lying on the desk is left. It drops on the cuts, and in visible jumps in the fast
    // shots T and 09; the last POV has the clean desk. towerLevel: the tall pile of T.
    static float StepDown(float t, float a, float b, float from, float to, int steps)
    {
        int k = Mathf.Clamp(Mathf.FloorToInt((t - a) / (b - a) * steps), 0, steps - 1);
        return Mathf.Lerp(from, to, steps > 1 ? k / (float)(steps - 1) : 1f);
    }
    public static float DeskAt(float t)
    {
        if (t < T_03) return 1f;
        if (t < T_04) return 0.93f;
        if (t < T_07) return 0.86f;
        if (t < T_08) return 0.74f;
        if (t < T_K) return 0.66f;
        if (t < T_T) return 0.62f;
        if (t < T_09) return StepDown(t, T_T, T_09, 0.60f, 0.34f, 10);
        if (t < T_C2) return StepDown(t, T_09, T_C2, 0.31f, 0.14f, 7);
        if (t < T_L) return 0.10f;
        if (t < T_11) return 0.05f;
        return 0f;
    }
    public static float TowerAt(float t)
    {
        if (t < T_T) return 1f;
        if (t < T_09) return StepDown(t, T_T, T_09, 1f, 0.10f, 10);
        if (t < T_C2) return StepDown(t, T_09, T_C2, 0.07f, 0f, 4);
        return 0f;
    }
    const int SEED = 20261113, SCATTER = 130;
    const float DESK_Y = 0.808f, MAT_Y = 0.812f, TOWER_H = 0.42f;      // the desk top, the green mat on it (MCP 11-13 20:40)
    static readonly Rect DESK_TOP = Rect.MinMaxRect(-3.22f, 1.99f, 0.30f, 3.31f);      // x and z, inside the desk's edges
    static readonly Rect DESK_MAT = Rect.MinMaxRect(-1.91f, 2.55f, -0.96f, 3.24f);
    static readonly Vector3 TOWER = new Vector3(-2.50f, DESK_Y, 2.86f);                // the right end of the desk: outside the POV frame (its near corner is 6 deg past the edge) and behind the other desk cameras
    // (11-13 21:20: the first, pale set all read as orange under the room's warm light; these hold their hue)
    static readonly string[] LETTER_TINT = { "FFFFFF", "86B6F2", "F59AA0", "F6E07E", "94D48E", "BBA2F0" };   // the team letter's picture, tinted
    static readonly string[] PAPER_COL = { "F6F1E6", "B98A58", "7FAEE6", "EC8F92", "8FC586", "F1D36A" };     // plain envelopes

    // ---------------------------------------------------------------- r3: the coworker with the Service_Cart (C1 empty in, C2 full out)
    public const string CART_PREFAB = "Assets/PostalOfficeART/Prefabs/Service_Cart.prefab";
    public const string MAIL_PREFABS = "Assets/PostalOfficeART/Prefabs/";
    public const float CART_S = 1.083f, PUSH_BACK = 0.80f, C1_V = 1.10f, C2_V = 0.95f;        // the scene's cart scale; the pusher behind the cart's middle; m/s
    static readonly Vector3 C1_FROM = new Vector3(1.30f, -0.015f, 0.10f), C2_FROM = new Vector3(-2.40f, -0.015f, 0.90f);
    static readonly Vector3 DOOR = new Vector3(-5.07f, 0f, -4.91f);
    static Vector3 CartDir(float t) { if (t < T_03) return Vector3.left; var d = DOOR - C2_FROM; d.y = 0f; return d.normalized; }
    public static Vector3 CartPos(float t) { return t < T_03 ? C1_FROM + CartDir(t) * C1_V * Mathf.Max(0f, t - T_C1) : C2_FROM + CartDir(t) * C2_V * Mathf.Max(0f, t - T_C2); }
    static float CartYaw(float t) { var d = CartDir(t); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
    static Vector3 PusherPos(float t) { var p = CartPos(t) - CartDir(t) * PUSH_BACK; p.y = 0f; return p; }

    // the pusher: one of the scene's Synty office workers (a new instance; face kept out of frame: hips down in C1, from
    // behind in C2), Synty's walk in place slowed to the cart's speed, hands on the handle (Anim01Pusher)
    public const string PUSHER_PREFAB = "Character_BusinessMan_Suit_01";
    public static float walkV = 1.601f;   // m/s of A_Walk_F_Masc at speed 1 (Prepare() 11-13 18:29, MCP)

    // ---------------------------------------------------------------- captions (English; docs/shots/anim01.md §9, §14, §16)
    struct Cap { public float a, b; public string text; }
    static Cap K(float a, float b, string text) { return new Cap { a = a, b = b, text = text }; }
    static readonly Cap[] TIME_CARDS = { K(7.7333f, 9.1333f, "9:16 AM"), K(11.7333f, 13.5333f, "10:48 AM"), K(16.1333f, 17.7333f, "12:03 PM"), K(34.9333f, 36.5333f, "5:47 PM") };
    static readonly Cap[] SOUNDS = {
        K(0.0f, 2.0f, "[office murmur, paper rustling]"),
        K(1.6f, 1.95f, "[stamp thud]"), K(3.2333f, 3.55f, "[paper lands]"), K(4.7833f, 5.0333f, "[cup set down on wood]"),
        K(5.0333f, 5.3667f, "[stamp thud, off screen]"), K(5.1333f, 7.5333f, "[cart wheels rattle, an empty cart]"),
        K(8.0333f, 8.3667f, "[stamp thud]"), K(9.2333f, 9.5667f, "[stamp thud]"), K(10.9667f, 11.3f, "[paper lands]"),
        K(11.4333f, 11.8f, "[stamp thud, across the room]"), K(11.8333f, 13.8333f, "[office murmur, a drawer, footsteps]"), K(12.4333f, 12.8f, "[stamp thud, across the room]"), K(13.4333f, 13.8f, "[stamp thud, across the room]"),
        K(14.2333f, 14.5667f, "[stamp thud]"), K(14.8333f, 15.1333f, "[stamp thud, muffled]"), K(15.2333f, 15.4333f, "[paper lands]"), K(15.4333f, 15.8f, "[stamp thud]"),
        K(16.0333f, 16.3667f, "[stamp thud]"), K(17.6f, 17.9333f, "[paper lands]"),
        K(18.1333f, 19.5333f, "[clock ticking, faster and faster]"),
        K(19.7333f, 23.3333f, "[stamping, one thud every second]"), K(20.4333f, 22.4333f, "[the office murmur blurs]"),
        K(23.5333f, 25.7333f, "[stamping, one thud every second]"),
        K(25.9333f, 28.3333f, "[cart wheels, a heavy cart]"), K(26.8333f, 27.1667f, "[stamp thud, off screen]"),
        K(28.6333f, 28.9667f, "[stamp thud, off screen]"), K(29.2333f, 31.2333f, "[the murmur thins out]"), K(31.4333f, 31.8f, "[stamp thud, off screen]"),
        K(31.8333f, 33.0333f, "[coats, chairs, people leaving]"), K(33.1333f, 34.1333f, "[indistinct goodbyes]"),
        K(34.8333f, 35.3333f, "[a lamp switch clicks]"),
        // r6 (user 11-15): 11's thud and landing follow the new arm timing; "[a door closes, far away]", "[footsteps approach]"
        // and "[footsteps stop]" are gone (V02 opens with Emilia opening the door: nobody walks up before it)
        K(37.3333f, 37.9333f, "[stamp thud, echoing in the empty room]"), K(39.3667f, 39.7f, "[paper lands]") };

    // ---------------------------------------------------------------- helpers
    /// <summary>A scene root of that name, else Anim01's own child of that name, else any. (11-14: V01 and V02 have a
    /// "Look", a "PR_Cup_Bodhi" and a "PR_Crane" of their own; once a rebuild put the Anim01 root after theirs, the first
    /// match in root order was V01's, and Check() measured V01's switched-off cup and no light.)</summary>
    static GameObject Find(string name)
    {
        var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        foreach (var go in roots) if (go.name == name) return go;
        foreach (var go in roots) if (go.name == ROOT) foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t.gameObject;
        foreach (var go in roots) foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t.gameObject;
        return null;
    }
    static Transform Path(string path)
    {
        int s = path.IndexOf('/'); string rootName = s < 0 ? path : path.Substring(0, s);
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == rootName) return s < 0 ? go.transform : go.transform.Find(path.Substring(s + 1));
        return null;
    }
    static GameObject Child(Transform parent, string name) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
    static GameObject MeshObj(Transform parent, string name, Mesh mesh, Material[] mats)
    {
        var go = Child(parent, name); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; return go;
    }
    static Material PropMat(string name) { return AssetDatabase.LoadAssetAtPath<Material>(DIR + "Props/" + name + ".mat"); }
    public static AnimationClip LoadClip(string path, string name)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) { var c = o as AnimationClip; if (c != null && !c.name.StartsWith("__preview") && (name == null || c.name == name)) return c; }
        return null;
    }
    static AnimationClip ArmClip(string n) { return AssetDatabase.LoadAssetAtPath<AnimationClip>(BODHI + "Animations/A_Bodhi_FP_Anim01_" + n + ".anim"); }
    static AnimationClip NewClip(string path)
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (c == null) { c = new AnimationClip { frameRate = 30 }; AssetDatabase.CreateAsset(c, path); }
        return c;
    }
    static double Snap(float t) { return Math.Round(t * 30.0) / 30.0; }
    public static int ShotAt(double t) { int f = (int)Math.Floor(t * 30.0 + 1e-6), i = 0; while (i < SHOT.Length - 1 && f >= CUT_F[i + 1]) i++; return i; }
    static string J(Vector3 v) { return "[" + v.x.ToString("F3", Inv) + ", " + v.y.ToString("F3", Inv) + ", " + v.z.ToString("F3", Inv) + "]"; }
    static string J(float v, string f = "F2") { return v.ToString(f, Inv); }
    static string Q(string s) { return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }
    static TextMeshProUGUI MakeText(Transform canvas, string name, Vector2 aMin, Vector2 aMax, float size, Color col, TextAlignmentOptions align, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)); go.layer = 5; go.transform.SetParent(canvas, false);
        var rt = (RectTransform)go.transform; rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
        var t = go.GetComponent<TextMeshProUGUI>(); if (font != null) t.font = font; t.fontSize = size; t.color = col; t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false; t.text = "";
        return t;
    }

    // ---------------------------------------------------------------- curve writing (30 fps samples, linear keys)
    sealed class Writer
    {
        public readonly List<EditorCurveBinding> b = new List<EditorCurveBinding>(); public readonly List<AnimationCurve> c = new List<AnimationCurve>();
        /// <summary>step: every key held (a switch). jump (r7): on the frames it names the value changes at once: the segment
        /// into that frame's key holds the old value (as a step key does), the rest stays linear. That is how the side stamps
        /// switch (stepped keys on the frame), so the cup and the crane jump in the same rendered frame as the stamps.</summary>
        public void Float(string path, Type type, string prop, Func<float, float> f, bool step = false, Func<int, bool> jump = null)
        {
            var keys = new List<Keyframe>(FRAMES + 1); var jumped = new List<bool>(FRAMES + 1); float prev = 0, prev2 = 0;
            for (int k = 0; k <= FRAMES; k++)
            {
                float t = k / 30f, v = f(t); bool j = jump != null && k > 0 && jump(k) && Mathf.Abs(v - prev) >= 1e-6f;
                if (!j && k >= 2 && Mathf.Abs(v - prev) < 1e-6f && Mathf.Abs(prev - prev2) < 1e-6f && !jumped[jumped.Count - 1]) keys[keys.Count - 1] = new Keyframe(t, v);
                else { keys.Add(new Keyframe(t, v)); jumped.Add(j); }
                prev2 = prev; prev = v;
            }
            var arr = keys.ToArray();
            for (int i = 0; i < arr.Length; i++)
            {
                if (step) { arr[i].inTangent = float.PositiveInfinity; arr[i].outTangent = float.PositiveInfinity; continue; }
                arr[i].inTangent = i > 0 ? (arr[i].value - arr[i - 1].value) / (arr[i].time - arr[i - 1].time) : 0f;
                arr[i].outTangent = i + 1 < arr.Length ? (arr[i + 1].value - arr[i].value) / (arr[i + 1].time - arr[i].time) : 0f;
            }
            if (!step) for (int i = 1; i < arr.Length; i++) if (jumped[i]) { arr[i - 1].outTangent = float.PositiveInfinity; arr[i].inTangent = float.PositiveInfinity; }
            b.Add(EditorCurveBinding.FloatCurve(path, type, prop)); c.Add(new AnimationCurve(arr));
        }
        public void Pos(string path, Func<float, Vector3> f, Func<int, bool> jump = null)
        {
            Float(path, typeof(Transform), "m_LocalPosition.x", t => f(t).x, false, jump); Float(path, typeof(Transform), "m_LocalPosition.y", t => f(t).y, false, jump); Float(path, typeof(Transform), "m_LocalPosition.z", t => f(t).z, false, jump);
        }
        public void Rot(string path, Func<float, Quaternion> f, Func<int, bool> jump = null)
        {
            var q = new Quaternion[FRAMES + 1];
            for (int k = 0; k <= FRAMES; k++) { q[k] = f(k / 30f); if (k > 0 && Quaternion.Dot(q[k], q[k - 1]) < 0f) q[k] = new Quaternion(-q[k].x, -q[k].y, -q[k].z, -q[k].w); }
            Func<float, int> at = t => Mathf.Clamp(Mathf.RoundToInt(t * 30f), 0, FRAMES);
            Float(path, typeof(Transform), "m_LocalRotation.x", t => q[at(t)].x, false, jump); Float(path, typeof(Transform), "m_LocalRotation.y", t => q[at(t)].y, false, jump);
            Float(path, typeof(Transform), "m_LocalRotation.z", t => q[at(t)].z, false, jump); Float(path, typeof(Transform), "m_LocalRotation.w", t => q[at(t)].w, false, jump);
        }
        public void Col(string path, Type type, string prop, Func<float, Color> f)
        {
            Float(path, type, prop + ".r", t => f(t).r); Float(path, type, prop + ".g", t => f(t).g); Float(path, type, prop + ".b", t => f(t).b);
        }
        public void Into(AnimationClip clip) { clip.ClearCurves(); AnimationUtility.SetEditorCurves(clip, b.ToArray(), c.ToArray()); EditorUtility.SetDirty(clip); }
    }

    // ================================================================ scene
    public static string Scene()
    {
        if (EditorApplication.isPlaying) return "stop Play first";
        var sb = new StringBuilder();
        var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (active.path != SCENE)
        {
            if (active.isDirty) return "the open scene has unsaved changes: tell the user first";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SCENE) == null) sb.AppendLine("copied scene " + AssetDatabase.CopyAsset(SRC_SCENE, SCENE));
            active = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        }
        else
        {
            // from disk: sampling switches team objects without marking the scene dirty, and the save below would keep them
            // (11-14 03:45, seen in V02GameBuild)
            if (active.isDirty) return "animate3 has unsaved changes: Reload() if they are sampling, or tell the user first";
            active = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single); sb.AppendLine("reopened the scene from disk");
        }
        foreach (string old in new[] { ROOT, DIRECTOR, CANVAS })
        { var go = Find(old); if (go != null) { UnityEngine.Object.DestroyImmediate(go); sb.AppendLine("removed " + old); } }
        var dirGo = new GameObject(DIRECTOR); var pd = dirGo.AddComponent<PlayableDirector>();
        pd.playOnAwake = false; pd.extrapolationMode = DirectorWrapMode.Hold; pd.timeUpdateMode = DirectorUpdateMode.GameTime;

        var root = new GameObject(ROOT); root.AddComponent<Animator>();
        // our own camera for the Cinemachine track (the team's Main Camera is left alone); its Camera stays off in Edit mode
        var main = Camera.main;
        var camGo = Child(root.transform, "Anim01_Camera"); var cam = camGo.AddComponent<Camera>(); if (main != null) cam.CopyFrom(main); cam.enabled = false;
        var uacdMain = main != null ? main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
        var uacd = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (uacdMain != null) { uacd.renderPostProcessing = uacdMain.renderPostProcessing; uacd.antialiasing = uacdMain.antialiasing; uacd.antialiasingQuality = uacdMain.antialiasingQuality; uacd.renderShadows = uacdMain.renderShadows; }
        camGo.AddComponent<CinemachineBrain>();
        var cams = Child(root.transform, "Cameras");
        foreach (var c in CAMS)
        {
            var go = Child(cams.transform, "CM_A01_" + c.id); go.transform.localPosition = c.pos; go.transform.localRotation = Look(c);
            var cm = go.AddComponent<CinemachineCamera>(); var lens = cm.Lens; lens.FieldOfView = c.vfov; lens.NearClipPlane = c.near; lens.FarClipPlane = 200f; cm.Lens = lens; cm.Priority = 0;
            // r7: shot 11 through V02 01's first camera, read from V02's baked clip (so a V02 re-bake carries over on the next Scene())
            Vector3 vp; Quaternion vq; float vf;
            if (c.id == "POV_Evening")
            {
                if (V02FirstCam(out vp, out vq, out vf)) { go.transform.localPosition = vp; go.transform.localRotation = vq; lens.FieldOfView = vf; cm.Lens = lens; sb.AppendLine("shot 11 camera = V02 01's first camera " + J(vp) + ", vfov " + J(vf)); }
                else sb.AppendLine("V02 bake missing: shot 11 keeps the built-in evening camera");
            }
        }

        // props: Bodhi's takeaway cup and the paper crane at the V01 end spots
        var props = Child(root.transform, "Props");
        Mesh cupMesh = null; string[] slotNames = null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(DIR + "Props/SM_Crane01_TakeawayCup.fbx"))
        {
            var m = o as Mesh; if (m != null) cupMesh = m;
            var mr = o as MeshRenderer; if (mr != null) { slotNames = new string[mr.sharedMaterials.Length]; for (int i = 0; i < slotNames.Length; i++) slotNames[i] = mr.sharedMaterials[i] != null ? mr.sharedMaterials[i].name : "?"; }
        }
        if (cupMesh == null) return "cup mesh missing";
        var cupMats = new Material[cupMesh.subMeshCount];
        for (int i = 0; i < cupMats.Length; i++)
        {
            string n = slotNames != null && i < slotNames.Length ? slotNames[i] : "";
            cupMats[i] = PropMat(n.Contains("Sleeve") ? "M_Prop_Crane01_SleeveBodhi" : n.Contains("Seam") ? "M_Prop_Crane01_SeamBodhi" : n.Contains("Hole") ? "M_Prop_Crane01_CupHole" : n.Contains("Lid") ? "M_Prop_Crane01_CupLid" : "M_Prop_Crane01_CupPaper");
        }
        float cupScale = 0.104f * CUP_SCALE / Mathf.Max(1e-4f, cupMesh.bounds.size.y);
        var cup = MeshObj(props.transform, "PR_Cup_Bodhi", cupMesh, cupMats); cup.transform.localScale = Vector3.one * cupScale; cup.transform.localPosition = CUP0;
        var craneMesh = CraneMesh(); var craneMat = CraneMaterial();
        if (craneMesh == null || craneMat == null) return "crane mesh or material missing (CRANE_MODEL " + CRANE_MODEL + ")";
        var crane = MeshObj(props.transform, "PR_Crane", craneMesh, new[] { craneMat });
        crane.transform.localScale = CraneScale(craneMesh);
        crane.transform.localPosition = CRANE; crane.transform.localRotation = Quaternion.Euler(0, CRANE_YAW, 0);
        fallLift = -1f; lidTop = -1f;   // measured again from the meshes in use
        sb.AppendLine("cup slots " + (slotNames == null ? "-" : string.Join(",", slotNames)) + ", scale " + J(cupScale, "F4") + "; crane scale " + crane.transform.localScale.ToString("F4"));

        // Bodhi's arms (no team code); the team's real stamp and letter meshes on this instance only
        var armsPf = AssetDatabase.LoadAssetAtPath<GameObject>(ARMS); if (armsPf == null) return "missing " + ARMS;
        var arms = (GameObject)PrefabUtility.InstantiatePrefab(armsPf, active); arms.name = "BodhiArms";
        arms.transform.SetParent(root.transform, false); arms.transform.localPosition = ARMS_POS; arms.transform.localRotation = Quaternion.Euler(0, 180, 0); arms.transform.localScale = Vector3.one;
        var an = arms.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        sb.AppendLine(SwapRealProps(arms, AssetDatabase.LoadAssetAtPath<GameObject>(ARMS_GAME)));

        // the time of day: the team's sun, lamp and the painting outside; a flat white glare sprite in front of the painting
        var lookGo = Child(root.transform, "Look"); var look = lookGo.AddComponent<Anim01Look>();
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        { if (l.type == LightType.Directional && l.name == "Directional Light") look.sun = l; if (l.type == LightType.Point && l.name == "Point Light") look.lamp = l; }
        var paint = Path("PostalOffice_MODELS/Golden Sunset Over a Tuscan Town_0"); look.backdrop = paint != null ? paint.GetComponent<SpriteRenderer>() : null;
        if (look.sun == null || look.lamp == null || look.backdrop == null) return "light or painting missing";
        var hazeGo = Child(lookGo.transform, "Haze"); var haze = hazeGo.AddComponent<SpriteRenderer>(); haze.sprite = WhiteSprite();
        haze.sharedMaterial = look.backdrop.sharedMaterial; haze.sortingOrder = look.backdrop.sortingOrder + 1;
        var pb = look.backdrop.bounds;   // just in front of the painting (toward the room), covering it
        hazeGo.transform.position = new Vector3(pb.min.x - 0.02f, pb.center.y, pb.center.z); hazeGo.transform.rotation = Quaternion.Euler(0, 90, 0);
        var ss = haze.sprite.bounds.size; hazeGo.transform.localScale = new Vector3(pb.size.z / ss.x, pb.size.y / ss.y, 1f);
        look.haze = haze; haze.enabled = false;
        var hide = new List<Renderer>();
        foreach (var p in HIDE)
        { var t = Path(p); if (t == null) { sb.AppendLine("not found " + p); continue; } hide.AddRange(t.GetComponentsInChildren<Renderer>(true)); }
        look.hideWhileDriven = hide.ToArray();
        // the desk clock's hands (moved like the team's S1TimePassage) and the light shafts through the two arched windows
        look.hourHand = Path(CLOCK + "/HourArm"); look.minuteHand = Path(CLOCK + "/MinuteArm");
        if (look.hourHand == null || look.minuteHand == null) sb.AppendLine("desk clock hands not found under " + CLOCK);
        var shGo = Child(lookGo.transform, "Shafts"); var shafts = shGo.AddComponent<Anim01Shafts>(); shafts.material = ShaftMaterial();
        var ops = new List<Anim01Shafts.Opening>();
        foreach (var w in WINDOW_GLASS)
        {
            var g = Path(w); var mf = g != null ? g.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) { sb.AppendLine("window glass not found " + w); continue; }
            var mb = mf.sharedMesh.bounds; Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            for (int i = 0; i < 8; i++) { var p = g.TransformPoint(new Vector3((i & 1) == 0 ? mb.min.x : mb.max.x, (i & 2) == 0 ? mb.min.y : mb.max.y, (i & 4) == 0 ? mb.min.z : mb.max.z)); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            // the opening (the glass), 4 cm inside the room; the arch top is narrower, so the sheets stop at 90 % of the height
            ops.Add(new Anim01Shafts.Opening { centre = new Vector3(lo.x - 0.04f, (lo.y + hi.y) * 0.5f, (lo.z + hi.z) * 0.5f), across = Vector3.forward, up = Vector3.up, halfAcross = (hi.z - lo.z) * 0.5f, halfUp = (hi.y - lo.y) * 0.45f });
            sb.AppendLine("window " + g.parent.parent.parent.name + ": glass y " + J(lo.y, "F2") + "-" + J(hi.y, "F2") + ", z " + J(lo.z, "F2") + "-" + J(hi.z, "F2") + ", x " + J(lo.x, "F2"));
        }
        shafts.openings = ops.ToArray(); shafts.Build(); look.shafts = shafts;
        // r3: the desk lamp's bulb, the mail on the desk, the tall pile, the dense pick-up pile, the landed letters
        var lampT = Path("PostalOffice_MODELS/Desk_lamp_01/default"); var lampR = lampT != null ? lampT.GetComponent<Renderer>() : null;
        if (lampR != null)
        {
            var lm = lampR.sharedMaterials; int slot = -1; for (int i = 0; i < lm.Length; i++) if (lm[i] != null && lm[i].name.StartsWith("FFEB3B")) slot = i;
            if (slot >= 0) { look.bulbRenderer = lampR; look.bulbSlot = slot; look.bulbOn = BulbMat(true, lm[slot]); look.bulbOff = BulbMat(false, lm[slot]); sb.AppendLine(LampBall(look, lookGo.transform, lampR, slot)); }
            else sb.AppendLine("lamp bulb material FFEB3B not found");
        }
        else sb.AppendLine("desk lamp not found");
        sb.Append(DeskThings(root, arms, armsPf, hide, look));
        look.hideWhileDriven = hide.ToArray();
        // the other stamps on the desk (they shift in the fast shots T and 09)
        var side = new List<Transform>(); var sideC = new List<Vector3>(); var sideM = new List<Vector3>();
        for (int i = 0; i < SIDE_STAMPS.Length; i++)
        {
            var st = Path(SIDE_STAMPS[i]); if (st == null) { sb.AppendLine("not found " + SIDE_STAMPS[i]); continue; }
            side.Add(st); sideC.Add(RendBounds(st.gameObject).center);
            for (int k = 0; k < STAMP_T.Length; k++) sideM.Add(new Vector3(SIDE_MOVES[i][k * 3], SIDE_MOVES[i][k * 3 + 1], SIDE_MOVES[i][k * 3 + 2]));
        }
        look.sideStamps = side.ToArray(); look.sideStampCentre = sideC.ToArray(); look.sideStampMoves = sideM.ToArray(); look.sideStampSteps = STAMP_T.Length;
        look.Capture();
        var a0 = DayAt(0f); look.drive = 0f; look.sunPitch = a0.pitch; look.sunYaw = a0.yaw; look.sunIntensity = a0.sun; look.sunColor = a0.col;
        sb.AppendLine("look: sun " + look.sun.name + ", lamp " + look.lamp.name + ", painting bounds " + pb.center.ToString("F2") + " " + pb.size.ToString("F2") + ", hidden while driven " + hide.Count + " renderers");

        // text: bars, the time card (the team's S02 time caption: Alegreya Sans Bold 66, x 0.25-0.75, y 0.08-0.18), two
        // sound caption lines in the bottom bar, the review shot label in the top bar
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
        MakeText(canvasGo.transform, "TimeCard", new Vector2(0.25f, 0.08f), new Vector2(0.75f, 0.18f), 66, Color.white, TextAlignmentOptions.Center, font);
        var grey = new Color(0.93f, 0.93f, 0.93f);
        MakeText(canvasGo.transform, "Sound_1", new Vector2(0.10f, 0.04f), new Vector2(0.90f, 0.08f), 26, grey, TextAlignmentOptions.Center, font);
        MakeText(canvasGo.transform, "Sound_2", new Vector2(0.10f, 0.00f), new Vector2(0.90f, 0.04f), 26, grey, TextAlignmentOptions.Center, font);
        MakeText(canvasGo.transform, "ShotLabel", new Vector2(0.012f, 0.92f), new Vector2(0.6f, 1f), 24, new Color(0.62f, 0.62f, 0.62f), TextAlignmentOptions.MidlineLeft, font);
        // r5: the fade from black at the start (the stage clip keys its alpha). The last child: over the bars and the text.
        {
            var fg = new GameObject("Fade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); fg.layer = 5; fg.transform.SetParent(canvasGo.transform, false);
            var frt = (RectTransform)fg.transform; frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            var fimg = fg.GetComponent<Image>(); fimg.color = new Color(0f, 0f, 0f, 0f); fimg.raycastTarget = false;
        }
        canvasGo.transform.SetParent(root.transform, false);

        // r3, C1 and C2: a coworker pushes the Service_Cart (a new instance of the team's prefab; the scene's own carts stay
        // where they are). Empty in C1; in C2 it carries the team's Mail_Stack_1, Mail_Stack_2 and Envelope_1 prefabs.
        var cartPf = AssetDatabase.LoadAssetAtPath<GameObject>(CART_PREFAB); if (cartPf == null) return "missing " + CART_PREFAB;
        var cart = (GameObject)PrefabUtility.InstantiatePrefab(cartPf, active); cart.name = "Cart";
        cart.transform.SetParent(root.transform, false); cart.transform.localPosition = C1_FROM; cart.transform.localRotation = Quaternion.Euler(0, CartYaw(T_C1), 0); cart.transform.localScale = Vector3.one * CART_S;
        // the pusher stands on the handle's side (cart -Z) and walks toward cart +Z: his left hand is on cart -X
        var gripL = Child(cart.transform, "Grip_L"); gripL.transform.localPosition = new Vector3(-0.21f, 0.965f, -0.32f);
        var gripR = Child(cart.transform, "Grip_R"); gripR.transform.localPosition = new Vector3(0.21f, 0.965f, -0.32f);
        sb.Append(CartLoad(cart, active));
        cart.SetActive(false);
        var walkers = Child(root.transform, "Walkers");
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PEOPLE + PUSHER_PREFAB + ".prefab"); if (pf == null) return "missing " + PUSHER_PREFAB;
            var carrier = Child(walkers.transform, "Pusher"); carrier.transform.localPosition = PusherPos(T_C1); carrier.transform.localRotation = Quaternion.Euler(0, CartYaw(T_C1), 0);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, active); inst.name = PUSHER_PREFAB + "_Pusher";
            var src = Find(PUSHER_PREFAB); var scale = src != null ? src.transform.lossyScale : Vector3.one;
            inst.transform.SetParent(carrier.transform, false); inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = scale;
            var wan = inst.GetComponent<Animator>(); wan.applyRootMotion = false; wan.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var push = carrier.AddComponent<Anim01Pusher>(); push.animator = wan; push.gripLeft = gripL.transform; push.gripRight = gripR.transform;
            carrier.SetActive(false);
            sb.AppendLine("pusher " + PUSHER_PREFAB + " scale " + scale.ToString("F3"));
        }
        EditorSceneManager.MarkSceneDirty(active);
        sb.AppendLine("saved " + EditorSceneManager.SaveScene(active) + " " + active.path);
        return sb.ToString();
    }

    /// <summary>The hands chat's Anim01 arms carry stand-in stamp and letter boxes (no team mesh for the CharacterTest
    /// package, user 11-13 13:50). In the game scene the real ones are right here: copy the game arms' HandStamp parts
    /// (same hand bone) and HandLetter mesh onto this instance. The prefab files are not touched.</summary>
    static string SwapRealProps(GameObject arms, GameObject game)
    {
        var sb = new StringBuilder();
        if (game == null) return "game arms missing: stand-ins kept";
        Transform hs = null, gs = null, hl = null, gl = null;
        foreach (var t in arms.GetComponentsInChildren<Transform>(true)) { if (t.name == "HandStamp") hs = t; if (t.name == "HandLetter") hl = t; }
        foreach (var t in game.GetComponentsInChildren<Transform>(true)) { if (t.name == "HandStamp") gs = t; if (t.name == "HandLetter") gl = t; }
        if (hs == null || gs == null) return "HandStamp missing: stand-ins kept";
        sb.AppendLine("HandStamp local: anim01 " + hs.localPosition.ToString("F5") + " " + hs.localEulerAngles.ToString("F2") + " / game " + gs.localPosition.ToString("F5") + " " + gs.localEulerAngles.ToString("F2"));
        // since 11-13 15:29 (user) the hands chat puts the real parts on the prefab itself: then there is nothing to do here
        var stand = new List<Transform>(); foreach (Transform c in hs) if (c.name.StartsWith("StandIn_")) stand.Add(c);
        if (stand.Count == 0) { sb.AppendLine("  the prefab already carries the real stamp and letter (no stand-ins)"); return sb.ToString(); }
        foreach (var c in stand)
        {
            string n = c.name.Replace("StandIn_", ""); var g = gs.Find(n);
            if (g == null || c.GetComponent<MeshFilter>() == null || g.GetComponent<MeshFilter>() == null) { sb.AppendLine("  no real part for " + c.name); continue; }
            c.localPosition = g.localPosition; c.localRotation = g.localRotation; c.localScale = g.localScale;
            c.GetComponent<MeshFilter>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; c.GetComponent<MeshRenderer>().sharedMaterials = g.GetComponent<MeshRenderer>().sharedMaterials;
            sb.AppendLine("  " + c.name + " <- " + n);
        }
        var label = gs.Find("Stamp Label RETURN");
        if (label != null && hs.Find("Stamp Label RETURN") == null) { var copy = UnityEngine.Object.Instantiate(label.gameObject, hs, false); copy.name = "Stamp Label RETURN"; sb.AppendLine("  + Stamp Label RETURN"); }
        if (hl != null && gl != null && hl.childCount > 0 && gl.childCount > 0 && hl.GetChild(0).name.StartsWith("StandIn_"))
        {
            var c = hl.GetChild(0); var g = gl.GetChild(0);
            c.localPosition = g.localPosition; c.localRotation = g.localRotation; c.localScale = g.localScale;
            c.GetComponent<MeshFilter>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; c.GetComponent<MeshRenderer>().sharedMaterials = g.GetComponent<MeshRenderer>().sharedMaterials;
            sb.AppendLine("  " + c.name + " <- " + g.name + " (" + g.GetComponent<MeshFilter>().sharedMesh.name + ")");
        }
        return sb.ToString();
    }

    // ================================================================ r3: the desk's mail, the tall pile, the cart's load
    /// <summary>Our own copy of a team material with another base colour (the team's material and texture are only read).</summary>
    static Material TintMat(string name, Material src, Color c)
    {
        string p = DIR + "Props/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(src) { name = name }; AssetDatabase.CreateAsset(m, p); }
        else { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
        m.SetColor("_BaseColor", c); if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        EditorUtility.SetDirty(m); return m;
    }
    static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString("#" + hex, out c); return c; }
    /// <summary>The bulb in the desk lamp (user 11-16): the Review Week's Ico sphere and its two materials (Assets/InGameAnimation/Week,
    /// only referenced) over the yellow ball of the team's lamp, with a small light at it. Placed as WeekGameSetup.BulbPlace does:
    /// the ball's bounds, the way the shade opens (the sum of the ball's face normals), the sphere sized by its corners.</summary>
    public static string LampBall(Anim01Look look, Transform parent, Renderer lampR, int slot)
    {
        const string W = "Assets/InGameAnimation/Week/";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(W + "Meshes/SM_WK_LampBulb.fbx");
        var on = AssetDatabase.LoadAssetAtPath<Material>(W + "Materials/M_WK_LampBulb_On.mat"); var off = AssetDatabase.LoadAssetAtPath<Material>(W + "Materials/M_WK_LampBulb_Off.mat");
        var mf = lampR != null ? lampR.GetComponent<MeshFilter>() : null;
        if (mesh == null || on == null || off == null || mf == null || mf.sharedMesh == null || slot < 0 || slot >= mf.sharedMesh.subMeshCount)
            return "lamp ball NOT made: mesh " + (mesh != null) + ", materials " + (on != null) + " " + (off != null) + ", lamp slot " + slot;
        var vs = mf.sharedMesh.vertices; var tr = mf.sharedMesh.GetTriangles(slot); var own = lampR.transform;
        var bb = new Bounds(own.TransformPoint(vs[tr[0]]), Vector3.zero); var sum = Vector3.zero;
        for (int i = 0; i < tr.Length; i += 3)
        {
            Vector3 a = own.TransformPoint(vs[tr[i]]), b = own.TransformPoint(vs[tr[i + 1]]), c = own.TransformPoint(vs[tr[i + 2]]);
            bb.Encapsulate(a); bb.Encapsulate(b); bb.Encapsulate(c); sum += Vector3.Cross(b - a, c - a);
        }
        var axis = sum.sqrMagnitude > 1e-10f ? sum.normalized : Vector3.down;
        float dia = Mathf.Max(bb.size.x, Mathf.Max(bb.size.y, bb.size.z)) / 0.9342f + 0.006f, corner = 0.0001f;
        foreach (var v in mesh.vertices) corner = Mathf.Max(corner, (v - mesh.bounds.center).magnitude);
        var go = Child(parent, "LampBulb"); go.transform.position = bb.center; go.transform.rotation = Quaternion.FromToRotation(Vector3.up, axis);
        go.transform.localScale = Vector3.one * (dia * 0.5f / corner / Mathf.Max(1e-6f, parent.lossyScale.x));
        go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = off;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = false;
        var gl = Child(parent, "LampBulbLight"); gl.transform.position = bb.center + axis * (dia * 0.5f + 0.01f);
        var l = gl.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.7f, 0.38f); l.intensity = 0.4f; l.range = 0.5f; l.shadows = LightShadows.None; l.enabled = false;
        look.ball = r; look.ballOn = on; look.ballOff = off; look.ballGlow = l;
        return "lamp ball at " + bb.center.ToString("F3") + ", diameter " + dia.ToString("F3") + ", axis " + axis.ToString("F2");
    }

    static Material BulbMat(bool on, Material src)
    {
        var m = TintMat(on ? "M_Anim01_BulbOn" : "M_Anim01_BulbOff", src, on ? new Color(1f, 0.93f, 0.62f) : new Color(0.66f, 0.64f, 0.55f));
        if (on) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.40f) * 3.5f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        EditorUtility.SetDirty(m); return m;
    }

    /// <summary>A flat piece of mail (a team mesh): its rotation is turned so the long side lies along world +X.</summary>
    public sealed class Piece { public Mesh mesh; public Quaternion rot; public Vector3 scale; public Material[] mats; public float len, wid, thick; public int thin; }
    static Piece MakePiece(Mesh mesh, Quaternion rot, Vector3 lossy, Material[] mats, float sizeScale = 1f)
    {
        lossy *= sizeScale;
        var e = Vector3.Scale(mesh.bounds.size, new Vector3(Mathf.Abs(lossy.x), Mathf.Abs(lossy.y), Mathf.Abs(lossy.z)));
        int thin = e.x < e.y ? (e.x < e.z ? 0 : 2) : (e.y < e.z ? 1 : 2), lng = e.x > e.y ? (e.x > e.z ? 0 : 2) : (e.y > e.z ? 1 : 2), mid = 3 - thin - lng;
        // exactly flat (the team's pile letters lean a little: that is where its gaps come from), the same face up as in the source
        Vector3 tn = Vector3.zero; tn[thin] = 1f; Vector3 nrm = rot * tn; rot = Quaternion.FromToRotation(nrm, nrm.y >= 0f ? Vector3.up : Vector3.down) * rot;
        Vector3 ax = Vector3.zero; ax[lng] = 1f; Vector3 d = rot * ax; float yaw0 = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
        return new Piece { mesh = mesh, rot = Quaternion.AngleAxis(-yaw0, Vector3.up) * rot, scale = lossy, mats = mats, len = e[lng], wid = e[mid], thick = e[thin], thin = thin };
    }
    /// <summary>Lays a piece flat: centre (x, z), underside at yBottom, the long side turned by yaw from +X.</summary>
    public static GameObject Flat(Transform parent, string name, Piece p, int mat, float x, float z, float yBottom, float yaw, float thickScale = 1f)
    {
        var go = MeshObj(parent, name, p.mesh, new[] { p.mats[((mat % p.mats.Length) + p.mats.Length) % p.mats.Length] });
        var s = p.scale; s[p.thin] *= thickScale;
        go.transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * p.rot; go.transform.localScale = s;
        var b = go.GetComponent<Renderer>().bounds; go.transform.position += new Vector3(x - b.center.x, yBottom - b.min.y, z - b.center.z);
        return go;
    }
    static Vector2[] Corners(float x, float z, float len, float wid, float yaw)
    {
        float c = Mathf.Cos(yaw * Mathf.Deg2Rad), s = Mathf.Sin(yaw * Mathf.Deg2Rad);
        var u = new Vector2(c, -s) * (len * 0.5f); var v = new Vector2(s, c) * (wid * 0.5f); var o = new Vector2(x, z);
        return new[] { o + u + v, o + u - v, o - u - v, o - u + v };
    }
    static bool Overlap(Vector2[] a, Vector2[] b)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            var q = pass == 0 ? a : b;
            for (int i = 0; i < 2; i++)
            {
                var edge = q[i + 1] - q[i]; var n = new Vector2(-edge.y, edge.x);
                float a0 = 1e9f, a1 = -1e9f, b0 = 1e9f, b1 = -1e9f;
                foreach (var p in a) { float d = Vector2.Dot(p, n); a0 = Mathf.Min(a0, d); a1 = Mathf.Max(a1, d); }
                foreach (var p in b) { float d = Vector2.Dot(p, n); b0 = Mathf.Min(b0, d); b1 = Mathf.Max(b1, d); }
                if (a1 < b0 || b1 < a0) return false;
            }
        }
        return true;
    }
    /// <summary>x-z footprint of a mesh's vertices between yMin and yMax (world); false when none are.</summary>
    static bool Footprint(MeshFilter mf, float yMin, float yMax, out Rect r)
    {
        float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; var t = mf.transform;
        foreach (var v in mf.sharedMesh.vertices) { var w = t.TransformPoint(v); if (w.y > yMax || w.y < yMin) continue; x0 = Mathf.Min(x0, w.x); x1 = Mathf.Max(x1, w.x); z0 = Mathf.Min(z0, w.z); z1 = Mathf.Max(z1, w.z); }
        r = x1 >= x0 ? Rect.MinMaxRect(x0, z0, x1, z1) : new Rect();
        return x1 >= x0;
    }

    /// <summary>r3 (user 11-13 20:00). Under Anim01/Desk (on only while the Timeline drives the scene):
    /// Letters: mail of several colours lying all over Bodhi's desk, never on what stands there and never where his hands
    ///   and forearms come down (measured from the arm clips); deskLevel thins it out (child 0 leaves last).
    /// Tower: the tall dense pile of shot T (no gaps: each piece lies on the one below); towerLevel takes its top off.
    /// PileFill: the pick-up pile under the hand letter, dense (the team's pile shows gaps between its letters from the side).
    /// Landed_Return / Landed_Hold: a still copy of the tossed letter where it lands in each tray.</summary>
    /// <summary>The two kinds of mail Anim01 lays about, and a small size of each: the team's letter (its picture, tinted)
    /// and a plain envelope from the team's Mail_Stack_2. Our own tinted copies of the team's materials are written under
    /// Props/ (the team's are only read). Null when all is found, else what is missing. (Also V01 shot 13's cart load.)</summary>
    public static string MailPieces(out Piece letter, out Piece paper, out Piece letterS, out Piece paperS)
    {
        letter = paper = letterS = paperS = null;
        var teamLetter = Path("S1 Opening/Letter Pile/Letter 1/letternew"); if (teamLetter == null) return "team letter not found";
        var tlMat = teamLetter.GetComponent<Renderer>().sharedMaterial; var lm = new Material[LETTER_TINT.Length];
        for (int i = 0; i < lm.Length; i++) lm[i] = TintMat("M_Anim01_Letter_" + i, tlMat, Hex(LETTER_TINT[i]));
        letter = MakePiece(teamLetter.GetComponent<MeshFilter>().sharedMesh, teamLetter.rotation, teamLetter.lossyScale, lm);
        var stackPf = AssetDatabase.LoadAssetAtPath<GameObject>(MAIL_PREFABS + "Mail_Stack_2.prefab"); MeshFilter paperMf = null;
        if (stackPf != null) foreach (var mf in stackPf.GetComponentsInChildren<MeshFilter>(true)) if (mf.name.StartsWith("Paper_0")) paperMf = mf;
        if (paperMf == null) return "Mail_Stack_2 paper not found";
        var pm = new Material[PAPER_COL.Length]; var paperSrc = paperMf.GetComponent<Renderer>().sharedMaterial;
        for (int i = 0; i < pm.Length; i++) pm[i] = TintMat("M_Anim01_Paper_" + i, paperSrc, Hex(PAPER_COL[i]));
        paper = MakePiece(paperMf.sharedMesh, paperMf.transform.rotation, paperMf.transform.lossyScale, pm, 0.92f);
        // small envelopes and cards of the same two kinds fill the gaps between the things on the desk
        letterS = MakePiece(teamLetter.GetComponent<MeshFilter>().sharedMesh, teamLetter.rotation, teamLetter.lossyScale, lm, 0.62f);
        paperS = MakePiece(paperMf.sharedMesh, paperMf.transform.rotation, paperMf.transform.lossyScale, pm, 0.92f * 0.6f);
        return null;
    }

    static string DeskThings(GameObject root, GameObject arms, GameObject armsPf, List<Renderer> hide, Anim01Look look)
    {
        var sb = new StringBuilder(); var rnd = new System.Random(SEED); Func<float> R = () => (float)rnd.NextDouble();
        var desk = Child(root.transform, "Desk"); look.deskRoot = desk;
        Piece letter, paper, letterS, paperS; string miss = MailPieces(out letter, out paper, out letterS, out paperS); if (miss != null) return miss + "\n";
        var lm = letter.mats;
        sb.AppendLine("mail pieces: letter " + J(letter.len, "F3") + " x " + J(letter.wid, "F3") + " x " + J(letter.thick, "F4") + ", envelope " + J(paper.len, "F3") + " x " + J(paper.wid, "F3") + " x " + J(paper.thick, "F4"));

        // ---- what the mail must stay off: things standing on the desk top (their footprint in the lowest 5 cm) ...
        var keep = new List<Rect>(); int nKeep = 0;
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || hide.Contains(r)) continue;
            if (r.transform.IsChildOf(root.transform) && r.name != "PR_Crane" && r.name != "PR_Cup_Bodhi") continue;
            var b = r.bounds;
            if (b.max.x < DESK_TOP.xMin || b.min.x > DESK_TOP.xMax || b.max.z < DESK_TOP.yMin || b.min.z > DESK_TOP.yMax) continue;
            if (b.min.y > DESK_Y + 0.05f || b.max.y < DESK_Y + 0.006f || b.size.x > 2.5f) continue;   // above the top; flat on it (the mat); the room
            var mf = r.GetComponent<MeshFilter>(); Rect fp; bool ours = r.transform.IsChildOf(root.transform);
            if (ours) fp = Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);   // the cup and the crane: their whole box (the wings are low)
            else if (mf == null || mf.sharedMesh == null || !Footprint(mf, DESK_Y - 0.006f, DESK_Y + 0.05f, out fp)) continue;   // what stands on the top (not a chair under it)
            float g = r.name == "PR_Cup_Bodhi" ? 0.035f : 0.012f;   // the cup comes down 2 cm to the side in shot 02
            keep.Add(Rect.MinMaxRect(fp.xMin - g, fp.yMin - g, fp.xMax + g, fp.yMax + g)); nKeep++;
        }
        // ... and where Bodhi's hands, forearms, stamp and letter come within 9 cm of the top (every frame of PickStamp, Work_A, Work_B, Sip)
        var tmp = (GameObject)UnityEngine.Object.Instantiate(armsPf); tmp.hideFlags = HideFlags.HideAndDontSave;
        tmp.transform.SetPositionAndRotation(arms.transform.position, arms.transform.rotation); tmp.transform.localScale = arms.transform.lossyScale;
        const float CELL = 0.03f; var cells = new HashSet<long>();
        Action<float, float> mark = (x, z) => { int cx = Mathf.FloorToInt(x / CELL), cz = Mathf.FloorToInt(z / CELL); for (int dx = -2; dx <= 2; dx++) for (int dz = -2; dz <= 2; dz++) cells.Add(((long)(cx + dx) << 32) ^ (uint)(cz + dz)); };
        var bones = new List<Transform>(); Transform tHandLetter = null; Renderer tPad = null;
        foreach (var t in tmp.GetComponentsInChildren<Transform>(true)) { if (t.name.Contains("Hand") || t.name.Contains("ForeArm")) bones.Add(t); if (t.name == "HandLetter") tHandLetter = t; if (t.name == "Ink_Pad" && t.parent != null && t.parent.name == "HandStamp") tPad = t.GetComponent<Renderer>(); }   // not DeskStamp's
        // r8: the hand letter and the stamp's pad on the strike frames (the stamp marks)
        var strikeL2W = new Dictionary<string, Matrix4x4>(); var strikePad = new Dictionary<string, Bounds>(); var strikeLetter = new Dictionary<string, Bounds>();
        Vector3 restC = Vector3.zero; float restBottom = 0f, restYaw = 0f; Bounds landA = new Bounds(), landB = new Bounds();
        Vector3 restPos = Vector3.zero; Quaternion restRot = Quaternion.identity; float restH = 0f;   // the hand letter itself as it lies on the pile
        var landedPose = new Dictionary<string, KeyValuePair<Vector3, Quaternion>>(); Vector3 landedScale = Vector3.one; Mesh landedMesh = null; Material[] landedMats = null;
        foreach (string cn in new[] { "PickStamp", "Work_A", "Work_B", "Sip" })
        {
            var clip = ArmClip(cn); if (clip == null) { sb.AppendLine("missing arm clip " + cn); continue; }
            int nf = Mathf.RoundToInt(clip.length * 30f);
            for (int f = 0; f <= nf; f++)
            {
                clip.SampleAnimation(tmp, f / 30f);
                foreach (var t in bones)
                {
                    if (t.position.y < DESK_Y + 0.09f) mark(t.position.x, t.position.z);
                    if (t.name.EndsWith("ForeArm") && t.childCount > 0) { var h = t.GetChild(0).position; for (int k = 1; k < 8; k++) { var q = Vector3.Lerp(t.position, h, k / 8f); if (q.y < DESK_Y + 0.09f) mark(q.x, q.z); } }
                }
                foreach (var r in tmp.GetComponentsInChildren<MeshRenderer>(false))
                { var b = r.bounds; if (b.min.y > DESK_Y + 0.045f) continue; for (float x = b.min.x; x <= b.max.x + CELL; x += CELL) for (float z = b.min.z; z <= b.max.z + CELL; z += CELL) mark(Mathf.Min(x, b.max.x), Mathf.Min(z, b.max.z)); }
                var vr = tHandLetter != null ? tHandLetter.GetComponentInChildren<MeshRenderer>(true) : null;
                if (vr != null)
                {
                    var vis = vr.transform;
                    if (cn == "Work_A" && f == 0)
                    {
                        restC = vr.bounds.center; restBottom = vr.bounds.min.y; var lmf = vis.GetComponent<MeshFilter>();
                        var e = lmf.sharedMesh.bounds.size; int lng = e.x > e.y ? (e.x > e.z ? 0 : 2) : (e.y > e.z ? 1 : 2); Vector3 ax = Vector3.zero; ax[lng] = 1f; var d = vis.rotation * ax; restYaw = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
                        landedMesh = lmf.sharedMesh; landedMats = vr.sharedMaterials; landedScale = vis.lossyScale;
                        restPos = vis.position; restRot = vis.rotation; restH = vr.bounds.size.y;
                    }
                    if ((cn == "Work_A" && f == 62) || (cn == "Work_B" && f == 61))
                    { landedPose[cn] = new KeyValuePair<Vector3, Quaternion>(vis.position, vis.rotation); if (cn == "Work_A") landA = vr.bounds; else landB = vr.bounds; }
                    if (tPad != null && ((cn == "Work_A" && f == STRIKE_A) || (cn == "Work_B" && f == STRIKE_B)))
                    { strikeL2W[cn] = vis.localToWorldMatrix; strikePad[cn] = tPad.bounds; strikeLetter[cn] = vr.bounds; }
                }
            }
        }
        UnityEngine.Object.DestroyImmediate(tmp);
        Func<float, float, bool> inArms = (x, z) => cells.Contains(((long)Mathf.FloorToInt(x / CELL) << 32) ^ (uint)Mathf.FloorToInt(z / CELL));
        foreach (var pc in new[] { Corners(restC.x, restC.z, letter.len + 0.03f, letter.wid + 0.03f, restYaw), Corners(TOWER.x, TOWER.z, letter.len + 0.05f, letter.wid + 0.05f, 90f) })
        { float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (var q in pc) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); z0 = Mathf.Min(z0, q.y); z1 = Mathf.Max(z1, q.y); } keep.Add(Rect.MinMaxRect(x0, z0, x1, z1)); }
        sb.AppendLine("desk keep-outs: " + nKeep + " things, " + cells.Count + " arm cells of 3 cm; pile rest centre " + J(restC) + " bottom " + J(restBottom, "F4") + " yaw " + J(restYaw, "F1"));

        // ---- the mail lying about
        var lettersGo = Child(desk.transform, "Letters"); look.deskLetters = lettersGo.transform;
        var placed = new List<Vector2[]>(); var layer = new List<int>(); var topY = new List<float>(); var objs = new List<GameObject>(); var rank = new List<float>();
        int tries = 0;
        while (objs.Count < SCATTER && tries++ < 40000)
        {
            bool isLetter = R() < 0.6f, small = R() < 0.45f; var p = small ? (isLetter ? letterS : paperS) : (isLetter ? letter : paper);
            float x = Mathf.Lerp(DESK_TOP.xMin, DESK_TOP.xMax, R()), z = Mathf.Lerp(DESK_TOP.yMin, DESK_TOP.yMax, R()), yaw = R() * 360f;
            var c = Corners(x, z, p.len, p.wid, yaw); bool ok = true; float by = DESK_Y;
            var probe = new List<Vector2>(c) { new Vector2(x, z) }; for (int i = 0; i < 4; i++) { probe.Add((c[i] + c[(i + 1) % 4]) * 0.5f); probe.Add((c[i] + new Vector2(x, z)) * 0.5f); }
            foreach (var q in probe)
            {
                if (!DESK_TOP.Contains(q) || inArms(q.x, q.y)) { ok = false; break; }
                foreach (var k in keep) if (k.Contains(q)) { ok = false; break; }
                if (!ok) break;
                if (DESK_MAT.Contains(q)) by = MAT_Y;
            }
            if (!ok) continue;
            // a thing narrower than the letter could sit between the probe points: test the rectangles too
            foreach (var k in keep) { var kc = new[] { new Vector2(k.xMax, k.yMax), new Vector2(k.xMax, k.yMin), new Vector2(k.xMin, k.yMin), new Vector2(k.xMin, k.yMax) }; if (Overlap(c, kc)) { ok = false; break; } }
            if (!ok) continue;
            int ly = 1; for (int j = 0; j < placed.Count; j++) if (Overlap(c, placed[j])) { ly = Mathf.Max(ly, layer[j] + 1); by = Mathf.Max(by, topY[j]); }
            if (ly > 3) continue;
            by += 0.0008f;   // on the desk, the mat, or the highest piece under it
            var go = Flat(lettersGo.transform, "Mail", p, rnd.Next(p.mats.Length), x, z, by, yaw);
            placed.Add(c); layer.Add(ly); topY.Add(by + p.thick); objs.Add(go); rank.Add(ly * 10f + R());
        }
        // child 0 leaves last: the bottom layer first in the list, the rest at random
        var order = new List<int>(); for (int i = 0; i < objs.Count; i++) order.Add(i); order.Sort((a, b) => rank[a].CompareTo(rank[b]));
        for (int i = 0; i < order.Count; i++) { objs[order[i]].name = "Mail_" + i.ToString("000"); objs[order[i]].transform.SetSiblingIndex(i); }
        int l2 = 0, l3 = 0; foreach (int ly in layer) { if (ly == 2) l2++; if (ly == 3) l3++; }
        sb.AppendLine("desk mail: " + objs.Count + " pieces after " + tries + " tries (second layer " + l2 + ", third " + l3 + ")");

        // ---- the tall pile (T): dense, each piece on the one below
        var towerGo = Child(desk.transform, "Tower"); look.tower = towerGo.transform; float y = TOWER.y + 0.0005f; int n = 0;
        while (y < TOWER.y + TOWER_H)
        {
            var p = R() < 0.55f ? letter : paper;
            float yaw = 90f + (R() * 2f - 1f) * 3.5f + (n % 11 == 5 ? (R() * 2f - 1f) * 9f : 0f);   // long side along Z: the broad face toward the T camera
            float ts = Mathf.Max(1f, 0.006f / p.thick);   // nothing thinner than 6 mm: the pile reads as letters and stays near 80 pieces
            Flat(towerGo.transform, "Layer_" + n.ToString("000"), p, rnd.Next(p.mats.Length), TOWER.x + (R() * 2f - 1f) * 0.006f, TOWER.z + (R() * 2f - 1f) * 0.008f, y, yaw, ts);
            y += p.thick * ts; n++;
        }
        sb.AppendLine("tall pile: " + n + " pieces, " + J(y - TOWER.y, "F3") + " m at " + J(TOWER));

        // ---- the pick-up pile under the hand letter, dense
        var fill = Child(desk.transform, "PileFill");
        float h0 = restBottom - 0.0002f - MAT_Y; int kf = Mathf.Max(1, Mathf.RoundToInt(h0 / letter.thick)); float each = h0 / kf;
        for (int i = 0; i < kf; i++) Flat(fill.transform, "Pile_" + i, letter, i == kf - 1 ? 0 : rnd.Next(lm.Length), restC.x + (R() * 2f - 1f) * 0.002f, restC.z + (R() * 2f - 1f) * 0.002f, MAT_Y + i * each, restYaw + (R() * 2f - 1f) * 1.2f, each / letter.thick);
        sb.AppendLine("pick-up pile: " + kf + " letters of " + J(each * 1000f, "F2") + " mm from the mat to " + J(restBottom, "F4") + " (the hand letter's underside)");

        // ---- the landed letters
        foreach (var kv in landedPose)
        {
            var go = MeshObj(desk.transform, kv.Key == "Work_A" ? "Landed_Return" : "Landed_Hold", landedMesh, landedMats);
            go.transform.SetPositionAndRotation(kv.Value.Key, kv.Value.Value); go.transform.localScale = landedScale; go.SetActive(false);
            sb.AppendLine(go.name + " at " + J(kv.Value.Key) + ", box centre " + J((kv.Key == "Work_A" ? landA : landB).center));
        }
        // ---- r5, shot 09: the two letters under the hand letter (still copies of it; on only in 09, see F09_A)
        if (landedMesh != null && restH > 0f)
        {
            letterStep = restH;
            for (int k = 0; k < 2; k++)
            {
                var go = MeshObj(desk.transform, k == 0 ? "Stack_A" : "Stack_B", landedMesh, landedMats);
                go.transform.SetPositionAndRotation(restPos + Vector3.up * (restH * (1 - k)), restRot); go.transform.localScale = landedScale; go.SetActive(false);
            }
            sb.AppendLine("09 stack: the hand letter is " + J(restH * 1000f, "F2") + " mm high on the pile; Stack_A one letter above its usual place, Stack_B in it");
        }
        // ---- r8: the stamp marks on the hand letter and on the still copies in the trays
        sb.Append(Marks(arms, desk.transform, landedMesh, strikeL2W, strikePad, strikeLetter));
        desk.SetActive(false);
        return sb.ToString();
    }

    // ================================================================ r8: the stamp marks
    /// <summary>The pose each mark is made in: the clip of the ARM segments that carry it (all of them use one clip).</summary>
    static string MarkClip(int m, out bool mixed)
    {
        string c = null; mixed = false;
        for (int s = 0; s < ARM.Length; s++) if (ARM_MARK[s] == m) { if (c == null) c = ARM[s].clip; else if (c != ARM[s].clip) mixed = true; }
        return c;
    }

    /// <summary>The frames [a, b) where the hand letter carries mark m: in each ARM segment with that mark, from the strike (or
    /// from the segment start, if the clip is already past the strike there) to the frame where the loop starts again and the
    /// hand takes a fresh letter off the pile. Touching spans are joined.</summary>
    public static List<int[]> MarkSpans(int m)
    {
        var l = new List<int[]>();
        if (ARM_MARK.Length != ARM.Length) return l;
        for (int s = 0; s < ARM.Length; s++)
        {
            if (ARM_MARK[s] != m) continue; var g = ARM[s]; var clip = ArmClip(g.clip); if (clip == null) continue;
            float len = clip.length * 30f, strike = g.clip == "Work_A" ? STRIKE_A : STRIKE_B; int on = -1;
            for (int f = g.a; f < g.b; f++)
            {
                float cf = g.f0 + (f - g.a) * g.speed; if (g.loop) cf = Mathf.Repeat(cf, len);
                bool marked = cf >= strike - 0.001f;
                if (marked && on < 0) on = f;
                if (!marked && on >= 0) { l.Add(new[] { on, f }); on = -1; }
            }
            if (on >= 0) l.Add(new[] { on, g.b });
        }
        for (int i = l.Count - 1; i > 0; i--) if (l[i][0] == l[i - 1][1]) { l[i - 1][1] = l[i][1]; l.RemoveAt(i); }
        return l;
    }

    /// <summary>A stamp mark as the pad leaves it on the hand letter: a grid of MARK_CELL squares over the part of the pad's
    /// face that lies on the letter (MARK_INSET in from both), centred there, MARK_H tall (lower if the word is too long for
    /// the width). The letter's top is not flat under it (the envelope flap is a 1.5 mm step, the wax seal stands about 5 mm):
    /// each grid point sits MARK_ABOVE over the highest paper within one cell diagonal of it (read off a 0.5 mm raster of the
    /// letter's top), so no triangle between the points dips under the paper; a triangle that would bridge more than
    /// MARK_BRIDGE (the seal's sides) is left out, as a real pad leaves no ink around a bump. Built in the letter mesh's own
    /// space (l2w = the hand letter visual at the strike), so the same mesh rides on the hand letter and fits any still copy
    /// of it. The words run along world -X (Bodhi's right; he faces -Z) and their top points away from him (-Z): they read
    /// upright from his chair. Normals are the paper's, so the ink is lit as the paper under it.</summary>
    static Mesh MarkMesh(string name, Mesh letterMesh, Matrix4x4 l2w, Bounds pad, Bounds letterB, float aspect, out string note)
    {
        float x0 = Mathf.Max(pad.min.x, letterB.min.x) + MARK_INSET, x1 = Mathf.Min(pad.max.x, letterB.max.x) - MARK_INSET;
        float z0 = Mathf.Max(pad.min.z, letterB.min.z) + MARK_INSET, z1 = Mathf.Min(pad.max.z, letterB.max.z) - MARK_INSET;
        float h = Mathf.Min(MARK_H, z1 - z0), w = h * aspect; if (w > x1 - x0) { w = x1 - x0; h = w / aspect; }
        float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
        int NU = Mathf.Max(2, Mathf.CeilToInt(w / MARK_CELL) + 1), NV = Mathf.Max(2, Mathf.CeilToInt(h / MARK_CELL) + 1);
        float du = w / (NU - 1), dv = h / (NV - 1), R = Mathf.Sqrt(du * du + dv * dv);   // every point of a cell lies within R of all its corners
        // the paper's top on a 0.5 mm raster around the mark: the highest letter triangle over each point, and its normal
        const float PX = 0.0005f; float ox = cx - w * 0.5f - R - PX, oz = cz - h * 0.5f - R - PX;
        int RW = Mathf.CeilToInt((w + 2f * R + 2f * PX) / PX) + 1, RH = Mathf.CeilToInt((h + 2f * R + 2f * PX) / PX) + 1;
        var top = new float[RW * RH]; var nrm = new Vector3[RW * RH]; for (int i = 0; i < top.Length; i++) top[i] = float.NegativeInfinity;
        var mv = letterMesh.vertices; var mt = letterMesh.triangles; var wv = new Vector3[mv.Length];
        for (int i = 0; i < mv.Length; i++) wv[i] = l2w.MultiplyPoint3x4(mv[i]);
        for (int t = 0; t + 2 < mt.Length; t += 3)
        {
            Vector3 a = wv[mt[t]], b = wv[mt[t + 1]], c = wv[mt[t + 2]];
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue;
            int ia = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - ox) / PX)), ib = Mathf.Min(RW - 1, Mathf.CeilToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - ox) / PX));
            int ja = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - oz) / PX)), jb = Mathf.Min(RH - 1, Mathf.CeilToInt((Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - oz) / PX));
            if (ia > ib || ja > jb) continue;
            // r8b: divide by the length here. Vector3.normalized gives (0,0,0) under 1e-5, and the letter's small triangles (the
            // wax seal's, about 3 mm) are under it: those points got a zero normal, the shader made NaN of it, and the camera's bloom
            // spread the NaN as a white glow over the mark (user 11-15 16:07). |cross| >= |d| > 1e-12 here.
            var cr = Vector3.Cross(b - a, c - a); var tn = cr / cr.magnitude; if (tn.y < 0f) tn = -tn;
            for (int j = ja; j <= jb; j++)
                for (int i = ia; i <= ib; i++)
                {
                    float px = ox + i * PX, pz = oz + j * PX;
                    float l1 = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / d, l2 = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / d, l3 = 1f - l1 - l2;
                    if (l1 < -1e-5f || l2 < -1e-5f || l3 < -1e-5f) continue;
                    float y = l1 * a.y + l2 * b.y + l3 * c.y; int k = j * RW + i;
                    if (y > top[k]) { top[k] = y; nrm[k] = tn; }
                }
        }
        // the grid: each point at the highest paper within R of it, lifted MARK_ABOVE
        int rr = Mathf.CeilToInt(R / PX);
        var v = new Vector3[NU * NV]; var n = new Vector3[NU * NV]; var uv = new Vector2[NU * NV]; var env = new float[NU * NV]; var raw = new float[NU * NV]; var hit = new bool[NU * NV];
        var w2l = l2w.inverse; int misses = 0; float yLo = 1e9f, yHi = -1e9f;
        for (int j = 0; j < NV; j++)
            for (int i = 0; i < NU; i++)
            {
                float u = i / (NU - 1f), vv = j / (NV - 1f); int k = j * NU + i;
                float px = cx - (u - 0.5f) * w, pz = cz - (vv - 0.5f) * h;   // u along -X, v along -Z
                uv[k] = new Vector2(u, vv); n[k] = w2l.MultiplyVector(Vector3.up).normalized;
                int ci = Mathf.Clamp(Mathf.RoundToInt((px - ox) / PX), 0, RW - 1), cj = Mathf.Clamp(Mathf.RoundToInt((pz - oz) / PX), 0, RH - 1);
                float r0 = top[cj * RW + ci]; if (float.IsNegativeInfinity(r0)) { misses++; continue; }
                float e = r0;
                for (int dj = -rr; dj <= rr; dj++)
                    for (int di = -rr; di <= rr; di++)
                    {
                        int qi = ci + di, qj = cj + dj; if (qi < 0 || qj < 0 || qi >= RW || qj >= RH) continue;
                        float qx = ox + qi * PX - px, qz = oz + qj * PX - pz; if (qx * qx + qz * qz > R * R) continue;
                        float tq = top[qj * RW + qi]; if (tq > e) e = tq;
                    }
                hit[k] = true; env[k] = e; raw[k] = r0; yLo = Mathf.Min(yLo, r0); yHi = Mathf.Max(yHi, r0);
                v[k] = w2l.MultiplyPoint3x4(new Vector3(px, e + MARK_ABOVE, pz));
                var nl = w2l.MultiplyVector(nrm[cj * RW + ci]); if (nl.sqrMagnitude > 1e-24f) n[k] = nl / nl.magnitude;   // else the letter's up from above
            }
        var tris = new List<int>(); int bridged = 0; float lift = 0f;
        for (int j = 0; j + 1 < NV; j++)
            for (int i = 0; i + 1 < NU; i++)
            {
                int a = j * NU + i, b = a + 1, c = a + NU, d = c + 1;   // seen from above: b top left, a top right, d bottom left, c bottom right
                if (!(hit[a] && hit[b] && hit[c] && hit[d])) continue;
                foreach (var tr in new[] { new[] { b, a, c }, new[] { b, c, d } })
                {
                    float eMax = Mathf.Max(env[tr[0]], Mathf.Max(env[tr[1]], env[tr[2]])), rMin = Mathf.Min(raw[tr[0]], Mathf.Min(raw[tr[1]], raw[tr[2]]));
                    if (eMax - rMin > MARK_BRIDGE) { bridged++; continue; }
                    lift = Mathf.Max(lift, eMax - rMin); tris.Add(tr[0]); tris.Add(tr[1]); tris.Add(tr[2]);
                }
            }
        // the points off the letter are in no triangle: put them on the grid at the paper's height so the bounds stay the mark's
        for (int k = 0; k < v.Length; k++) if (!hit[k]) { int i = k % NU, j = k / NU; v[k] = w2l.MultiplyPoint3x4(new Vector3(cx - (i / (NU - 1f) - 0.5f) * w, yLo + MARK_ABOVE, cz - (j / (NV - 1f) - 0.5f) * h)); }
        var mesh = new Mesh(); mesh.name = name; mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
        note = name + ": " + J(w * 100f, "F1") + " x " + J(h * 100f, "F1") + " cm at x " + J(cx, "F3") + " z " + J(cz, "F3") + " (pad centre x " + J(pad.center.x, "F3") + " z " + J(pad.center.z, "F3")
            + "), grid " + NU + " x " + NV + ", paper under it " + J(yLo * 1000f, "F1") + "-" + J(yHi * 1000f, "F1") + " mm, " + misses + " points off the letter, " + tris.Count / 3
            + " triangles, " + bridged + " left out over the seal's sides, at most " + J(lift * 1000f, "F1") + " mm over the lowest paper of a kept triangle";
        return mesh;
    }

    /// <summary>The mark's texture with its import settings (sRGB, alpha as transparency, mipmaps, clamp, NPOT kept).</summary>
    static Texture2D MarkTexture(string name)
    {
        string p = MARK_TEX + name + ".png"; var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti == null) return null;
        bool ch = false;
        if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; ch = true; }
        if (!ti.sRGBTexture) { ti.sRGBTexture = true; ch = true; }
        if (ti.alphaSource != TextureImporterAlphaSource.FromInput) { ti.alphaSource = TextureImporterAlphaSource.FromInput; ch = true; }
        if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; ch = true; }
        if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; ch = true; }
        if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; ch = true; }
        if (ti.filterMode != FilterMode.Trilinear) { ti.filterMode = FilterMode.Trilinear; ch = true; }
        if (ti.anisoLevel != 8) { ti.anisoLevel = 8; ch = true; }
        if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; ch = true; }
        if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; ch = true; }
        if (ch) ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    /// <summary>URP Lit, transparent (alpha blended, no depth writes, no shadows), the mark as base map, matte (no specular).</summary>
    static Material MarkMaterial(string name, Texture2D tex)
    {
        string path = MARK_MAT + name + ".mat"; var shader = Shader.Find("Universal Render Pipeline/Lit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.SetTexture("_BaseMap", tex); m.SetTexture("_MainTex", tex); m.SetColor("_BaseColor", Color.white); m.SetColor("_Color", Color.white);
        // r8b (user 11-15 16:00: the marks glowed): ink is matte. No specular, no reflections, and no "preserve specular"
        // (it premultiplies, SrcBlend One, so the lamp's highlight was added over the whole quad, transparent parts too).
        m.SetFloat("_Smoothness", 0f); m.SetFloat("_Metallic", 0f);
        m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.SetFloat("_BlendModePreserveSpecular", 0f);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_AlphaClip", 0f); m.SetFloat("_Cull", 2f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_CastShadows", 0f); m.SetFloat("_ReceiveShadows", 1f);
        m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.DisableKeyword("_ALPHAMODULATE_ON");
        m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>r8: one mark object per word under the hand letter's visual (off; the Timeline turns it on, MarkSpans) and the
    /// tray's word under each still copy (Landed_Return: Return, Landed_Hold: Hold; always on). The meshes are saved to
    /// Props/SM_StampMark_*.asset (the same asset is filled again on a rebuild, so its GUID stays).</summary>
    static string Marks(GameObject arms, Transform desk, Mesh letterMesh, Dictionary<string, Matrix4x4> l2w, Dictionary<string, Bounds> pad, Dictionary<string, Bounds> letterB)
    {
        var sb = new StringBuilder();
        if (ARM_MARK.Length != ARM.Length) return "STAMP MARKS: ARM_MARK has " + ARM_MARK.Length + " entries, ARM " + ARM.Length + "\n";
        Transform hl = null; foreach (var t in arms.GetComponentsInChildren<Transform>(true)) if (t.name == "HandLetter") hl = t;
        var vis = hl != null && hl.childCount > 0 ? hl.GetChild(0) : null;
        if (vis == null || letterMesh == null) return "STAMP MARKS: no hand letter visual or mesh\n";
        for (int m = 0; m < MARK.Length; m++)
        {
            bool mixed; string clip = MarkClip(m, out mixed);
            if (clip == null) { sb.AppendLine("stamp mark " + MARK[m] + ": no segment carries it"); continue; }
            if (mixed) sb.AppendLine("stamp mark " + MARK[m] + ": WARNING its segments use both clips, made in the " + clip + " pose");
            if (!l2w.ContainsKey(clip)) { sb.AppendLine("stamp mark " + MARK[m] + ": no strike pose for " + clip + " (Ink_Pad not found?)"); continue; }
            var tex = MarkTexture(MARK[m]); if (tex == null) { sb.AppendLine("stamp mark " + MARK[m] + ": no texture " + MARK_TEX + MARK[m] + ".png"); continue; }
            string note; var fresh = MarkMesh("SM_StampMark_" + MARK[m], letterMesh, l2w[clip], pad[clip], letterB[clip], tex.width / (float)tex.height, out note);
            string mp = MARK_MESH + MARK[m] + ".asset"; var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
            if (mesh == null) { AssetDatabase.CreateAsset(fresh, mp); mesh = fresh; }
            else { FillMesh(mesh, fresh, "SM_StampMark_" + MARK[m]); UnityEngine.Object.DestroyImmediate(fresh); }
            var mat = MarkMaterial(MARK[m], tex);
            var parents = new List<Transform> { vis };
            if (m == 2) { var t = desk.Find("Landed_Return"); if (t != null) parents.Add(t); }
            if (m == 1) { var t = desk.Find("Landed_Hold"); if (t != null) parents.Add(t); }
            foreach (var p in parents)
            {
                var go = MeshObj(p, "Mark_" + MARK[m], mesh, new[] { mat }); go.layer = p.gameObject.layer;
                var r = go.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = true;
                go.SetActive(p != vis);
            }
            sb.AppendLine("stamp mark " + note + " (" + clip + " f" + (clip == "Work_A" ? STRIKE_A : STRIKE_B) + "; on the hand letter" + (parents.Count > 1 ? " and " + parents[1].name : "") + ")");
        }
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    /// <summary>Fills a saved mesh asset in place from a new one (same GUID, so every scene object using it follows), with the
    /// bounds recalculated (EditorUtility.CopySerialized left the r8 assets with empty bounds).</summary>
    static void FillMesh(Mesh dst, Mesh src, string name)
    {
        dst.Clear(); dst.name = name; dst.indexFormat = src.indexFormat;
        dst.vertices = src.vertices; dst.normals = src.normals; dst.uv = src.uv; dst.SetTriangles(src.triangles, 0);
        dst.RecalculateBounds(); EditorUtility.SetDirty(dst);
    }

    /// <summary>r8b: the four mark meshes again, alone. The strike poses come from a hidden copy of the arms prefab at the place
    /// Scene() puts the arms (ARMS_POS, yaw 180, scale 1), sampled in the same order DeskThings samples them; MarkMesh() is the
    /// same, so this gives what a full Scene() would. The assets are filled in place, so animate3, animate4 and anything else
    /// that uses them follow without a rebuild; no scene object is touched. Reports per mark how far the kept vertices moved
    /// (0 expected: only normals and bounds change), the normals that were broken and are now, and the bounds.</summary>
    public static string RefillMarkMeshes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "stop Play first";
        var sb = new StringBuilder();
        var armsPf = AssetDatabase.LoadAssetAtPath<GameObject>(ARMS); if (armsPf == null) return "missing " + ARMS;
        var tmp = (GameObject)UnityEngine.Object.Instantiate(armsPf); tmp.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            tmp.transform.SetPositionAndRotation(ARMS_POS, Quaternion.Euler(0, 180, 0)); tmp.transform.localScale = Vector3.one;
            Transform tHandLetter = null; Renderer tPad = null;
            foreach (var t in tmp.GetComponentsInChildren<Transform>(true)) { if (t.name == "HandLetter") tHandLetter = t; if (t.name == "Ink_Pad" && t.parent != null && t.parent.name == "HandStamp") tPad = t.GetComponent<Renderer>(); }
            var vr = tHandLetter != null ? tHandLetter.GetComponentInChildren<MeshRenderer>(true) : null;
            if (vr == null || tPad == null) return "the hand letter or HandStamp/Ink_Pad is missing in " + ARMS;
            var letterMesh = vr.GetComponent<MeshFilter>().sharedMesh;
            var l2w = new Dictionary<string, Matrix4x4>(); var pad = new Dictionary<string, Bounds>(); var letterB = new Dictionary<string, Bounds>();
            foreach (string cn in new[] { "PickStamp", "Work_A", "Work_B", "Sip" })
            {
                var clip = ArmClip(cn); if (clip == null) return "missing arm clip " + cn;
                int nf = Mathf.RoundToInt(clip.length * 30f);
                for (int f = 0; f <= nf; f++)
                {
                    clip.SampleAnimation(tmp, f / 30f);
                    if ((cn == "Work_A" && f == STRIKE_A) || (cn == "Work_B" && f == STRIKE_B)) { l2w[cn] = vr.transform.localToWorldMatrix; pad[cn] = tPad.bounds; letterB[cn] = vr.bounds; }
                }
            }
            for (int m = 0; m < MARK.Length; m++)
            {
                bool mixed; string clip = MarkClip(m, out mixed);
                if (clip == null || !l2w.ContainsKey(clip)) { sb.AppendLine(MARK[m] + ": no strike pose"); continue; }
                var tex = MarkTexture(MARK[m]); if (tex == null) { sb.AppendLine(MARK[m] + ": no texture"); continue; }
                string note; var fresh = MarkMesh("SM_StampMark_" + MARK[m], letterMesh, l2w[clip], pad[clip], letterB[clip], tex.width / (float)tex.height, out note);
                string mp = MARK_MESH + MARK[m] + ".asset"; var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
                if (mesh == null) { sb.AppendLine(MARK[m] + ": no saved mesh " + mp + " (run Scene())"); UnityEngine.Object.DestroyImmediate(fresh); continue; }
                // before: the saved mesh; after: the new one. Kept vertices = those in a triangle.
                var ov = mesh.vertices; var on = mesh.normals; var ot = mesh.triangles; var nv = fresh.vertices; var nn = fresh.normals; var nt = fresh.triangles;
                bool sameTris = ot.Length == nt.Length; if (sameTris) for (int i = 0; i < ot.Length; i++) if (ot[i] != nt[i]) { sameTris = false; break; }
                var used = new bool[nv.Length]; foreach (int i in nt) used[i] = true;
                float move = 0f, turn = 0f; int badBefore = 0, badAfter = 0, usedBadBefore = 0;
                for (int i = 0; i < nv.Length; i++)
                {
                    bool ob = i >= on.Length || !(on[i].sqrMagnitude > 0.25f), nb = !(nn[i].sqrMagnitude > 0.25f) || float.IsNaN(nn[i].x + nn[i].y + nn[i].z);
                    if (ob) badBefore++; if (nb) badAfter++; if (ob && used[i]) usedBadBefore++;
                    if (used[i] && i < ov.Length) { move = Mathf.Max(move, (nv[i] - ov[i]).magnitude); if (!ob) turn = Mathf.Max(turn, Vector3.Angle(on[i], nn[i])); }
                }
                var oldB = mesh.bounds;
                FillMesh(mesh, fresh, "SM_StampMark_" + MARK[m]); UnityEngine.Object.DestroyImmediate(fresh);
                sb.AppendLine(MARK[m] + ": vertices " + nv.Length + ", triangles " + nt.Length / 3 + (sameTris ? " (same as before)" : " (CHANGED)") + ", kept vertices moved at most " + J(move * 1000f, "F4")
                    + " mm, zero normals before " + badBefore + " (" + usedBadBefore + " in triangles), after " + badAfter + ", other normals turned at most " + J(turn, "F4")
                    + " deg; bounds before " + J(oldB.size * 1000f) + " mm, after centre " + J(mesh.bounds.center) + " size " + J(mesh.bounds.size * 1000f) + " mm");
            }
            AssetDatabase.SaveAssets();
        }
        finally { UnityEngine.Object.DestroyImmediate(tmp); }
        return sb.ToString();
    }

    /// <summary>C2: the cart's load, the team's own mail prefabs (user: Envelope_1, Mail_Stack_2, Mail_Stack_1) stacked on both
    /// trays. Under Cart/Load, in world metres from the cart's origin (the cart is scaled 1.083).</summary>
    static string CartLoad(GameObject cart, UnityEngine.SceneManagement.Scene scene)
    {
        var rnd = new System.Random(SEED + 7); Func<float> R = () => (float)rnd.NextDouble();
        var load = Child(cart.transform, "Load"); load.transform.localScale = Vector3.one / CART_S;
        var pfs = new[] { AssetDatabase.LoadAssetAtPath<GameObject>(MAIL_PREFABS + "Mail_Stack_2.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>(MAIL_PREFABS + "Mail_Stack_1.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>(MAIL_PREFABS + "Envelope_1.prefab") };
        foreach (var p in pfs) if (p == null) return "cart load: a mail prefab is missing under " + MAIL_PREFABS + "\n";
        int count = 0;
        Func<GameObject, float, float, float, float, float, float> put = (pf, x, z, yBottom, yaw, s) =>
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, scene); go.transform.SetParent(load.transform, false);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * pf.transform.localRotation; go.transform.localScale = pf.transform.localScale * s; go.transform.localPosition = Vector3.zero;
            bool any = false; var b = new Bounds();
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            // (the cart sits at its build pose, unrotated in X and Z: world offsets are the load's local offsets)
            var want = cart.transform.TransformPoint(new Vector3(x, yBottom, z) / CART_S);
            go.transform.position += new Vector3(want.x - b.center.x, want.y - b.min.y, want.z - b.center.z);
            count++; return b.size.y;
        };
        // the cart's own axes at the build pose: X across (1.19 m), Z front to back (0.73 m); trays' tops at 0.939 and 0.225 m
        foreach (float tray in new[] { 0.939f, 0.225f })
            foreach (float cx in new[] { -0.34f, 0f, 0.34f })
                foreach (float cz in new[] { -0.125f, 0.125f })
                {
                    int high = tray > 0.5f ? 3 + rnd.Next(2) : 2 + rnd.Next(2); float y = tray + 0.002f;
                    for (int i = 0; i < high; i++) y += put(pfs[rnd.Next(2)], cx + (R() * 2f - 1f) * 0.012f, cz + (R() * 2f - 1f) * 0.01f, y, (R() * 2f - 1f) * 7f + (R() < 0.5f ? 0f : 180f), 1.0f + R() * 0.12f);
                    if (tray > 0.5f && R() < 0.8f) put(pfs[2], cx + (R() * 2f - 1f) * 0.03f, cz + (R() * 2f - 1f) * 0.02f, y, (R() * 2f - 1f) * 25f, 0.80f);
                }
        load.SetActive(false);
        return "cart load: " + count + " mail prefabs (Mail_Stack_2, Mail_Stack_1, Envelope_1) on both trays\n";
    }

    static Sprite WhiteSprite()
    {
        string path = DIR + "Props/T_Anim01_White.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false); var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255); tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(System.IO.Path.GetFullPath(path), tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path); imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.spritePixelsPerUnit = 4; imp.filterMode = FilterMode.Bilinear; imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ================================================================ timeline
    /// <summary>Places a clip on [a, b) seconds so that its end never passes b: a/30 + (b - a)/30 can land one rounding step
    /// after b/30, and then the clip and the next one overlap by ~1e-15 s, Timeline makes a blend of them, and the next
    /// clip's first frame shows the old clip (found 11-13 18:20: the 07a strike at 12.2 s showed Work_B, stamp 64 mm up).</summary>
    static void Span(TimelineClip c, double a, double b)
    {
        c.start = a; double d = b - a;
        while (a + d > b) d -= 1e-12;
        c.duration = d;
    }

    public static string Timeline()
    {
        if (EditorApplication.isPlaying) return "stop Play first";
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != SCENE) return "open " + SCENE + " first (Scene())";
        var sb = new StringBuilder();
        var pd = Find(DIRECTOR).GetComponent<PlayableDirector>(); var root = Find(ROOT); var canvas = Find(CANVAS).transform;
        var tl = AssetDatabase.LoadAssetAtPath<TimelineAsset>(TL);
        if (tl == null) { tl = ScriptableObject.CreateInstance<TimelineAsset>(); AssetDatabase.CreateAsset(tl, TL); }
        foreach (var t in new List<TrackAsset>(tl.GetRootTracks())) tl.DeleteTrack(t);
        tl.editorSettings.frameRate = 30; tl.durationMode = TimelineAsset.DurationMode.FixedLength; tl.fixedDuration = FRAMES / 30.0;
        pd.playableAsset = tl; pd.extrapolationMode = DirectorWrapMode.Hold;
        Func<string, CaptionTextTrack> textTrack = n => { var t = tl.CreateTrack<CaptionTextTrack>(null, n); return t; };
        Action<CaptionTextTrack, double, double, string, bool> addText = (t, a, b, x, fade) =>
        {
            var c = t.CreateClip<CaptionTextClip>(); Span(c, a, b); ((CaptionTextClip)c.asset).text = x; c.displayName = x;
            if (fade) { c.easeInDuration = 0.2; c.easeOutDuration = 0.2; }
            EditorUtility.SetDirty(c.asset);
        };

        // ---- review label: the shot name (top bar)
        var label = textTrack("Shot labels (review only)"); pd.SetGenericBinding(label, canvas.Find("ShotLabel").GetComponent<TMP_Text>());
        for (int i = 0; i < SHOT.Length; i++) addText(label, CUT_F[i] / 30.0, CUT_F[i + 1] / 30.0, SHOT_NAME[i], false);

        // ---- cameras
        var brain = root.transform.Find("Anim01_Camera").GetComponent<CinemachineBrain>();
        var camTrack = tl.CreateTrack<CinemachineTrack>(null, "Cameras: " + CAMS.Length + " cameras, " + (SHOT.Length - 1) + " cuts (Cinemachine)"); pd.SetGenericBinding(camTrack, brain);
        for (int i = 0; i < SHOT.Length; i++)
        {
            var cam = CAMS[SHOT_CAM[i]];
            var c = camTrack.CreateClip<CinemachineShot>(); Span(c, CUT_F[i] / 30.0, CUT_F[i + 1] / 30.0); c.displayName = SHOT[i] + " " + cam.id;
            var shot = (CinemachineShot)c.asset; shot.DisplayName = c.displayName; shot.VirtualCamera.exposedName = "anim01_cam_" + SHOT[i];
            pd.SetReferenceValue(shot.VirtualCamera.exposedName, Find("CM_A01_" + cam.id).GetComponent<CinemachineCamera>()); EditorUtility.SetDirty(shot);
        }

        // ---- stage: camera moves, the cup, the cart and its pusher, the time of day, the mail on the desk
        var stage = tl.CreateTrack<AnimationTrack>(null, "Stage: camera moves, cup (02), cart and pusher paths, time of day, desk mail (one clip)"); pd.SetGenericBinding(stage, root.GetComponent<Animator>());
        var stageClip = NewClip(STAGE_CLIP); WriteStage(stageClip);
        var sc = stage.CreateClip(stageClip); sc.start = 0; sc.duration = FRAMES / 30.0; sc.displayName = "Stage keys (whole scene)"; ((AnimationPlayableAsset)sc.asset).removeStartOffset = false;

        // ---- Bodhi's arms: one clip per shot, both arms on the same frame
        var arms = root.transform.Find("BodhiArms").gameObject;
        var armTrack = tl.CreateTrack<AnimationTrack>(null, "Bodhi's arms (PF_Bodhi_FPArms_Anim01): one loop clip per shot"); pd.SetGenericBinding(armTrack, arms.GetComponent<Animator>());
        foreach (var s in ARM)
        {
            var clip = ArmClip(s.clip); if (clip == null) return "missing arm clip " + s.clip;
            var c = armTrack.CreateClip(clip); Span(c, s.a / 30.0, s.b / 30.0); c.timeScale = s.speed; c.clipIn = s.f0 / 30.0;
            c.displayName = s.clip + (s.speed != 1f ? " x" + s.speed.ToString("0.##", Inv) : "") + " from f" + s.f0.ToString("0.#", Inv);
            var ap = (AnimationPlayableAsset)c.asset; ap.removeStartOffset = false; ap.loop = s.loop ? AnimationPlayableAsset.LoopMode.On : AnimationPlayableAsset.LoopMode.Off;
        }
        var armOn = tl.CreateTrack<ActivationTrack>(null, "Bodhi's arms on (only where the desk is in frame)"); pd.SetGenericBinding(armOn, arms); armOn.postPlaybackState = ActivationTrack.PostPlaybackState.Revert;
        for (int i = 0; i + 1 < ARMS_ON.Length; i += 2)
        { var ao = armOn.CreateDefaultClip(); Span(ao, ARMS_ON[i] / 30.0, ARMS_ON[i + 1] / 30.0); ao.displayName = SHOT[ShotAt(ARMS_ON[i] / 30.0)] + "-" + SHOT[ShotAt((ARMS_ON[i + 1] - 1) / 30.0)]; }
        // ---- 05: the Return tray's top paper is off while the lens sits in its place
        var paper = Path(TRAY_TOP_PAPER);
        if (paper != null)
        {
            var pt = tl.CreateTrack<ActivationTrack>(null, "05: the tray's top paper off (the lens is there)"); pd.SetGenericBinding(pt, paper.gameObject); pt.postPlaybackState = ActivationTrack.PostPlaybackState.Revert;
            var p1 = pt.CreateDefaultClip(); Span(p1, 0, F_05A / 30.0); p1.displayName = "on";
            var p2 = pt.CreateDefaultClip(); Span(p2, F_05B / 30.0, FRAMES / 30.0); p2.displayName = "on";
        }
        else sb.AppendLine("tray top paper not found: " + TRAY_TOP_PAPER);
        sb.Append("arm clips:"); foreach (var n in new[] { "PickStamp", "Work_A", "Work_B", "Sip" }) { var c = ArmClip(n); sb.Append(" " + n + " " + (c != null ? J(c.length, "F3") + " s" : "MISSING")); } sb.AppendLine();

        // ---- the tossed letters stay in their trays: still copies at the landing poses (Return's is off in 05: the lens is there)
        Action<string, string, double[]> onTrack = (name, path, spans) =>
        {
            var t = root.transform.Find(path); if (t == null) { sb.AppendLine("not found for an activation track: " + path); return; }
            var tr = tl.CreateTrack<ActivationTrack>(null, name); pd.SetGenericBinding(tr, t.gameObject); tr.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;
            for (int i = 0; i + 1 < spans.Length; i += 2) { var c = tr.CreateDefaultClip(); Span(c, spans[i], spans[i + 1]); c.displayName = "on"; }
        };
        onTrack("The letter that landed in Return stays (off in 05)", "Desk/Landed_Return", new[] { LANDED_RETURN_F / 30.0, F_05A / 30.0, F_05B / 30.0, FRAMES / 30.0 });
        onTrack("The letter that landed in Hold stays", "Desk/Landed_Hold", new[] { LANDED_HOLD_F / 30.0, FRAMES / 30.0 });
        // ---- r5, shot 09: three letters lie on the pile and are taken one by one (no refill)
        onTrack("09: the second of the three letters (the hand letter from the second loop on)", "Desk/Stack_A", new[] { F09_A / 30.0, F09_B / 30.0 });
        onTrack("09: the third of the three letters (the hand letter in the third loop); 11: the next letter while the hand letter is away", "Desk/Stack_B",
            new[] { F09_A / 30.0, F09_C / 30.0, CUT_F[SHOT.Length - 1] / 30.0, F11_BACK / 30.0, F11_LIFT / 30.0, FRAMES / 30.0 });
        {
            Transform hl = null; foreach (var t in arms.GetComponentsInChildren<Transform>(true)) if (t.name == "HandLetter") hl = t;
            var vis = hl != null && hl.childCount > 0 ? hl.GetChild(0).gameObject : null;
            if (vis == null) sb.AppendLine("hand letter visual not found: it stays drawn after its landings in 09");
            else
            {
                var tr = tl.CreateTrack<ActivationTrack>(null, "09: the hand letter is not drawn from its landing to the next loop (the tray's still copy shows there)");
                pd.SetGenericBinding(tr, vis); tr.postPlaybackState = ActivationTrack.PostPlaybackState.Active;
                foreach (var sp in new[] { new[] { 0, F09_LAND1 }, new[] { F09_B, F09_LAND2 }, new[] { F09_C, FRAMES } }) { var c = tr.CreateDefaultClip(); Span(c, sp[0] / 30.0, sp[1] / 30.0); c.displayName = "drawn"; }
            }
        }
        // ---- r8: the stamp marks on the hand letter, each on from a strike to the end of that loop (MarkSpans)
        {
            Transform mkHl = null; foreach (var mkT in arms.GetComponentsInChildren<Transform>(true)) if (mkT.name == "HandLetter") mkHl = mkT;
            var mkVis = mkHl != null && mkHl.childCount > 0 ? mkHl.GetChild(0) : null;
            if (ARM_MARK.Length != ARM.Length) sb.AppendLine("STAMP MARKS: ARM_MARK has " + ARM_MARK.Length + " entries, ARM " + ARM.Length);
            else for (int mkI = 0; mkI < MARK.Length; mkI++)
            {
                var mkObj = mkVis != null ? mkVis.Find("Mark_" + MARK[mkI]) : null; var mkSpans = MarkSpans(mkI);
                if (mkObj == null) { if (mkSpans.Count > 0) sb.AppendLine("stamp mark " + MARK[mkI] + " is not on the hand letter (Scene() first)"); continue; }
                var mkTrack = tl.CreateTrack<ActivationTrack>(null, "r8: the " + MARK[mkI].ToUpperInvariant() + " stamp mark on the hand letter (from the strike to the loop's end)");
                pd.SetGenericBinding(mkTrack, mkObj.gameObject); mkTrack.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;
                var mkFrames = new StringBuilder();
                foreach (var mkSp in mkSpans) { var mkClip = mkTrack.CreateDefaultClip(); Span(mkClip, mkSp[0] / 30.0, mkSp[1] / 30.0); mkClip.displayName = MARK[mkI]; mkFrames.Append(" " + mkSp[0] + "-" + mkSp[1]); }
                sb.AppendLine("stamp mark " + MARK[mkI] + " on the hand letter, frames" + mkFrames);
            }
        }

        // ---- C1 and C2: the cart and its pusher (Synty's walk in place slowed to the cart's speed; the path is on the stage clip)
        var walk = LoadClip(WALK, "A_Walk_F_Masc"); if (walk == null) return "missing walk clip " + WALK;
        {
            var carrier = root.transform.Find("Walkers/Pusher").gameObject; var an = carrier.GetComponentInChildren<Animator>(true);
            var at = tl.CreateTrack<AnimationTrack>(null, "Pusher: walk in place (C1 empty cart in, C2 full cart out)");
            at.trackOffset = TrackOffset.ApplyTransformOffsets; at.position = Vector3.zero; at.rotation = Quaternion.identity; pd.SetGenericBinding(at, an);
            foreach (var w in new[] { new[] { T_C1, T_03, C1_V }, new[] { T_C2, T_W, C2_V } })
            {
                var wc = at.CreateClip(walk); Span(wc, Snap(w[0]), Snap(w[1])); wc.timeScale = w[2] / walkV; wc.displayName = "walk x" + (w[2] / walkV).ToString("0.##", Inv);
                var ap = (AnimationPlayableAsset)wc.asset; ap.removeStartOffset = true; ap.applyFootIK = true; ap.loop = AnimationPlayableAsset.LoopMode.On;
            }
        }
        onTrack("Pusher on (C1, C2)", "Walkers/Pusher", new[] { Snap(T_C1), Snap(T_03), Snap(T_C2), Snap(T_W) });
        onTrack("Cart on (C1, C2)", "Cart", new[] { Snap(T_C1), Snap(T_03), Snap(T_C2), Snap(T_W) });
        onTrack("Cart's load on (C2)", "Cart/Load", new[] { Snap(T_C2), Snap(T_W) });

        // ---- captions: time cards (0.2 s fades), sound captions on two lines (a sound goes on the first free line)
        var timeTrack = textTrack("Time cards (fade 0.2 s)"); timeTrack.fade = true; pd.SetGenericBinding(timeTrack, canvas.Find("TimeCard").GetComponent<TMP_Text>());
        foreach (var k in TIME_CARDS) addText(timeTrack, Snap(k.a), Snap(k.b), k.text, true);
        var lines = new CaptionTextTrack[2]; var free = new double[] { -1, -1 };
        for (int i = 0; i < 2; i++) { lines[i] = textTrack("Sound captions, line " + (i + 1) + " (where the sounds go)"); pd.SetGenericBinding(lines[i], canvas.Find("Sound_" + (i + 1)).GetComponent<TMP_Text>()); }
        var order = new List<Cap>(SOUNDS); order.Sort((x, y) => x.a.CompareTo(y.a));
        foreach (var k in order)
        {
            double a = Snap(k.a), b = Snap(k.b);
            int ln = a >= free[0] - 1e-4 ? 0 : a >= free[1] - 1e-4 ? 1 : -1;
            if (ln < 0) { sb.AppendLine("NO FREE CAPTION LINE for " + k.text + " at " + k.a.ToString("F2", Inv)); continue; }
            addText(lines[ln], a, b, k.text, false); free[ln] = b;
        }

        sb.AppendLine("clips held past the end: " + HoldPastEnd(tl, FRAMES / 30.0));
        sb.AppendLine(Ch1Sound.Apply("Anim01", tl, pd, root));      // 11-16: the environment sounds (Ch1Sound.cs)
        EditorUtility.SetDirty(tl); EditorUtility.SetDirty(pd); AssetDatabase.SaveAssets();
        // saved switched off, as V01's and V02's roots are: the game flow (or whoever plays it) turns it on. (Until 11-14 it
        // was saved on and only a later V01 / V02 rebuild switched it off; Director() turns it on for the sampling.)
        root.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        sb.AppendLine("saved " + EditorSceneManager.SaveScene(scene));
        foreach (var t in tl.GetRootTracks()) { int n = 0; foreach (var c in t.GetClips()) n++; sb.AppendLine("  [" + t.GetType().Name + "] " + t.name + ": " + n + " clips"); foreach (var ch in t.GetChildTracks()) { int m = 0; foreach (var c in ch.GetClips()) m++; sb.AppendLine("     [" + ch.GetType().Name + "] " + ch.name + ": " + m); } }
        sb.AppendLine("duration " + tl.duration.ToString("F4", Inv) + ", shot times off the 30 fps frames: " + TimesOffFrames());
        return sb.ToString();
    }

    static void WriteStage(AnimationClip clip)
    {
        var w = new Writer();
        foreach (var mv0 in Moves())
        {
            var mv = mv0; var c = CAMS[mv.cam];
            w.Pos("Cameras/CM_A01_" + c.id, t => c.pos + mv.off * (mv.linear ? Mathf.Clamp01((t - mv.a) / (mv.b - mv.a)) : Smooth(mv.a, mv.b, t)));
        }
        // r7: the cup and the crane jump on the time-lapse frames in T and 09 (IsPropStep), as the side stamps do
        Func<int, bool> jump = IsPropStep;
        w.Pos("Props/PR_Cup_Bodhi", CupPos, jump); w.Rot("Props/PR_Cup_Bodhi", t => Quaternion.Euler(0, CupYaw(t), 0), jump);
        w.Pos("Props/PR_Crane", t => { Vector3 p; Quaternion q; CraneAt(t, out p, out q); return p; }, jump);
        w.Rot("Props/PR_Crane", t => { Vector3 p; Quaternion q; CraneAt(t, out p, out q); return q; }, jump);
        w.Pos("Cart", CartPos); w.Rot("Cart", t => Quaternion.Euler(0, CartYaw(t), 0));
        w.Pos("Walkers/Pusher", PusherPos); w.Rot("Walkers/Pusher", t => Quaternion.Euler(0, CartYaw(t), 0));
        // the time of day (steps at the cuts and on the 04 thud; the fast-forward and W move at one speed)
        var lt = typeof(Anim01Look);
        w.Float("Look", lt, "drive", t => 1f, true);
        w.Float("Look", lt, "sunPitch", t => DayAt(t).pitch); w.Float("Look", lt, "sunYaw", t => DayAt(t).yaw); w.Float("Look", lt, "sunIntensity", t => DayAt(t).sun);
        w.Col("Look", lt, "sunColor", t => DayAt(t).col); w.Col("Look", lt, "backdropTint", t => DayAt(t).back);
        w.Float("Look", lt, "hazeAlpha", t => DayAt(t).haze); w.Float("Look", lt, "lampIntensity", t => DayAt(t).lamp); w.Col("Look", lt, "lampColor", t => DayAt(t).lampCol);
        w.Float("Look", lt, "shaftAlpha", t => DayAt(t).shaft); w.Float("Look", lt, "clockMinutes", ClockAt);
        // the mail on the desk and the tall pile (steps), the lamp's bulb
        w.Float("Look", lt, "deskLevel", DeskAt, true); w.Float("Look", lt, "towerLevel", TowerAt, true); w.Float("Look", lt, "bulb", BulbAt, true); w.Float("Look", lt, "stampStep", StampStepAt, true);
        // r5: the arms' lift in 09 (steps on the loop starts), the fade from black
        w.Float("BodhiArms", typeof(Transform), "m_LocalPosition.x", t => ARMS_POS.x, true); w.Float("BodhiArms", typeof(Transform), "m_LocalPosition.y", t => ARMS_POS.y + LiftAt(t), true); w.Float("BodhiArms", typeof(Transform), "m_LocalPosition.z", t => ARMS_POS.z, true);
        w.Float(CANVAS + "/Fade", typeof(Image), "m_Color.a", t => FadeAlpha(1f - t / FADE_IN));
        w.Into(clip);
    }

    /// <summary>Edit mode: scene and Timeline again from the numbers.</summary>
    public static string Rebuild()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlaying) return "busy: compiling " + EditorApplication.isCompiling + ", playing " + EditorApplication.isPlaying;
        string a = Scene(); if (!a.Contains("saved True")) return a;
        return a + "----" + Environment.NewLine + Timeline();
    }

    /// <summary>Reopens animate3 from disk: sampling the Timeline in Edit mode moves the team's sun and the arms.</summary>
    public static string Reload()
    {
        if (EditorApplication.isPlaying) return "stop Play first";
        var s = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        return "reopened " + s.path + ", dirty " + s.isDirty;
    }

    // ================================================================ sampling in Edit mode
    /// <summary>The director, its graph rebuilt with the Anim01 root on: the root is saved off in animate3 (as V01's and
    /// V02's; 11-14 it was found off, and Sheet/Movie drew the room without the hands, the crane, the bars and the light
    /// keys). Sampling does not mark the scene dirty; Sheet and Movie end with Reload().</summary>
    static PlayableDirector Director() { var r = Path(ROOT); if (r != null && !r.gameObject.activeSelf) r.gameObject.SetActive(true); var pd = Find(DIRECTOR).GetComponent<PlayableDirector>(); pd.RebuildGraph(); return pd; }
    static Anim01Look lookCache; static Anim01Pusher[] pusherCache;
    static void PoseAt(PlayableDirector pd, double t)
    {
        pd.time = t; pd.Evaluate();
        if (lookCache == null) { var g = Find("Look"); lookCache = g != null ? g.GetComponent<Anim01Look>() : null; }
        if (lookCache != null) lookCache.Apply();
        // the pusher's hands go on the cart's handle after the walk pose is written (in Play: Anim01Pusher.LateUpdate)
        if (pusherCache == null || pusherCache.Length == 0 || pusherCache[0] == null) { var r = Find(ROOT); pusherCache = r != null ? r.GetComponentsInChildren<Anim01Pusher>(true) : new Anim01Pusher[0]; }
        foreach (var p in pusherCache) if (p != null && p.isActiveAndEnabled) p.Apply(true);
    }
    static List<SkinnedMeshRenderer> Skins() { var root = Find(ROOT); return root != null ? new List<SkinnedMeshRenderer>(root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) : new List<SkinnedMeshRenderer>(); }

    /// <summary>Edit mode: writes the stage clip again from the numbers (after a change that needs no new scene objects).</summary>
    public static string Prepare()
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        WriteStage(AssetDatabase.LoadAssetAtPath<AnimationClip>(STAGE_CLIP)); AssetDatabase.SaveAssets();
        return "stage clip rewritten";
    }

    sealed class Shooter
    {
        public Camera cam; Canvas canvas; CanvasScaler scaler; System.Reflection.MethodInfo handle; GameObject go; bool text; TMP_Text[] texts; Image fade; Material fadeMat;
        public Shooter(bool withText)
        {
            text = withText; var ft = Find(CANVAS).transform.Find("Fade"); fade = ft != null ? ft.GetComponent<Image>() : null;
            var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var mainCam = Camera.main; var cg = Find(CANVAS); canvas = cg.GetComponent<Canvas>(); scaler = cg.GetComponent<CanvasScaler>(); handle = typeof(CanvasScaler).GetMethod("Handle", BF);
            texts = cg.GetComponentsInChildren<TMP_Text>(true);
            go = new GameObject("_tmpAnim01Cam") { hideFlags = HideFlags.HideAndDontSave }; cam = go.AddComponent<Camera>(); cam.CopyFrom(mainCam); cam.enabled = false;
            var uacd = mainCam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (uacd != null) { var d = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); d.renderPostProcessing = uacd.renderPostProcessing; d.antialiasing = uacd.antialiasing; d.antialiasingQuality = uacd.antialiasingQuality; d.renderShadows = uacd.renderShadows; }
            if (text) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; Plane(); } else canvas.enabled = false;
        }
        /// <summary>The bars and the text are drawn on a plane in front of the lens. In Play they are an overlay, over
        /// everything; here the plane sits 2 % behind the near plane, so nothing the lens can show comes in front of it
        /// (user 11-13 20:00: with the plane 30 cm out, hands and stamps nearer than that drew over the bars). planeOverride
        /// puts it somewhere else (Bars() uses 0.3 to show that the check sees the old fault).</summary>
        public float planeOverride = -1f;
        public void Plane() { if (text) canvas.planeDistance = planeOverride > 0f ? planeOverride : cam.nearClipPlane * 1.02f; }
        /// <summary>The text pass's canvas distance: 0.3 m, or farther behind a narrow lens so that the picture there stays at
        /// least 12 cm high (04's 100 mm lens, 13.7 deg, left 7 cm at 0.3 m and TextMeshPro drew filled boxes in r3b, 11-14).</summary>
        float TextPlane() { return Mathf.Min(Mathf.Max(0.3f, 0.06f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)), cam.farClipPlane * 0.5f); }
        public void ToShot(double t)
        {
            var def = CAMS[SHOT_CAM[ShotAt(t)]]; var c = Find("CM_A01_" + def.id).GetComponent<CinemachineCamera>();
            // the near plane from the table: Cinemachine's inspector clamps the lens's to 1 cm (05 needs 3 mm)
            cam.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation); cam.fieldOfView = c.Lens.FieldOfView; cam.nearClipPlane = def.near; Plane();
        }
        /// <summary>Two passes (11-13 21:50, user "the caption font is broken"): the bars are drawn with the picture on a plane
        /// just behind the near plane, so nothing comes in front of them; at that distance (2 cm) the canvas is so small
        /// that TextMeshPro draws filled boxes (fine from 7 cm on), so the text is drawn alone with the canvas 0.3 m out on
        /// a clear background, without post-processing, and laid over the frame.</summary>
        public void Render(RenderTexture rt)
        {
            if (!text) { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; RenderTexture.active = rt; return; }
            var on = new bool[texts.Length]; for (int i = 0; i < texts.Length; i++) { on[i] = texts[i].enabled; texts[i].enabled = false; }
            // the fade is laid over the finished frame (picture, bars and text), as the overlay canvas does in Play
            bool fadeOn = fade != null && fade.enabled; if (fade != null) fade.enabled = false;
            cam.targetTexture = rt; Plane(); handle.Invoke(scaler, null); Canvas.ForceUpdateCanvases();
            cam.Render();
            bool any = false; for (int i = 0; i < texts.Length; i++) { texts[i].enabled = on[i]; any |= on[i] && texts[i].gameObject.activeInHierarchy; }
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
            if (fade != null) { fade.enabled = fadeOn; if (fadeOn && fade.color.a > 0.001f) { if (fadeMat == null) fadeMat = FadeMaterial(); FadeOver(rt, fade.color.a, fadeMat); } }
            cam.targetTexture = null; RenderTexture.active = rt;
        }
        Material over;
        public void Done()
        {
            if (text) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; handle.Invoke(scaler, null); } else canvas.enabled = true;
            if (over != null) UnityEngine.Object.DestroyImmediate(over); if (fadeMat != null) UnityEngine.Object.DestroyImmediate(fadeMat);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
    /// <summary>Black over a whole rendered frame with alpha a (the fades of Anim01 and V01 in the Edit-mode pictures).</summary>
    /// <summary>Every clip that ends with the scene runs on half a second past it (not the texts). The director holds at its
    /// end; on that frame a clip that ends there is already off and what it keyed falls back to the scene's own values
    /// (11-14, Play in animate4: V01's fade to black was gone for one frame before Anim01 began). Returns how many.</summary>
    public static int HoldPastEnd(TimelineAsset tl, double end, double extra = 0.5)
    {
        int n = 0; var todo = new List<TrackAsset>(tl.GetRootTracks());
        for (int i = 0; i < todo.Count; i++)
        {
            var tr = todo[i]; todo.AddRange(tr.GetChildTracks()); if (tr is CaptionTextTrack) continue;
            foreach (var c in tr.GetClips()) if (Math.Abs(c.end - end) < 0.002) { c.duration += extra; n++; }
            EditorUtility.SetDirty(tr);
        }
        return n;
    }
    /// <summary>The black image's alpha for a picture that should look x dark (0 = clear, 1 = black). The project blends in
    /// linear light: alpha 0.5 leaves the picture looking three quarters as bright, so a straight ramp would hold bright
    /// and then drop (Play 11-14). This ramp looks even.</summary>
    public static float FadeAlpha(float x) { return 1f - Mathf.Pow(1f - Mathf.Clamp01(x), 2.2f); }

    public static Material FadeMaterial()
    {
        var m = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always); m.SetInt("_Cull", 0); m.SetInt("_ZWrite", 0);
        return m;
    }
    public static void FadeOver(RenderTexture rt, float a, Material m)
    {
        if (a <= 0.001f || m == null) return;
        RenderTexture.active = rt; GL.PushMatrix(); GL.LoadOrtho(); m.SetPass(0); GL.Begin(GL.QUADS); GL.Color(new Color(0f, 0f, 0f, Mathf.Clamp01(a)));
        GL.Vertex3(0, 0, 0); GL.Vertex3(0, 1, 0); GL.Vertex3(1, 1, 0); GL.Vertex3(1, 0, 0); GL.End(); GL.PopMatrix();
    }

    /// <summary>Contact sheet. times: "1.0,2.5,..."; view: "" = the shot camera, or "x,y,z,ax,ay,az,fov" (game metres), one
    /// for all cells or one per cell separated by ";". Written to docs/status_shots/unity/outName (or a full path).</summary>
    public static string Sheet(string times, string outName, int cols, int cellW, string view = "", bool text = true, bool captions = true)
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        var ts = new List<double>(); foreach (var s in times.Split(',')) if (s.Trim().Length > 0) ts.Add(double.Parse(s.Trim(), Inv));
        var pd = Director(); var skins = Skins(); foreach (var s in skins) s.forceMatrixRecalculationPerRender = true;
        var sh = new Shooter(text);
        var capTexts = Find(CANVAS).GetComponentsInChildren<TMP_Text>(true); if (!captions) foreach (var x in capTexts) x.enabled = false;   // bars only
        int rows = (ts.Count + cols - 1) / cols, cellH = cellW * 9 / 16;
        var rt = new RenderTexture(cellW, cellH, 24); rt.antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
        var sheet = new Texture2D(cellW * cols, cellH * rows, TextureFormat.RGB24, false);
        var fill = new Color[sheet.width * sheet.height]; for (int i = 0; i < fill.Length; i++) fill[i] = Color.black; sheet.SetPixels(fill);
        string[] views = view.Split(';'); var log = new StringBuilder(); var canvas = Find(CANVAS).transform;
        for (int n = 0; n < ts.Count; n++)
        {
            double t = ts[n]; PoseAt(pd, t);
            string vw = (views.Length == ts.Count ? views[n] : views[0]).Trim();
            if (vw.Length > 0) { var fp = vw.Split(','); var fv = new float[7]; for (int i = 0; i < 7; i++) fv[i] = float.Parse(fp[i].Trim(), Inv); sh.cam.transform.position = new Vector3(fv[0], fv[1], fv[2]); sh.cam.transform.LookAt(new Vector3(fv[3], fv[4], fv[5])); sh.cam.fieldOfView = fv[6]; sh.cam.nearClipPlane = 0.02f; sh.Plane(); }
            else sh.ToShot(t);
            sh.Render(rt);
            sheet.ReadPixels(new Rect(0, 0, cellW, cellH), (n % cols) * cellW, (rows - 1 - n / cols) * cellH);
            log.AppendLine(t.ToString("F2", Inv) + " shot " + SHOT[ShotAt(t)] + " " + DayName((float)t) + " '" + canvas.Find("TimeCard").GetComponent<TMP_Text>().text + "' '" + canvas.Find("Sound_1").GetComponent<TMP_Text>().text + "' '" + canvas.Find("Sound_2").GetComponent<TMP_Text>().text + "'");
        }
        RenderTexture.active = null;
        for (int x = 0; x < sheet.width; x++) for (int r = 1; r < rows; r++) sheet.SetPixel(x, r * cellH, Color.white);
        for (int y = 0; y < sheet.height; y++) for (int c = 1; c < cols; c++) sheet.SetPixel(c * cellW, y, Color.white);
        sheet.Apply();
        string path = outName.Contains(":") ? outName : System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../../ImPossible-Characters/docs/status_shots/unity", outName));
        File.WriteAllBytes(path, sheet.EncodeToPNG());
        if (!captions) foreach (var x in capTexts) x.enabled = true;
        sh.Done(); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(sheet);
        foreach (var s in skins) s.forceMatrixRecalculationPerRender = false;
        Reload();   // the sampled state (the root on, the light keys) is not marked dirty: put the scene back
        return "wrote " + path + "\n" + log;
    }

    /// <summary>Renders frames [from, from + count) at 30 fps to dir/f_00000.jpg (the folder is made). Edit mode.</summary>
    public static string Movie(string dir, int from, int count, int width = 1920)
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Directory.CreateDirectory(dir);
        var pd = Director(); var skins = Skins(); foreach (var s in skins) s.forceMatrixRecalculationPerRender = true;
        var sh = new Shooter(true);
        int height = width * 9 / 16;
        var rt = new RenderTexture(width, height, 24); rt.antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        int last = Mathf.Min(from + count, FRAMES), done = 0; string again = "";
        for (int f = from; f < last; f++)
        {
            double t = f / 30.0;
            for (int tries = 0; ; tries++)
            {
                PoseAt(pd, t); sh.ToShot(t); sh.Render(rt);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); RenderTexture.active = null;
                if (BarsBlack(tex) || tries >= 3) { if (tries > 0) again += f + (BarsBlack(tex) ? "" : "!") + " "; break; }
            }
            File.WriteAllBytes(System.IO.Path.Combine(dir, "f_" + f.ToString("00000") + ".jpg"), tex.EncodeToJPG(93));
            done++;
        }
        sh.Done(); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
        foreach (var s in skins) s.forceMatrixRecalculationPerRender = false;
        Reload();   // as Sheet()
        return "frames " + from + ".." + (from + done - 1) + " of " + FRAMES + ", " + sw.ElapsedMilliseconds + " ms, drawn again (no bars the first time; ! = still none): " + (again.Length > 0 ? again.Trim() : "none");
    }

    /// <summary>The letterbox bars are black on every frame of our movies. Now and then the Edit-mode text pass draws a frame
    /// without them (11-14: frames 602 and 1211 of Anim01's r4 movie): Movie() looks at each frame and draws it again.
    /// Samples the top bar on its right (the review labels stand on its left) and the lowest rows (under the subtitles).</summary>
    public static bool BarsBlack(Texture2D tex)
    {
        int w = tex.width, h = tex.height;
        foreach (float x in new[] { 0.55f, 0.7f, 0.85f, 0.95f }) { var c = tex.GetPixel((int)(w * x), h - 5); if (c.r > 0.04f || c.g > 0.04f || c.b > 0.04f) return false; }
        foreach (float x in new[] { 0.05f, 0.3f, 0.7f, 0.95f }) { var c = tex.GetPixel((int)(w * x), 4); if (c.r > 0.04f || c.g > 0.04f || c.b > 0.04f) return false; }
        return true;
    }
    /// <summary>The frames in a folder of Movie() output whose bars are not black.</summary>
    public static string ScanBars(string dir)
    {
        var files = Directory.GetFiles(dir, "f_*.jpg"); Array.Sort(files); var tex = new Texture2D(2, 2, TextureFormat.RGB24, false); var bad = new StringBuilder(); int n = 0;
        foreach (var f in files) { tex.LoadImage(File.ReadAllBytes(f)); if (!BarsBlack(tex)) { bad.Append(System.IO.Path.GetFileNameWithoutExtension(f).Substring(2).TrimStart('0') + " "); n++; } }
        UnityEngine.Object.DestroyImmediate(tex);
        return files.Length + " frames, without black bars " + n + (n > 0 ? ": " + bad.ToString().Trim() : "");
    }

    // ================================================================ checks
    /// <summary>Where Bodhi's missing body would be (game metres; tools/shots/crane01_v2_layout.py bodhi_points("work")).</summary>
    static List<KeyValuePair<string, Vector3>> BodyPoints()
    {
        var L = new List<KeyValuePair<string, Vector3>>(); Action<string, float, float, float> add = (n, x, y, z) => L.Add(new KeyValuePair<string, Vector3>(n, new Vector3(x, y, z)));
        var hc = new Vector3(-1.42f, 1.60f, 3.30f);
        foreach (var d in new[] { new Vector3(1, 0, 0), new Vector3(-1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, -1, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1),
            new Vector3(0.7f, 0.7f, 0), new Vector3(-0.7f, 0.7f, 0), new Vector3(0.7f, -0.7f, 0), new Vector3(-0.7f, -0.7f, 0), new Vector3(0, 0.7f, -0.7f), new Vector3(0, -0.7f, -0.7f) })
            L.Add(new KeyValuePair<string, Vector3>("head", hc + d * 0.12f));
        add("neck", -1.42f, 1.45f, 3.38f); add("chest", -1.42f, 1.20f, 3.50f); add("belly", -1.42f, 0.95f, 3.45f); add("side_R", -1.62f, 1.10f, 3.55f); add("side_L", -1.22f, 1.10f, 3.55f);
        add("hip", -1.42f, 0.681f, 3.5751f); add("chair_back_top", -1.44f, 1.29f, 4.30f);
        foreach (float x in new[] { -1.87f, -1.00f }) foreach (float z in new[] { 3.55f, 4.35f }) add("chair_seat", x, 0.56f, z);
        add("shoulder_R", -1.687f, 1.2706f, 3.4101f); add("shoulder_L", -1.153f, 1.2706f, 3.4101f);
        add("elbow_R", -1.72f, 1.02f, 3.20f); add("elbow_L", -1.12f, 1.02f, 3.20f);
        return L;
    }

    static List<Vector3> WorldVerts(GameObject go)
    {
        var l = new List<Vector3>();
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(false))
        { if (mf.sharedMesh == null || mf.GetComponent<TMP_Text>() != null) continue; var t = mf.transform; foreach (var v in mf.sharedMesh.vertices) l.Add(t.TransformPoint(v)); }
        return l;
    }
    /// <summary>Smallest distance between the parts of a (their own tilted mesh boxes) and the points of b, and between
    /// b's parts' boxes and a's vertices; 0 when a vertex is inside the other's box.</summary>
    static float PartsGap(GameObject a, List<Vector3> bVerts, GameObject b)
    {
        float best = 99f;
        Func<MeshFilter, List<Vector3>, float> toBox = (mf, pts) =>
        {
            var bb = mf.sharedMesh.bounds; var t = mf.transform; float m = 99f;
            foreach (var w in pts)
            {
                var p = t.InverseTransformPoint(w);
                var c = new Vector3(Mathf.Clamp(p.x, bb.min.x, bb.max.x), Mathf.Clamp(p.y, bb.min.y, bb.max.y), Mathf.Clamp(p.z, bb.min.z, bb.max.z));
                m = Mathf.Min(m, (t.TransformPoint(c) - w).magnitude);
            }
            return m;
        };
        var aVerts = WorldVerts(a);
        foreach (var mf in a.GetComponentsInChildren<MeshFilter>(false)) if (mf.sharedMesh != null && mf.GetComponent<TMP_Text>() == null) best = Mathf.Min(best, toBox(mf, bVerts));
        foreach (var mf in b.GetComponentsInChildren<MeshFilter>(false)) if (mf.sharedMesh != null && mf.GetComponent<TMP_Text>() == null) best = Mathf.Min(best, toBox(mf, aVerts));
        return best;
    }

    /// <summary>r7: a mesh's triangles in the world, three points each.</summary>
    static List<Vector3> WorldTris(GameObject go)
    {
        var l = new List<Vector3>(); var mf = go.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return l;
        var M = mf.transform.localToWorldMatrix; var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.triangles;
        for (int i = 0; i < t.Length; i++) l.Add(M.MultiplyPoint3x4(v[t[i]]));
        return l;
    }
    static Bounds VertBox(List<Vector3> pts) { var b = new Bounds(pts.Count > 0 ? pts[0] : Vector3.zero, Vector3.zero); foreach (var p in pts) b.Encapsulate(p); return b; }
    static Vector3 ClosestOnTri(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0f && d2 <= 0f) return a;
        Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0f && d4 <= d3) return b;
        float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) { float v = d1 / (d1 - d3); return a + v * ab; }
        Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0f && d5 <= d6) return c;
        float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) { float w = d2 / (d2 - d6); return a + w * ac; }
        float va = d3 * d6 - d5 * d4; if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) { float w = (d4 - d3) / ((d4 - d3) + (d5 - d6)); return b + w * (c - b); }
        float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
    }
    static float ToTris(Vector3 p, List<Vector3> tris) { float best = 99f; for (int i = 0; i + 2 < tris.Count; i += 3) best = Mathf.Min(best, (p - ClosestOnTri(p, tris[i], tris[i + 1], tris[i + 2])).magnitude); return best; }
    /// <summary>r7: a part (the stamp, the letter) against the crane: the part's vertices to the crane's triangles, and the
    /// crane's vertices to the part's own tilted boxes (0 = a crane vertex inside one). Beyond 5 cm of the crane's vertex box: 5 cm.</summary>
    static float CraneGap(GameObject part, List<Vector3> craneTris, List<Vector3> craneVerts, Bounds craneBox)
    {
        var pv = WorldVerts(part); if (pv.Count == 0) return 99f; var pb = VertBox(pv); var near = craneBox; near.Expand(0.10f);
        if (!near.Intersects(pb)) return 0.05f;
        float best = 0.05f;
        foreach (var p in pv) if (craneBox.SqrDistance(p) < best * best) best = Mathf.Min(best, ToTris(p, craneTris));
        foreach (var mf in part.GetComponentsInChildren<MeshFilter>(false))
        {
            if (mf.sharedMesh == null || mf.GetComponent<TMP_Text>() != null) continue; var bb = mf.sharedMesh.bounds; var t = mf.transform;
            foreach (var w in craneVerts)
            {
                var q = t.InverseTransformPoint(w);
                var c = new Vector3(Mathf.Clamp(q.x, bb.min.x, bb.max.x), Mathf.Clamp(q.y, bb.min.y, bb.max.y), Mathf.Clamp(q.z, bb.min.z, bb.max.z));
                best = Mathf.Min(best, (t.TransformPoint(c) - w).magnitude);
            }
        }
        return best;
    }

    /// <summary>r7: the cup as a solid of revolution: its radius every 2 mm up from its base (game metres), its axis (mesh
    /// space), its base and its lid top over its origin (game metres; the cup only turns about the vertical).</summary>
    static float[] CupProfile(GameObject cup, out Vector3 axisLocal, out float baseOff, out float top)
    {
        var m = cup.GetComponent<MeshFilter>().sharedMesh; float s = cup.transform.lossyScale.y; var bb = m.bounds;
        axisLocal = new Vector3(bb.center.x, 0f, bb.center.z); baseOff = bb.min.y * s; top = bb.max.y * s;
        int n = Mathf.Max(1, Mathf.CeilToInt(bb.size.y * s / 0.002f)); var R = new float[n];
        foreach (var v in m.vertices) { int i = Mathf.Clamp(Mathf.FloorToInt((v.y - bb.min.y) * s / 0.002f), 0, n - 1); R[i] = Mathf.Max(R[i], new Vector2(v.x - bb.center.x, v.z - bb.center.z).magnitude * s); }
        for (int i = 1; i < n; i++) if (R[i] <= 0f) R[i] = R[i - 1];
        return R;
    }
    /// <summary>r7: how far a point is outside the cup's radius at its height (negative = inside); above the lid, from the lid.</summary>
    static float CupGap(Transform cupT, Vector3 axisLocal, float baseOff, float[] R, Vector3 w)
    {
        var a = cupT.TransformPoint(axisLocal); float h = w.y - (cupT.position.y + baseOff), r = new Vector2(w.x - a.x, w.z - a.z).magnitude, H = R.Length * 0.002f;
        if (h > H) { float rl = R[R.Length - 1]; return r <= rl ? h - H : Mathf.Sqrt((r - rl) * (r - rl) + (h - H) * (h - H)); }
        return r - R[Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, h) / 0.002f), 0, R.Length - 1)];
    }

    static Bounds RendBounds(GameObject go, bool skipText = false)
    {
        var rs = go.GetComponentsInChildren<Renderer>(false); bool any = false; var b = new Bounds();
        foreach (var r in rs) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; if (skipText && r.GetComponent<TMP_Text>() != null) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        return b;
    }
    static float BoxGap(Bounds a, Bounds b)
    {
        float dx = Mathf.Max(0f, Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x)), dy = Mathf.Max(0f, Mathf.Max(a.min.y - b.max.y, b.min.y - a.max.y)), dz = Mathf.Max(0f, Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z));
        return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    /// <summary>Smallest distance from the points to the active meshes under a group (each mesh's own tilted box; 0 = inside).</summary>
    static float GroupGap(Transform group, List<Vector3> pts)
    {
        float best = 99f; if (group == null) return best;
        foreach (var mf in group.GetComponentsInChildren<MeshFilter>(false))
        {
            if (mf.sharedMesh == null) continue; var bb = mf.sharedMesh.bounds; var t = mf.transform;
            foreach (var w in pts)
            {
                var q = t.InverseTransformPoint(w);
                var c = new Vector3(Mathf.Clamp(q.x, bb.min.x, bb.max.x), Mathf.Clamp(q.y, bb.min.y, bb.max.y), Mathf.Clamp(q.z, bb.min.z, bb.max.z));
                best = Mathf.Min(best, (t.TransformPoint(c) - w).magnitude);
            }
        }
        return best;
    }
    static int ActiveChildren(Transform g) { int n = 0; if (g != null) foreach (Transform c in g) if (c.gameObject.activeSelf) n++; return n; }

    /// <summary>Measures the whole scene at 30 fps (Edit mode) and writes docs/checks/ingame/anim01_r3_unity.json.</summary>
    public static string Check()
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        var pd = Director(); var tl = (TimelineAsset)pd.playableAsset; var rootT = Find(ROOT).transform;
        // (the game's own arms are also called BodhiArms, under InGameAnimation: take Anim01's)
        var cup = Find("PR_Cup_Bodhi"); var crane = Find("PR_Crane"); var arms = rootT.Find("BodhiArms").gameObject;
        Transform handStamp = null, handLetter = null; Transform[] hands = new Transform[2];
        foreach (var t in arms.GetComponentsInChildren<Transform>(true)) { if (t.name == "HandStamp") handStamp = t; if (t.name == "HandLetter") handLetter = t; if (t.name == "mixamorig:RightHand") hands[0] = t; if (t.name == "mixamorig:LeftHand") hands[1] = t; }
        var fingerTips = new List<Transform>(); foreach (var t in arms.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith("4") || t.name.EndsWith("3")) if (t.name.Contains("Hand")) fingerTips.Add(t);
        var handJoints = new List<Transform>(); foreach (var t in arms.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("mixamorig:") && t.name.Contains("Hand")) handJoints.Add(t);
        var letterVis = handLetter != null ? handLetter.GetComponentInChildren<MeshRenderer>(true) : null;
        var deskLetters = rootT.Find("Desk/Letters"); var tower = rootT.Find("Desk/Tower"); var pileFill = rootT.Find("Desk/PileFill");
        var landedR = rootT.Find("Desk/Landed_Return"); var landedH = rootT.Find("Desk/Landed_Hold");
        // r5: shot 09's three letters and the fade
        var stackA = rootT.Find("Desk/Stack_A"); var stackB = rootT.Find("Desk/Stack_B"); var fadeT = Find(CANVAS).transform.Find("Fade"); var fadeImg = fadeT != null ? fadeT.GetComponent<Image>() : null;
        var s09 = new StringBuilder(); var tops09 = new List<float>(); float prevTop09 = -1f, swapA = -1f, swapB = -1f, swapATurn = -1f, swapBTurn = -1f; int rises09 = 0, drawn09 = 0, hidden09 = 0, stackOnOutside = 0;
        Vector3 rest09 = Vector3.zero; var lift09 = new SortedDictionary<int, float>(); var thud09 = new SortedDictionary<int, float>(); var fadeAt = new SortedDictionary<int, float>(); int fadeFrames = 0;
        // r6: shot 11's next letter (Stack_B) and the last frame's hands (compared with Work_A f0 = V02 01's first frame after the loop)
        int both11 = 0, none11 = 0, next11 = 0; List<Vector3> end11 = null; Vector3 endStamp11 = Vector3.zero; bool endInTray11 = false, endNextOn11 = false;
        var pusher = rootT.Find("Walkers/Pusher"); var pAn = pusher != null ? pusher.GetComponentInChildren<Animator>(true) : null; var push = pusher != null ? pusher.GetComponent<Anim01Pusher>() : null;
        var cart = rootT.Find("Cart"); var load = rootT.Find("Cart/Load");
        var tmpGo = new GameObject("_tmpCheckCam") { hideFlags = HideFlags.HideAndDontSave }; var cam = tmpGo.AddComponent<Camera>(); cam.enabled = false; cam.aspect = 16f / 9f;
        var pts = BodyPoints(); const float BAR = 0.84f;
        var inFrame = new Dictionary<string, int>(); var worstWho = new Dictionary<string, string>(); var elbows = new Dictionary<string, int>();
        Vector3 cupRef = Vector3.zero, craneRef = Vector3.zero; Quaternion cupRefR = Quaternion.identity, craneRefR = Quaternion.identity;
        float cupDrift = 0f, craneDrift = 0f, cupTurn = 0f, craneTurn = 0f; Vector3 cupStart = Vector3.zero, craneStart = Vector3.zero;
        int povFrames = 0; float povOff = 0f, povAng = 0f; var wantPov = Quaternion.LookRotation(WORK_AIM - WORK, Vector3.up);
        // r7: shot 11 against V02 01's first camera (read from V02's bake, as Scene() sets it)
        Vector3 v02Pos; Quaternion v02Rot; float v02Fov; bool v02Cam = V02FirstCam(out v02Pos, out v02Rot, out v02Fov);
        int eveFrames = 0; float eveOff = 0f, eveAng = 0f, eveFov = 0f;
        // r7: the cup and the crane against the plan (CupPos / CupYaw / CraneAt) on every frame, the frames they jump on
        float cupPlanOff = 0f, cupPlanTurn = 0f, cranePlanOff = 0f, cranePlanTurn = 0f; var cupJumpF = new List<int>(); var craneJumpF = new List<int>();
        Vector3 cupPrevP = Vector3.zero, cranePrevP = Vector3.zero; Quaternion cupPrevR = Quaternion.identity, cranePrevR = Quaternion.identity;
        var r7Frames = new StringBuilder(); float craneSupportMin = 99f, craneSupportMax = -99f, craneCupSideMin = 99f, craneSideStampMin = 99f, cupSideStampMin = 99f, craneMailMin = 99f, craneOffLidMax = 0f;
        int craneSideStampF = -1, cupSideStampF = -1, craneCupSideF = -1, craneMailF = -1;
        float cupTop, cupBase; Vector3 cupAxis; var cupR = CupProfile(cup, out cupAxis, out cupBase, out cupTop);
        float stampCraneGap = 99f, stampCupGap = 99f, letterCraneGap = 99f, letterCupGap = 99f, tipCraneGap = 99f, tipCupGap = 99f; int stampGapF = -1, letterGapF = -1, tipGapF = -1;
        float mailGap = 99f, towerGap = 99f; int mailGapF = -1, towerGapF = -1;
        float sideGap = 99f, sideMove = 0f, sideTurn = 0f, sideEnd = 0f; int sideGapF = -1, sideSteps = 0, sidePrev = 0; string sideGapWho = "";
        Vector3[] side0 = null; Quaternion[] sideR0 = null;
        var slide = new SortedDictionary<string, List<float>>(); Vector3? prevFoot = null; int prevWhich = -1; var gripMiss = new SortedDictionary<string, float>(); var wheelLow = new SortedDictionary<string, float>();
        var stampLow = new Dictionary<int, float>(); var armsOnShots = new SortedDictionary<string, int>();
        float pileTop = float.NaN; var deskAtCut = new List<string>(); var towerSteps = new List<int>(); int mailAll = deskLetters != null ? deskLetters.childCount : 0, towerAll = tower != null ? tower.childCount : 0;
        int landedRFrames = 0, landedHFrames = 0, landedRMissing = 0; float landedRGap = float.NaN, landedHGap = float.NaN;
        float wPitchMin = 99f, wPitchMax = -99f, wYawMin = 99f, wYawMax = -99f, prevPitch = 0f, prevYaw = 0f; int wFrames = 0;
        int loadFramesC1 = 0, loadFramesC2 = 0; float bulbOnFrom = -1f, ballLitFrom = -1f; int ballShown = 0, ballFrames = 0;
        const int CUP_STILL_F = 151, SIP_A = 90, SIP_B = 151;   // the cup stands still from the cut out of 02; 02 = the sip
        // 02: the arms against the clip itself (a second instance sampled at the clip's frame) and the cup against the clip's cup path
        var sipClip = ArmClip("Sip"); var sipTmp = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ARMS)); sipTmp.hideFlags = HideFlags.HideAndDontSave;
        sipTmp.transform.SetPositionAndRotation(arms.transform.position, arms.transform.rotation); sipTmp.transform.localScale = arms.transform.lossyScale;
        Transform sipHand = null, deskStamp = null; foreach (var t in sipTmp.GetComponentsInChildren<Transform>(true)) if (t.name == "mixamorig:RightHand") sipHand = t;
        foreach (var t in arms.GetComponentsInChildren<Transform>(true)) if (t.name == "DeskStamp") deskStamp = t;
        float pickStampCrane = 99f; int pickStampCraneF = -1;
        float sipHandOff = 0f, sipCupOff = 0f, sipYawOff = 0f, sipCupTop = 0f; int sipHandF = -1, sipFrames = 0, sipHandStampOn = 0, sipDeskStampOn = 0, sipArmsOff = 0, pickDeskStamp = 0, pickHandStamp = 0;
        for (int f = 0; f < FRAMES; f++)
        {
            double t = f / 30.0; PoseAt(pd, t);
            int s = ShotAt(t); var cdef = CAMS[SHOT_CAM[s]]; var cm = Find("CM_A01_" + cdef.id).GetComponent<CinemachineCamera>();
            cam.transform.SetPositionAndRotation(cm.transform.position, cm.transform.rotation); cam.fieldOfView = cm.Lens.FieldOfView;
            if (SHOT_CAM[s] == 0) { povFrames++; povOff = Mathf.Max(povOff, (cm.transform.position - WORK).magnitude); povAng = Mathf.Max(povAng, Quaternion.Angle(cm.transform.rotation, wantPov)); }
            else if (cdef.id == "POV_Evening")
            {
                // Bodhi's own view again (V02 01's first camera): his missing body is not counted, the camera is matched to V02
                eveFrames++;
                if (v02Cam) { eveOff = Mathf.Max(eveOff, (cm.transform.position - v02Pos).magnitude); eveAng = Mathf.Max(eveAng, Quaternion.Angle(cm.transform.rotation, v02Rot)); eveFov = Mathf.Max(eveFov, Mathf.Abs(cm.Lens.FieldOfView - v02Fov)); }
            }
            else
            {
                string key = SHOT[s]; if (!inFrame.ContainsKey(key)) { inFrame[key] = 0; elbows[key] = 0; worstWho[key] = ""; }
                foreach (var p in pts)
                {
                    var v = cam.WorldToViewportPoint(p.Value); float x = v.x * 2f - 1f, y = v.y * 2f - 1f;
                    if (v.z > 0.02f && Mathf.Abs(x) <= 1f && Mathf.Abs(y) <= BAR)
                    {
                        if (p.Key.StartsWith("elbow")) { if (arms.activeInHierarchy) elbows[key]++; }
                        else { inFrame[key]++; if (!worstWho[key].Contains(p.Key)) worstWho[key] += (worstWho[key].Length > 0 ? "," : "") + p.Key + "@" + J((float)t); }
                    }
                }
            }
            if (arms.activeInHierarchy) { string k2 = SHOT[s]; armsOnShots[k2] = armsOnShots.ContainsKey(k2) ? armsOnShots[k2] + 1 : 1; }
            if (f >= SIP_A && f < SIP_B && sipClip != null && sipHand != null && hands[0] != null)
            {
                float u = (f - SIP_A) / 30f; sipClip.SampleAnimation(sipTmp, u); sipFrames++;
                float dh = (hands[0].position - sipHand.position).magnitude; if (dh > sipHandOff) { sipHandOff = dh; sipHandF = f; }
                sipCupOff = Mathf.Max(sipCupOff, (cup.transform.position - BodhiFPSetup.SipCupPos(u)).magnitude);
                sipYawOff = Mathf.Max(sipYawOff, Quaternion.Angle(cup.transform.rotation, Quaternion.Euler(0f, BodhiFPSetup.SipCupYaw(u), 0f)));
                sipCupTop = Mathf.Max(sipCupTop, cup.transform.position.y);
                if (!arms.activeInHierarchy) sipArmsOff++; if (handStamp != null && handStamp.gameObject.activeInHierarchy) sipHandStampOn++; if (deskStamp != null && deskStamp.gameObject.activeInHierarchy) sipDeskStampOn++;
            }
            if (f < 35) { if (deskStamp != null && deskStamp.gameObject.activeInHierarchy) pickDeskStamp++; if (handStamp != null && handStamp.gameObject.activeInHierarchy) pickHandStamp++; }
            if (f == 0) { cupStart = cup.transform.position; craneStart = crane.transform.position; if (pileFill != null) pileTop = RendBounds(pileFill.gameObject).max.y; }
            if (f == CUP_STILL_F) { cupRef = cup.transform.position; cupRefR = cup.transform.rotation; craneRef = crane.transform.position; craneRefR = crane.transform.rotation; }
            // r7: still between the sip and T's first jump (as before r7); in T and 09 they follow the plan and jump only there
            if (f > CUP_STILL_F && f < CRANE_STEPS[0].f)
            {
                cupDrift = Mathf.Max(cupDrift, (cup.transform.position - cupRef).magnitude); craneDrift = Mathf.Max(craneDrift, (crane.transform.position - craneRef).magnitude);
                cupTurn = Mathf.Max(cupTurn, Quaternion.Angle(cup.transform.rotation, cupRefR)); craneTurn = Mathf.Max(craneTurn, Quaternion.Angle(crane.transform.rotation, craneRefR));
            }
            {
                float tt = f / 30f; Vector3 cp; Quaternion cq; CraneAt(tt, out cp, out cq);
                cupPlanOff = Mathf.Max(cupPlanOff, (cup.transform.position - CupPos(tt)).magnitude); cupPlanTurn = Mathf.Max(cupPlanTurn, Quaternion.Angle(cup.transform.rotation, Quaternion.Euler(0f, CupYaw(tt), 0f)));
                cranePlanOff = Mathf.Max(cranePlanOff, (crane.transform.position - cp).magnitude); cranePlanTurn = Mathf.Max(cranePlanTurn, Quaternion.Angle(crane.transform.rotation, cq));
                if (f > CUP_STILL_F)
                {
                    if ((cup.transform.position - cupPrevP).magnitude > 1e-5f || Quaternion.Angle(cup.transform.rotation, cupPrevR) > 0.01f) cupJumpF.Add(f);
                    if ((crane.transform.position - cranePrevP).magnitude > 1e-5f || Quaternion.Angle(crane.transform.rotation, cranePrevR) > 0.01f) craneJumpF.Add(f);
                }
                cupPrevP = cup.transform.position; cupPrevR = cup.transform.rotation; cranePrevP = crane.transform.position; cranePrevR = crane.transform.rotation;
                // on T's first frame, on every jump and on the last frame: what holds the crane up, the crane against the cup,
                // the side stamps and the mail; the cup against the side stamps
                if (f == CUT_F[Array.IndexOf(SHOT, "T")] || IsPropStep(f) || f == FRAMES - 1)
                {
                    var cv = WorldVerts(crane); var uv = WorldVerts(cup); float low = 99f; foreach (var v in cv) low = Mathf.Min(low, v.y);
                    int pose = CranePoseAt(tt); float support = pose == 2 ? cup.transform.position.y + cupTop : BLOTTER_Y, sg = low - support;
                    craneSupportMin = Mathf.Min(craneSupportMin, sg); craneSupportMax = Mathf.Max(craneSupportMax, sg);
                    float side = 99f, offLid = 0f; var axis = cup.transform.TransformPoint(cupAxis);
                    foreach (var v in cv)
                    {
                        float r = new Vector2(v.x - axis.x, v.z - axis.z).magnitude;
                        if (pose == 2) { if (v.y < low + 0.002f) offLid = Mathf.Max(offLid, r); }
                        else side = Mathf.Min(side, CupGap(cup.transform, cupAxis, cupBase, cupR, v));
                    }
                    if (pose != 2 && side < craneCupSideMin) { craneCupSideMin = side; craneCupSideF = f; }
                    if (pose == 2) craneOffLidMax = Mathf.Max(craneOffLidMax, offLid);
                    float stC = 99f, stU = 99f;
                    if (lookCache != null && lookCache.sideStamps != null) foreach (var st in lookCache.sideStamps) { stC = Mathf.Min(stC, GroupGap(st, cv)); stU = Mathf.Min(stU, GroupGap(st, uv)); }
                    if (stC < craneSideStampMin) { craneSideStampMin = stC; craneSideStampF = f; } if (stU < cupSideStampMin) { cupSideStampMin = stU; cupSideStampF = f; }
                    float ml = 99f; foreach (var g in new[] { deskLetters, tower, pileFill, landedR, landedH, stackA, stackB }) ml = Mathf.Min(ml, GroupGap(g, cv));
                    if (ml < craneMailMin) { craneMailMin = ml; craneMailF = f; }
                    r7Frames.Append((r7Frames.Length > 0 ? ", " : "") + "{\"frame\": " + f + ", \"t_s\": " + J(tt, "F3") + ", \"shot\": \"" + SHOT[s] + "\", \"crane_pose\": \"" + (pose == 0 ? "standing" : pose == 1 ? "on its side" : "on the cup") + "\", \"crane\": " + J(crane.transform.position) + ", \"cup\": " + J(cup.transform.position) + ", \"cup_yaw\": " + J(cup.transform.eulerAngles.y, "F1") + ", \"crane_lowest_over_support_mm\": " + J(sg * 1000f, "F2") + (pose == 2 ? ", \"crane_contacts_from_cup_axis_mm_max\": " + J(offLid * 1000f, "F1") : ", \"crane_to_cup_mm\": " + J(side * 1000f, "F1")) + ", \"crane_to_side_stamps_mm\": " + J(stC * 1000f, "F1") + ", \"cup_to_side_stamps_mm\": " + J(stU * 1000f, "F1") + ", \"crane_to_mail_mm\": " + J(ml * 1000f, "F1") + "}");
                }
            }
            if (arms.activeInHierarchy && handStamp != null)
            {
                var cupB = RendBounds(cup);
                // stamp and letter against the crane and the cup: each part's own (tilted) box against the other's vertices,
                // both ways (11-13 18:40: world boxes of the tilted ink pad touched the crane's box with no vertex near).
                // r7: the crane is a thin folded sheet that now lies on its side and stands on the cup, where its own box is far
                // bigger than it (MCP 11-15: the box said 0 mm, its surface was 66 mm from the stamp): against the crane, the
                // part's vertices to the crane's triangles and the crane's vertices to the part's own boxes (CraneGap)
                var craneV = WorldVerts(crane); var cupV = WorldVerts(cup); var craneT = WorldTris(crane); var craneVB = VertBox(craneV);
                if (handStamp.gameObject.activeInHierarchy)
                {
                    var sb2 = RendBounds(handStamp.gameObject, true);   // without the "Return" text (its box is not the label's size)
                    float g1 = CraneGap(handStamp.gameObject, craneT, craneV, craneVB), g2 = PartsGap(handStamp.gameObject, cupV, cup);
                    // 01's pick-up (f0-35): the hand has just set the crane down (V01's last frame) and lifts the stamp past it; the
                    // parts' boxes are too coarse that close (a round handle's box corners), so vertex to vertex there
                    if (f < 35) { foreach (var va in WorldVerts(handStamp.gameObject)) foreach (var vb in craneV) { float dv = (va - vb).magnitude; if (dv < pickStampCrane) { pickStampCrane = dv; pickStampCraneF = f; } } }
                    else if (g1 < stampCraneGap) { stampCraneGap = g1; stampGapF = f; }
                    stampCupGap = Mathf.Min(stampCupGap, g2);
                    if (Array.IndexOf(THUD_SEEN_F, f) >= 0) stampLow[f] = sb2.min.y;
                }
                if (handLetter != null && handLetter.gameObject.activeInHierarchy)
                {
                    float g3 = CraneGap(handLetter.gameObject, craneT, craneV, craneVB); if (g3 < letterCraneGap) { letterCraneGap = g3; letterGapF = f; }
                    letterCupGap = Mathf.Min(letterCupGap, PartsGap(handLetter.gameObject, cupV, cup));
                }
                foreach (var tip in fingerTips)
                {
                    var tb = new Bounds(tip.position, Vector3.one * 0.02f);
                    // r7: a joint centre to the crane's surface (beyond 5 cm of its vertex box: 5 cm); a finger is about 1 cm thick around it
                    float g5 = craneVB.SqrDistance(tip.position) > 0.0025f ? 0.05f : ToTris(tip.position, craneT);
                    if (f >= 35 && g5 < tipCraneGap) { tipCraneGap = g5; tipGapF = f; } if (f < SIP_A || f >= SIP_B) tipCupGap = Mathf.Min(tipCupGap, BoxGap(tb, cupB));
                }
                // r3: the hand and finger joints against the mail lying on the desk and the tall pile
                var jp = new List<Vector3>(); foreach (var j in handJoints) jp.Add(j.position);
                float g6 = GroupGap(deskLetters, jp); if (g6 < mailGap) { mailGap = g6; mailGapF = f; }
                float g7 = GroupGap(tower, jp); if (g7 < towerGap) { towerGap = g7; towerGapF = f; }
                if (lookCache != null && lookCache.sideStamps != null) foreach (var st in lookCache.sideStamps)
                { float g8 = GroupGap(st, jp); if (g8 < sideGap) { sideGap = g8; sideGapF = f; sideGapWho = st.name; } }
            }
            // r3: the mail on the desk at each cut, the tall pile's steps, the landed letters, the W light, the cart
            if (Array.IndexOf(CUT_F, f) >= 0 || f == FRAMES - 1) deskAtCut.Add("{\"frame\": " + f + ", \"shot\": \"" + SHOT[s] + "\", \"desk_mail\": " + ActiveChildren(deskLetters) + ", \"tall_pile\": " + ActiveChildren(tower) + "}");
            if (SHOT[s] == "T" || SHOT[s] == "09") { int n = ActiveChildren(tower); if (towerSteps.Count == 0 || towerSteps[towerSteps.Count - 1] != n) towerSteps.Add(n); }
            bool rOn = landedR != null && landedR.gameObject.activeInHierarchy, hOn = landedH != null && landedH.gameObject.activeInHierarchy;
            if (rOn) landedRFrames++; if (hOn) landedHFrames++;
            if (f >= LANDED_RETURN_F && !(f >= F_05A && f < F_05B) && !rOn) landedRMissing++;
            if (fadeImg != null) { float fa = fadeImg.color.a; if (fa > 0.001f) fadeFrames++; if (f == 0 || f == 9 || f == 17 || f == 18 || f == 19) fadeAt[f] = fa; }
            if (stackA != null && stackB != null && letterVis != null)
            {
                bool aOn = stackA.gameObject.activeInHierarchy, bOn = stackB.gameObject.activeInHierarchy;
                if (f < F09_A || f >= F09_END)
                {
                    int f11 = CUT_F[SHOT.Length - 1]; bool next = f >= f11 && (f < F11_BACK || f >= F11_LIFT);   // r6: Stack_B is 11's next letter there
                    if (aOn || (bOn && !next)) stackOnOutside++;
                    if (f >= f11)
                    {
                        // one letter on the pile on every frame of 11: the hand letter lying in its place, or the copy, never both or none
                        var lb11 = letterVis.bounds; bool lies11 = arms.activeInHierarchy && letterVis.gameObject.activeInHierarchy && (lb11.center - rest09).magnitude < 0.0005f;
                        if (bOn && lies11) both11++; if (!bOn && !lies11) none11++; if (bOn) next11++;
                    }
                    if (f == FRAMES - 1)
                    {
                        end11 = new List<Vector3>(); foreach (var j in handJoints) end11.Add(j.position); if (handStamp != null) endStamp11 = handStamp.position;
                        endInTray11 = landedR != null && (letterVis.transform.position - landedR.position).magnitude < 0.002f; endNextOn11 = bOn;
                    }
                }
                else
                {
                    bool drawn = arms.activeInHierarchy && letterVis.enabled && letterVis.gameObject.activeInHierarchy; if (drawn) drawn09++; else hidden09++;
                    if (f == F09_A) rest09 = RendBounds(stackB.gameObject).center;
                    // the top of what lies on the pile: the dense pile, the copies that are on, the hand letter while it lies there
                    float top = pileFill != null ? RendBounds(pileFill.gameObject).max.y : 0f;
                    if (aOn) top = Mathf.Max(top, RendBounds(stackA.gameObject).max.y); if (bOn) top = Mathf.Max(top, RendBounds(stackB.gameObject).max.y);
                    var lb = letterVis.bounds; bool lies = drawn && Mathf.Abs(lb.center.x - rest09.x) < 0.005f && Mathf.Abs(lb.center.z - rest09.z) < 0.005f && lb.size.y < LetterStep() + 0.0005f;
                    if (lies) top = Mathf.Max(top, lb.max.y);
                    if (prevTop09 > 0f && top > prevTop09 + 1e-4f) rises09++;
                    if (tops09.Count == 0 || Mathf.Abs(tops09[tops09.Count - 1] - top) > 1e-4f) tops09.Add(top);
                    prevTop09 = top;
                    if (f == F09_A || f == F09_B || f == F09_C) lift09[f] = arms.transform.position.y - ARMS_POS.y;
                    if (f == F09_B) { swapA = (letterVis.transform.position - stackA.position).magnitude; swapATurn = Quaternion.Angle(letterVis.transform.rotation, stackA.rotation); }
                    if (f == F09_C) { swapB = (letterVis.transform.position - stackB.position).magnitude; swapBTurn = Quaternion.Angle(letterVis.transform.rotation, stackB.rotation); }
                    if (Array.IndexOf(THUD_SEEN_F, f) >= 0 && handStamp != null && handStamp.gameObject.activeInHierarchy) thud09[f] = RendBounds(handStamp.gameObject, true).min.y - lb.max.y;
                    if (f == F09_A || f == F09_LAND1 - 1 || f == F09_LAND1 || f == F09_B - 1 || f == F09_B || f == F09_LAND2 - 1 || f == F09_LAND2 || f == F09_C - 1 || f == F09_C || f == F09_END - 1)
                        s09.Append((s09.Length > 0 ? ", " : "") + "{\"frame\": " + f + ", \"hand_letter_drawn\": " + (drawn ? "true" : "false") + ", \"hand_letter_lies_on_the_pile\": " + (lies ? "true" : "false") + ", \"hand_letter_box_y\": [" + J(lb.min.y, "F4") + ", " + J(lb.max.y, "F4") + "], \"copy_A_on\": " + (aOn ? "true" : "false") + ", \"copy_B_on\": " + (bOn ? "true" : "false") + ", \"pile_top_y\": " + J(top, "F4") + ", \"arms_lift_mm\": " + J((arms.transform.position.y - ARMS_POS.y) * 1000f, "F2") + "}");
                }
            }
            if (f == 1182 && letterVis != null && landedR != null) landedRGap = (letterVis.transform.position - landedR.position).magnitude;   // 11: the letter landed at 39.37 s (r6; r5: 38.75 s, frame 1164)
            if (f == 530 && letterVis != null && landedH != null) landedHGap = (letterVis.transform.position - landedH.position).magnitude;    // 08: landed at 17.6 s
            if (SHOT[s] == "W" && lookCache != null)
            {
                if (wFrames > 0) { float dp = lookCache.sunPitch - prevPitch, dy = lookCache.sunYaw - prevYaw; wPitchMin = Mathf.Min(wPitchMin, dp); wPitchMax = Mathf.Max(wPitchMax, dp); wYawMin = Mathf.Min(wYawMin, dy); wYawMax = Mathf.Max(wYawMax, dy); }
                prevPitch = lookCache.sunPitch; prevYaw = lookCache.sunYaw; wFrames++;
            }
            if (lookCache != null && bulbOnFrom < 0f && lookCache.bulb > 0.5f) bulbOnFrom = (float)t;
            if (lookCache != null && lookCache.ball != null)
            {
                ballFrames++; if (lookCache.ball.enabled) ballShown++;
                if (ballLitFrom < 0f && lookCache.ball.enabled && lookCache.ball.sharedMaterial == lookCache.ballOn && lookCache.ballGlow != null && lookCache.ballGlow.enabled) ballLitFrom = (float)t;
            }
            if (lookCache != null && lookCache.sideStamps != null)
            {
                var ss = lookCache.sideStamps; int step = Mathf.RoundToInt(lookCache.stampStep);
                if (side0 == null) { side0 = new Vector3[ss.Length]; sideR0 = new Quaternion[ss.Length]; for (int i = 0; i < ss.Length; i++) { side0[i] = RendBounds(ss[i].gameObject).center; sideR0[i] = ss[i].rotation; } }
                if (step != sidePrev) { if (step > 0) sideSteps++; sidePrev = step; }
                for (int i = 0; i < ss.Length; i++)
                {
                    var d = RendBounds(ss[i].gameObject).center - side0[i]; d.y = 0f; float turn = Quaternion.Angle(ss[i].rotation, sideR0[i]);
                    if (SHOT[s] == "T" || SHOT[s] == "09") { sideMove = Mathf.Max(sideMove, d.magnitude); sideTurn = Mathf.Max(sideTurn, turn); }
                    else sideEnd = Mathf.Max(sideEnd, Mathf.Max(d.magnitude, turn * 0.001f));
                }
            }
            if (load != null && load.gameObject.activeInHierarchy) { if (SHOT[s] == "C1") loadFramesC1++; if (SHOT[s] == "C2") loadFramesC2++; }
            if (pusher != null && pusher.gameObject.activeInHierarchy && pAn != null)
            {
                string k3 = SHOT[s]; if (!slide.ContainsKey(k3)) { slide[k3] = new List<float>(); gripMiss[k3] = 0f; wheelLow[k3] = 99f; }
                var l = pAn.GetBoneTransform(HumanBodyBones.LeftFoot).position; var r = pAn.GetBoneTransform(HumanBodyBones.RightFoot).position;
                int which = l.y < r.y ? 0 : 1; var low = which == 0 ? l : r; bool single = Mathf.Abs(l.y - r.y) > 0.03f;
                if (prevFoot.HasValue && single && which == prevWhich) { var d = low - prevFoot.Value; d.y = 0; if (d.magnitude < 0.2f) slide[k3].Add(d.magnitude * 30f * 100f); }
                prevFoot = low; prevWhich = which;
                if (push != null)
                    gripMiss[k3] = Mathf.Max(gripMiss[k3], Mathf.Max((pAn.GetBoneTransform(HumanBodyBones.LeftHand).position - push.gripLeft.position).magnitude, (pAn.GetBoneTransform(HumanBodyBones.RightHand).position - push.gripRight.position).magnitude));
                if (cart != null) { float lowY = 99f; foreach (var rr in cart.GetComponentsInChildren<Renderer>(false)) lowY = Mathf.Min(lowY, rr.bounds.min.y); wheelLow[k3] = Mathf.Min(wheelLow[k3], lowY); }
            }
            else { prevFoot = null; prevWhich = -1; }
        }
        UnityEngine.Object.DestroyImmediate(tmpGo); UnityEngine.Object.DestroyImmediate(sipTmp);
        // r6: the last frame's hands against Work_A f0 on the same arms (V02 01 opens on A_Bodhi_FP_V02_Flinch f0 = Work_A f0)
        float endHands11 = -1f, endStampGap11 = -1f; var workA = ArmClip("Work_A");
        if (end11 != null && workA != null)
        {
            workA.SampleAnimation(arms, 0f); endHands11 = 0f;
            for (int i = 0; i < handJoints.Count; i++) endHands11 = Mathf.Max(endHands11, (handJoints[i].position - end11[i]).magnitude);
            if (handStamp != null) endStampGap11 = (handStamp.position - endStamp11).magnitude;
        }
        int worst = 0; foreach (var kv in inFrame) worst = Mathf.Max(worst, kv.Value);
        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine(" \"tool\": \"Anim01GameBuild.Check (Unity game project ImPossible_ScenesforAnimation, Edit mode, PlayableDirector.Evaluate every frame at 30 fps)\",");
        sb.AppendLine(" \"date\": \"" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\",");
        sb.AppendLine(" \"what\": \"Anim01 r9 (the paper crane is the team's Paper Crane Table model, user 11-16; r8 = four stamp marks; r7 = the cup and the crane step in T and 09; r6 = 40.433 s, 1213 frames: r5 with shot 11 ending on resting hands like V02 01's first frame and without the door and footsteps captions, user 11-15; r5 = r4 with a 0.6 s fade in from black and shot 09's three stacked letters, user 11-14 14:35; r4 = r3 with the hands chat's stamp pick-up at the start of 01 and coffee sip in 02, board H->V-14 and H->V-15, everything after 02 13 frames later than r3) in Assets/Scenes/PostOffice_animate3.unity, Timeline Assets/InGameAnimation/Anim01/TL_Anim01.playable\",");
        sb.AppendLine(" \"units\": \"game metres\",");
        sb.AppendLine(" \"length\": {\"timeline_s\": " + J((float)tl.duration, "F3") + ", \"frames\": " + FRAMES + ", \"pass\": " + (Math.Abs(tl.duration - END) < 1e-4 ? "true" : "false") + "},");
        sb.Append(" \"cuts\": [");
        int onSeen = 0, onHeard = 0;
        for (int i = 1; i < SHOT.Length; i++)
        {
            bool seen = Array.IndexOf(THUD_SEEN_F, CUT_F[i]) >= 0, heard = Array.IndexOf(THUD_HEARD_F, CUT_F[i]) >= 0; if (seen) onSeen++; if (heard) onHeard++;
            sb.Append((i > 1 ? ", " : "") + "{\"frame\": " + CUT_F[i] + ", \"t_s\": " + J(CUT_F[i] / 30f, "F3") + ", \"from\": \"" + SHOT[i - 1] + "\", \"to\": \"" + SHOT[i] + "\", \"camera\": \"CM_A01_" + CAMS[SHOT_CAM[i]].id + "\", \"on_a_thud\": " + (seen ? "\"seen\"" : heard ? "\"heard\"" : "false") + "}");
        }
        sb.AppendLine("],");
        sb.Append(" \"shot_lengths_s\": {"); for (int i = 0; i < SHOT.Length; i++) sb.Append((i > 0 ? ", " : "") + "\"" + SHOT[i] + "\": " + J((CUT_F[i + 1] - CUT_F[i]) / 30f, "F2")); sb.AppendLine("},");
        sb.AppendLine(" \"cuts_on_a_thud\": {\"seen\": " + onSeen + ", \"heard_only\": " + onHeard + ", \"note\": \"seen: the stamp strikes on the cut frame (07a 14.233, 07d 15.433, 08 16.033); heard: the cut carries an off-screen thud caption (C1 5.033, 07b 14.833, W 28.633)\"},");
        sb.Append(" \"stamp_at_thuds\": {\"pick_up_pile_top_y\": " + J(pileTop, "F4") + ", \"frames\": [");
        bool first = true; foreach (var kv in stampLow) { sb.Append((first ? "" : ", ") + "{\"frame\": " + kv.Key + ", \"t_s\": " + J(kv.Key / 30f, "F3") + ", \"shot\": \"" + SHOT[ShotAt(kv.Key / 30.0)] + "\", \"stamp_bottom_y\": " + J(kv.Value, "F4") + "}"); first = false; }
        sb.AppendLine("], \"note\": \"the hand stamp's lowest renderer bound on each seen thud frame; the hand letter lies on the pick-up pile (Anim01's dense one, its top is pick_up_pile_top_y) when struck; T and 09 run the loop at 3x\"},");
        sb.AppendLine(" \"pov_camera\": {\"shots\": \"01, 08 (one camera; r7: 11 is on V02 01's first camera, shot11_camera_vs_v02_first)\", \"frames\": " + povFrames + ", \"offset_from_work_camera_mm_max\": " + J(povOff * 1000f, "F2") + ", \"angle_from_work_aim_deg_max\": " + J(povAng, "F3") + ", \"pass\": " + (povOff < 0.001f && povAng < 0.05f ? "true" : "false") + "},");
        sb.AppendLine(" \"shot11_camera_vs_v02_first\": {\"v02_bake\": \"Assets/InGameAnimation/V02/A_V02_Bake.anim, Cams/CM_01 at 0 s\", \"found\": " + (v02Cam ? "true" : "false") + ", \"v02_position\": " + J(v02Pos) + ", \"v02_vfov\": " + J(v02Fov, "F3") + ", \"frames\": " + eveFrames + ", \"position_mm_max\": " + J(eveOff * 1000f, "F3") + ", \"angle_deg_max\": " + J(eveAng, "F4") + ", \"vfov_deg_max\": " + J(eveFov, "F4") + ", \"note\": \"r7 (user 11-15): the cut from Anim01's last frame into V02's first shows one picture; shot 11 stands still on V02 01's first camera (pose and lens), so V02 01's own move starts from it\", \"pass\": " + (v02Cam && eveFrames > 0 && eveOff < 0.0001f && eveAng < 0.01f && eveFov < 0.01f ? "true" : "false") + "},");
        string craneName = CRANE_MODEL == 1 ? "SM_Crane01_PaperCrane (the first crane)" : CRANE_MODEL == 2 ? "SM_PaperCrane_v2 (the user's model, docs/checks/ingame/papercrane_v2.json)" : CRANE_MODEL == 3 ? "SM_PaperCrane_v3 (the user's model made low poly: 120 flat faces, one colour, docs/checks/ingame/papercrane_v3.json)"
            : "SM_PaperCrane_Team (r9, user 11-16: the team's Paper Crane Table mesh, origami-crane.fbx 'Crane', 40 triangles, the team's material; our copy at 19.4 cm wingspan, docs/checks/ingame/papercrane_team.json)";
        sb.AppendLine(" \"props\": {\"cup_start\": " + J(cupStart) + ", \"v01_end_cup\": [-1.970, 0.810, 2.970], \"crane\": " + J(craneStart) + ", \"v01_end_crane\": [-1.760, 0.812, 3.020], \"crane_model\": \"" + craneName + "\", \"crane_box_m\": " + J(RendBounds(crane).size) + ",");
        sb.AppendLine("  \"start_matches_v01_end_mm\": {\"cup\": " + J((cupStart - CUP0).magnitude * 1000f, "F2") + ", \"crane\": " + J((craneStart - CRANE).magnitude * 1000f, "F2") + "},");
        sb.AppendLine("  \"after_the_cup_lands\": {\"from_frame\": " + CUP_STILL_F + ", \"to_frame\": " + (CRANE_STEPS[0].f - 1) + ", \"cup_moved_mm_max\": " + J(cupDrift * 1000f, "F3") + ", \"cup_turned_deg_max\": " + J(cupTurn, "F3") + ", \"crane_moved_mm_max\": " + J(craneDrift * 1000f, "F3") + ", \"crane_turned_deg_max\": " + J(craneTurn, "F3") + ", \"note\": \"r7: still up to T's first time-lapse jump; from there on props_r7\", \"pass\": " + (cupDrift < 1e-4f && craneDrift < 1e-4f && cupTurn < 0.01f && craneTurn < 0.01f ? "true" : "false") + "}},");
        // ---- r7: the cup and the crane in T and 09
        {
            Func<int, bool> onStamp = fr => { foreach (float x in STAMP_T) if (Mathf.RoundToInt(x * 30f) == fr) return true; return false; };
            var wantCup = new List<int>(); foreach (var st in CUP_STEPS) wantCup.Add(st.f); var wantCrane = new List<int>(); foreach (var st in CRANE_STEPS) wantCrane.Add(st.f);
            bool allOnStamps = true; foreach (int fr in cupJumpF) if (!onStamp(fr)) allOnStamps = false; foreach (int fr in craneJumpF) if (!onStamp(fr)) allOnStamps = false;
            bool cupAsPlanned = string.Join(",", cupJumpF.ConvertAll(x => x.ToString()).ToArray()) == string.Join(",", wantCup.ConvertAll(x => x.ToString()).ToArray());
            bool craneAsPlanned = string.Join(",", craneJumpF.ConvertAll(x => x.ToString()).ToArray()) == string.Join(",", wantCrane.ConvertAll(x => x.ToString()).ToArray());
            // between frames (Play runs at any frame rate): half a frame before each jump the clip still holds the old pose
            float holdOff = 0f; var stage = AssetDatabase.LoadAssetAtPath<AnimationClip>(STAGE_CLIP);
            if (stage != null) foreach (var bnd in AnimationUtility.GetCurveBindings(stage))
            {
                if (bnd.path != "Props/PR_Crane" && bnd.path != "Props/PR_Cup_Bodhi") continue; var ac = AnimationUtility.GetEditorCurve(stage, bnd);
                foreach (int fr in wantCrane) holdOff = Mathf.Max(holdOff, Mathf.Abs(ac.Evaluate((fr - 0.5f) / 30f) - ac.Evaluate((fr - 1) / 30f)));
                foreach (int fr in wantCup) holdOff = Mathf.Max(holdOff, Mathf.Abs(ac.Evaluate((fr - 0.5f) / 30f) - ac.Evaluate((fr - 1) / 30f)));
            }
            float lidR = cupR[cupR.Length - 1];
            var steps = new StringBuilder();
            foreach (var st in CRANE_STEPS) steps.Append((steps.Length > 0 ? ", " : "") + "{\"frame\": " + st.f + ", \"pose\": \"" + (st.pose == 0 ? "standing" : st.pose == 1 ? "on its side" : "on the cup") + "\", \"heading\": " + J(st.yaw, "F0") + (st.pose == 2 ? "" : ", \"shift_mm\": [" + J(st.dx * 1000f, "F0") + ", " + J(st.dz * 1000f, "F0") + "]") + "}");
            var csteps = new StringBuilder();
            foreach (var st in CUP_STEPS) csteps.Append((csteps.Length > 0 ? ", " : "") + "{\"frame\": " + st.f + ", \"heading\": " + J(st.yaw, "F0") + ", \"shift_mm\": [" + J(st.dx * 1000f, "F0") + ", " + J(st.dz * 1000f, "F0") + "]}");
            bool planOk = cupPlanOff < 1e-4f && cupPlanTurn < 0.01f && cranePlanOff < 1e-4f && cranePlanTurn < 0.01f;
            bool jumpsOk = cupAsPlanned && craneAsPlanned && allOnStamps && holdOff < 1e-6f;
            bool clearOk = craneSupportMin > 0f && craneSupportMax < 0.0015f && craneCupSideMin > 0.005f && craneOffLidMax < lidR - 0.005f && craneSideStampMin > 0.005f && cupSideStampMin > 0.005f && craneMailMin > 0f;
            sb.AppendLine(" \"props_r7\": {\"user\": \"11-15: in the fast-forward T the paper crane and the coffee cup change place and angle a little too; the crane falls over on its side once, stands up again, then goes on top of the coffee cup\",");
            sb.AppendLine("  \"cup_steps\": [" + csteps + "], \"crane_steps\": [" + steps + "], \"cup_shift_from\": \"the sip's end spot (BodhiFPSetup.SipCupPos at the sip's end)\", \"crane_shift_from\": " + J(CRANE) + ",");
            sb.AppendLine("  \"against_the_plan\": {\"cup_mm_max\": " + J(cupPlanOff * 1000f, "F3") + ", \"cup_deg_max\": " + J(cupPlanTurn, "F3") + ", \"crane_mm_max\": " + J(cranePlanOff * 1000f, "F3") + ", \"crane_deg_max\": " + J(cranePlanTurn, "F3") + ", \"note\": \"every frame of the Timeline against CupPos / CupYaw / CraneAt\", \"pass\": " + (planOk ? "true" : "false") + "},");
            sb.AppendLine("  \"jump_frames\": {\"cup\": [" + string.Join(", ", cupJumpF.ConvertAll(x => x.ToString()).ToArray()) + "], \"crane\": [" + string.Join(", ", craneJumpF.ConvertAll(x => x.ToString()).ToArray()) + "], \"cup_as_planned\": " + (cupAsPlanned ? "true" : "false") + ", \"crane_as_planned\": " + (craneAsPlanned ? "true" : "false") + ", \"all_on_side_stamp_frames\": " + (allOnStamps ? "true" : "false") + ", \"half_frame_before_each_jump_change_max\": " + J(holdOff, "F6") + ", \"note\": \"frames after the sip where the cup or the crane is not where it was on the frame before; the side stamps jump on the same frames (STAMP_T); the stage clip holds the old pose up to the jump frame (no in-between pose at any frame rate)\", \"pass\": " + (jumpsOk ? "true" : "false") + "},");
            sb.AppendLine("  \"heights\": {\"lid_top_over_cup_origin_m\": " + J(cupTop, "F4") + ", \"lid_radius_mm\": " + J(lidR * 1000f, "F1") + ", \"fallen_crane_lift_m\": " + J(FallLift(), "F4") + ", \"blotter_top_y\": " + J(BLOTTER_Y, "F4") + ", \"crane_lowest_over_its_support_mm\": [" + J(craneSupportMin * 1000f, "F2") + ", " + J(craneSupportMax * 1000f, "F2") + "]},");
            sb.AppendLine("  \"clearances\": {\"crane_to_cup_mm_min\": " + J(craneCupSideMin * 1000f, "F1") + ", \"at_frame\": " + craneCupSideF + ", \"crane_contacts_from_cup_axis_mm_max\": " + J(craneOffLidMax * 1000f, "F1") + ", \"crane_to_side_stamps_mm_min\": " + J(craneSideStampMin * 1000f, "F1") + ", \"stamps_at_frame\": " + craneSideStampF + ", \"cup_to_side_stamps_mm_min\": " + J(cupSideStampMin * 1000f, "F1") + ", \"cup_stamps_at_frame\": " + cupSideStampF + ", \"crane_to_mail_mm_min\": " + J(craneMailMin * 1000f, "F1") + ", \"mail_at_frame\": " + craneMailF + ",");
            sb.AppendLine("   \"note\": \"on T's first frame, every jump frame and the last frame: the crane's vertices against the cup as a solid of revolution (its radius every 2 mm of height; standing and on its side), the crane's contact points (within 2 mm of its lowest) against the lid's radius (on the cup), crane and cup vertices against each side stamp part's own tilted box, crane vertices against the mail that is on (desk mail, tall pile, dense pile, landed copies, 09 stacks); the arms against the crane and the cup: arms_vs_desk_things\", \"pass\": " + (clearOk ? "true" : "false") + "},");
            sb.AppendLine("  \"frames\": [" + r7Frames + "], \"pass\": " + (planOk && jumpsOk && clearOk ? "true" : "false") + "},");
        }
        sb.AppendLine(" \"shot01_pick_up\": {\"clip\": \"A_Bodhi_FP_Anim01_PickStamp f0-35 on Anim01 frames 0-35, then Work_A from its f0 (board H->V-14)\", \"frames_the_desk_stamp_is_on\": " + pickDeskStamp + ", \"frames_the_hand_stamp_is_on\": " + pickHandStamp + ", \"hand_stamp_to_crane_vertex_mm_min\": " + J(pickStampCrane * 1000f, "F1") + ", \"at_frame\": " + pickStampCraneF + ", \"pass\": " + (pickStampCrane > 0.005f ? "true" : "false") + ", \"note\": \"the stamp against the crane here is vertex to vertex (the hands chat's finer number: docs/checks/ingame/fp2_loops.json clips.A_Bodhi_FP_PickStamp.pick.crane); the box checks of arms_vs_desk_things against the crane start after these frames, since the hand begins on the crane it has just set down; of the first 35 frames; the arms' own DeskStamp stands on the desk until the hand has it (the team's ReturnStamp is hidden while Anim01 runs)\"},");
        sb.AppendLine(" \"shot02_sip\": {\"clip\": \"A_Bodhi_FP_Anim01_Sip f0-61 on Anim01 frames " + SIP_A + "-" + SIP_B + " (board H->V-15); the cup is keyed every frame from BodhiFPSetup.SipCupPos / SipCupYaw\", \"frames\": " + sipFrames + ", \"right_hand_vs_the_clip_mm_max\": " + J(sipHandOff * 1000f, "F3") + ", \"at_frame\": " + sipHandF + ", \"cup_vs_the_clip_cup_path_mm_max\": " + J(sipCupOff * 1000f, "F3") + ", \"cup_turn_vs_the_path_deg_max\": " + J(sipYawOff, "F3") + ", \"cup_base_highest_y\": " + J(sipCupTop, "F3") + ", \"frames_the_arms_are_off\": " + sipArmsOff + ", \"frames_the_hand_stamp_is_on\": " + sipHandStampOn + ", \"frames_the_desk_stamp_is_on\": " + sipDeskStampOn + ", \"note\": \"the Timeline's arms against a second instance sampled at the clip's own frame, and the keyed cup against the clip's cup path, on each whole frame of 02; how the hand holds the cup is the hands chat's check (docs/checks/ingame/fp2_loops.json clips.A_Bodhi_FP_Anim01_Sip.sip.cup, docs/checks/ingame/fp3_unity.json anim01_sip)\", \"pass\": " + (sipFrames == SIP_B - SIP_A && sipHandOff < 0.0005f && sipCupOff < 0.0005f && sipYawOff < 0.05f && sipArmsOff == 0 && sipHandStampOn == 0 ? "true" : "false") + "},");
        sb.AppendLine(" \"arms_vs_desk_things\": {\"stamp_to_crane_mm_min\": " + J(stampCraneGap * 1000f, "F1") + ", \"at_frame\": " + stampGapF + ", \"stamp_to_cup_box_gap_mm_min\": " + J(stampCupGap * 1000f, "F1") + ", \"hand_letter_to_crane_mm_min\": " + J(letterCraneGap * 1000f, "F1") + ", \"letter_at_frame\": " + letterGapF + ", \"hand_letter_to_cup_mm_min\": " + J(letterCupGap * 1000f, "F1") + ", \"finger_joint_centre_to_crane_surface_mm_min\": " + J(tipCraneGap * 1000f, "F1") + ", \"finger_at_frame\": " + tipGapF + ", \"finger_joint_to_cup_mm_min\": " + J(tipCupGap * 1000f, "F1") + ",");
        sb.AppendLine("  \"hand_joint_to_desk_mail_mm_min\": " + J(mailGap * 1000f, "F1") + ", \"mail_at_frame\": " + mailGapF + ", \"hand_joint_to_tall_pile_mm_min\": " + J(towerGap * 1000f, "F1") + ", \"pile_at_frame\": " + towerGapF + ", \"note\": \"the finger joints against the cup are not counted in 02, where the hand holds it; against the cup: the stamp's and the letter's own tilted mesh boxes against the cup's vertices, both ways (0 = a vertex inside a box), finger joints as 2 cm world boxes against the cup's world box; against the crane (r7: a thin folded sheet that lies on its side and stands on the cup in T and 09, far smaller than its boxes): the stamp's and the letter's vertices to the crane's triangles and the crane's vertices to their own boxes (0 = inside), the finger joint centres to the crane's triangles (a finger is about 1 cm thick around them: pass above 10 mm), all capped at 50 mm; desk mail and tall pile: the hand and finger joints (bone centres) against each piece's own box, only the pieces that are on at that frame; only while the arms are on\", \"pass\": " + (stampCraneGap > 0.005f && stampCupGap > 0f && letterCraneGap > 0.005f && letterCupGap > 0f && tipCraneGap > 0.01f && tipCupGap > 0f && mailGap > 0.01f && towerGap > 0.01f ? "true" : "false") + "},");
        sb.Append(" \"arms_on_frames_per_shot\": {"); first = true; foreach (var kv in armsOnShots) { sb.Append((first ? "" : ", ") + "\"" + kv.Key + "\": " + kv.Value); first = false; } sb.AppendLine("},");
        sb.Append(" \"bodhi_body_in_external_frames\": {\"points\": \"25 points of his missing body and the chair, plus the 2 elbows counted apart while the arms are on (tools/shots/crane01_v2_layout.py, work pose); in the frustum inside the bars, not counting what hides them\", \"per_shot\": {");
        first = true; foreach (var kv in inFrame) { sb.Append((first ? "" : ", ") + "\"" + kv.Key + "\": {\"body_point_frames\": " + kv.Value + ", \"elbow_point_frames\": " + elbows[kv.Key] + (worstWho[kv.Key].Length > 0 ? ", \"first_seen\": \"" + worstWho[kv.Key] + "\"" : "") + "}"); first = false; }
        sb.AppendLine("}, \"worst\": " + worst + ", \"pass\": " + (worst == 0 ? "true" : "false") + "},");
        // ---- r3
        sb.Append(" \"desk_mail\": {\"pieces\": " + mailAll + ", \"tall_pile_pieces\": " + towerAll + ", \"at_each_cut\": [" + string.Join(", ", deskAtCut.ToArray()) + "], \"tall_pile_steps_in_T_and_09\": [");
        for (int i = 0; i < towerSteps.Count; i++) sb.Append((i > 0 ? ", " : "") + towerSteps[i]);
        sb.AppendLine("], \"clean_desk_in_11\": " + (deskAtCut.Count > 0 && deskAtCut[deskAtCut.Count - 1].Contains("\"desk_mail\": 0, \"tall_pile\": 0") ? "true" : "false") + ", \"note\": \"how many pieces are on at the first frame of each shot and on the last frame; the tall pile's piece count each time it changes in T and 09\"},");
        sb.AppendLine(" \"landed_letters\": {\"return_copy_on_frames\": " + landedRFrames + ", \"hold_copy_on_frames\": " + landedHFrames + ", \"return_copy_missing_after_first_landing_frames\": " + landedRMissing + ", \"hand_letter_to_return_copy_mm_at_39.40s\": " + J(landedRGap * 1000f, "F2") + ", \"hand_letter_to_hold_copy_mm_at_17.67s\": " + J(landedHGap * 1000f, "F2") + ", \"note\": \"a still copy of the tossed letter at its landing pose stays in each tray from the first landing on (Return from frame " + LANDED_RETURN_F + ", off in 05 where the lens sits there; Hold from frame " + LANDED_HOLD_F + "), so the tray keeps a letter when the loop takes the hand letter back to the pile\", \"pass\": " + (landedRMissing == 0 && landedRGap < 0.002f && landedHGap < 0.002f ? "true" : "false") + "},");
        // ---- r5
        {
            // three letters, then the pile under them (the third is lifted on the shot's last frames): each top lower than the last
            float step = LetterStep(); bool down = tops09.Count >= 3; for (int i = 1; i < tops09.Count; i++) if (tops09[i] >= tops09[i - 1]) down = false;
            bool liftOk = lift09.Count == 3 && Mathf.Abs(lift09[F09_A] - 2f * step) < 1e-5f && Mathf.Abs(lift09[F09_B] - step) < 1e-5f && Mathf.Abs(lift09[F09_C]) < 1e-5f;
            float thudWorst = 0f; foreach (var kv in thud09) thudWorst = Mathf.Max(thudWorst, Mathf.Abs(kv.Value));
            sb.Append(" \"shot09_three_letters\": {\"note\": \"user 11-14 14:35: the top letter was refilled after each stamp (the loop takes the hand letter back to the pile's top). Now three letters lie on the pile when 09 opens: the hand letter and two still copies under it; on each loop start (frames " + F09_B + ", " + F09_C + ") the whole arms come down one letter and the hand letter stands exactly where the copy was, the copy going off on that frame; a tossed letter is not drawn from its landing (frames " + F09_LAND1 + ", " + F09_LAND2 + ") to the next loop start, where the tray's still copy shows. pile_top = the highest of the dense pile, the copies that are on and the hand letter while it lies on the pile\", ");
            sb.Append("\"letter_height_mm\": " + J(step * 1000f, "F2") + ", \"arms_lift_mm_at_loop_starts\": {"); bool f1 = true; foreach (var kv in lift09) { sb.Append((f1 ? "" : ", ") + "\"" + kv.Key + "\": " + J(kv.Value * 1000f, "F2")); f1 = false; }
            sb.Append("}, \"pile_top_y_in_order\": ["); for (int i = 0; i < tops09.Count; i++) sb.Append((i > 0 ? ", " : "") + J(tops09[i], "F4"));
            sb.Append("], \"frames_the_pile_top_rises\": " + rises09 + ", \"hand_letter_vs_copy_A_mm_at_" + F09_B + "\": " + J(swapA * 1000f, "F3") + ", \"turn_deg\": " + J(swapATurn, "F3") + ", \"hand_letter_vs_copy_B_mm_at_" + F09_C + "\": " + J(swapB * 1000f, "F3") + ", \"turn_B_deg\": " + J(swapBTurn, "F3"));
            sb.Append(", \"stamp_bottom_minus_letter_top_mm_at_thuds\": {"); f1 = true; foreach (var kv in thud09) { sb.Append((f1 ? "" : ", ") + "\"" + kv.Key + "\": " + J(kv.Value * 1000f, "F2")); f1 = false; }
            sb.Append("}, \"hand_letter_drawn_frames\": " + drawn09 + ", \"not_drawn_frames\": " + hidden09 + ", \"copies_on_outside_09_frames\": " + stackOnOutside + ", \"frames\": [" + s09 + "], ");
            sb.AppendLine("\"pass\": " + (down && rises09 == 0 && liftOk && swapA >= 0f && swapA < 0.0002f && swapB >= 0f && swapB < 0.0002f && swapATurn < 0.05f && swapBTurn < 0.05f && stackOnOutside == 0 && hidden09 == (F09_B - F09_LAND1) + (F09_C - F09_LAND2) && thudWorst < 0.003f ? "true" : "false") + "},");
            // r6
            sb.AppendLine(" \"shot11_end_like_v02_start\": {\"note\": \"user 11-15: the end of Anim01 and the start of V02 should show the same hands. 11 runs Work_A at 0.81x from clip frame 66.55: thud on frame 1120, lands in Return at 39.37 s, both hands at rest from frame " + F11_REST + " to the end (Work_A f83-f90 is its f0 pose; V02 01 opens on A_Bodhi_FP_V02_Flinch f0 = Work_A f0). While the hand letter is away from the pile (from the shot start to frame " + F11_BACK + ", from frame " + F11_LIFT + " to the end) Stack_B, a still copy of it in its place, is on\", \"hand_joints_vs_work_a_f0_mm_max_at_last_frame\": " + J(endHands11 * 1000f, "F3") + ", \"hand_stamp_vs_work_a_f0_mm_at_last_frame\": " + J(endStampGap11 * 1000f, "F3") + ", \"next_letter_on_at_last_frame\": " + (endNextOn11 ? "true" : "false") + ", \"hand_letter_in_return_tray_at_last_frame\": " + (endInTray11 ? "true" : "false") + ", \"frames_of_11_with_the_copy_on\": " + next11 + ", \"frames_of_11_with_no_letter_on_the_pile\": " + none11 + ", \"frames_of_11_with_two_letters_on_the_pile\": " + both11
                + ", \"pass\": " + (endHands11 >= 0f && endHands11 < 0.0001f && endStampGap11 >= 0f && endStampGap11 < 0.0001f && endNextOn11 && none11 == 0 && both11 == 0 ? "true" : "false") + "},");
            sb.Append(" \"fade_in\": {\"seconds\": " + J(FADE_IN) + ", \"alpha_at_frames\": {"); f1 = true; foreach (var kv in fadeAt) { sb.Append((f1 ? "" : ", ") + "\"" + kv.Key + "\": " + J(kv.Value, "F3")); f1 = false; }
            sb.AppendLine("}, \"frames_with_any_black\": " + fadeFrames + ", \"note\": \"a black image over the picture, the bars and the text (the last child of Anim01_Text), its alpha keyed on the stage clip: 1 on the first frame, 0 from 0.6 s on, shaped so the picture brightens evenly to the eye (FadeAlpha: the project blends in linear light); V01's last shot fades to black as long\", \"pass\": " + (fadeImg != null && fadeAt.ContainsKey(0) && fadeAt[0] > 0.999f && fadeAt.ContainsKey(18) && fadeAt[18] < 0.001f && fadeFrames == 18 ? "true" : "false") + "},");
        }
        sb.AppendLine(" \"w_light\": {\"frames\": " + wFrames + ", \"sun_pitch_step_deg_per_frame\": [" + J(wPitchMin, "F4") + ", " + J(wPitchMax, "F4") + "], \"sun_yaw_step_deg_per_frame\": [" + J(wYawMin, "F4") + ", " + J(wYawMax, "F4") + "], \"note\": \"the smallest and largest change of the sun's angles from one frame of W to the next (Anim01Look's keyed values): one speed from the first frame to the last\", \"pass\": " + (wPitchMax - wPitchMin < 0.002f && wYawMax - wYawMin < 0.002f && Mathf.Abs(wPitchMin) > 0.01f ? "true" : "false") + "},");
        sb.AppendLine(" \"side_stamps\": {\"stamps\": \"Deliverable, Hold, Undeliverable (the team's, moved only while Anim01 runs)\", \"spots_in_T_and_09\": " + sideSteps + ", \"box_centre_shift_mm_max\": " + J(sideMove * 1000f, "F1") + ", \"turn_deg_max\": " + J(sideTurn, "F1") + ", \"moved_outside_T_and_09_mm_max\": " + J(sideEnd * 1000f, "F2") + ", \"hand_joint_to_side_stamp_mm_min\": " + J(sideGap * 1000f, "F1") + ", \"at_frame\": " + sideGapF + ", \"which\": \"" + sideGapWho + "\", \"pass\": " + (sideEnd < 1e-4f && sideGap > 0.01f && sideSteps == STAMP_T.Length ? "true" : "false") + "},");
        sb.AppendLine(" \"lamp\": {\"bulb_on_from_s\": " + J(bulbOnFrom) + ", \"ball_lit_from_s\": " + J(ballLitFrom) + ", \"ball_shown_frames\": " + ballShown + ", \"frames\": " + ballFrames + ", \"ball\": \"the Review Week bulb sphere (Week/Meshes/SM_WK_LampBulb.fbx, M_WK_LampBulb_On/Off) over the yellow ball of the team lamp\"" + ", \"light_by_day\": " + J(LAMP_DAY) + ", \"light_in_the_evening\": 2.2},");
        sb.Append(" \"cart\": {\"walk_speed_m_s\": " + J(walkV, "F3") + ", \"cart_speed_m_s\": {\"C1\": " + J(C1_V) + ", \"C2\": " + J(C2_V) + "}, \"load_on_frames\": {\"C1\": " + loadFramesC1 + ", \"C2\": " + loadFramesC2 + "}, \"per_shot\": {");
        first = true;
        foreach (var kv in slide)
        {
            var l = kv.Value; l.Sort();
            sb.Append((first ? "" : ", ") + "\"" + kv.Key + "\": {\"frames\": " + l.Count + (l.Count > 0 ? ", \"stance_foot_ground_speed_cm_s_median\": " + J(l[l.Count / 2], "F1") + ", \"p90\": " + J(l[(int)(l.Count * 0.9f)], "F1") : "") + ", \"wrist_to_handle_grip_mm_max\": " + J(gripMiss[kv.Key] * 1000f, "F1") + ", \"cart_lowest_point_y\": " + J(wheelLow[kv.Key], "F3") + "}"); first = false;
        }
        sb.AppendLine("}, \"note\": \"a new instance of the team's Service_Cart prefab and of the scene's Synty office worker; Synty A_Walk_F_Masc in place, slowed to the cart's speed, on a keyed path; the stance foot's ground speed in single support is the slide (0 = planted); the wrists are put on the grip points of the handle by a two-bone solve (Anim01Pusher)\"},");
        sb.Append(" \"captions\": {\"time_cards\": [");
        for (int i = 0; i < TIME_CARDS.Length; i++) sb.Append((i > 0 ? ", " : "") + "{\"in_s\": " + J(TIME_CARDS[i].a) + ", \"out_s\": " + J(TIME_CARDS[i].b) + ", \"text\": " + Q(TIME_CARDS[i].text) + "}");
        sb.Append("], \"sounds\": [");
        for (int i = 0; i < SOUNDS.Length; i++) sb.Append((i > 0 ? ", " : "") + "{\"in_s\": " + J(SOUNDS[i].a) + ", \"out_s\": " + J(SOUNDS[i].b) + ", \"text\": " + Q(SOUNDS[i].text) + "}");
        sb.AppendLine("]},");
        sb.Append(" \"time_of_day\": [");
        float[] probe = { 0f, 7.8333f, 9.4333f, 14.4333f, 15.1333f, 15.7333f, 16.9333f, 18.8333f, T_T, 21.4333f, T_09, 25.7333f, 26.9333f, T_W, 31.4333f, 34.1333f, 34.4333f, 34.9333f, END };
        for (int i = 0; i < probe.Length; i++) { var d = DayAt(probe[i]); sb.Append((i > 0 ? ", " : "") + "{\"t_s\": " + J(probe[i]) + ", \"shot\": \"" + SHOT[ShotAt(Snap(Mathf.Min(probe[i], END - 0.02f)))] + "\", \"name\": \"" + DayName(probe[i]) + "\", \"sun_pitch\": " + J(d.pitch, "F1") + ", \"sun_yaw\": " + J(d.yaw, "F1") + ", \"sun_intensity\": " + J(d.sun, "F2") + ", \"sun_rgb\": [" + J(d.col.r) + ", " + J(d.col.g) + ", " + J(d.col.b) + "], \"painting_tint\": [" + J(d.back.r) + ", " + J(d.back.g) + ", " + J(d.back.b) + "], \"glare\": " + J(d.haze) + ", \"lamp\": " + J(d.lamp) + ", \"shafts\": " + J(d.shaft) + ", \"desk_clock\": \"" + ((int)ClockAt(probe[i]) / 60) + ":" + ((int)ClockAt(probe[i]) % 60).ToString("00") + "\", \"desk_mail_level\": " + J(DeskAt(probe[i])) + ", \"tall_pile_level\": " + J(TowerAt(probe[i])) + "}"); }
        sb.AppendLine("],");
        sb.Append(" \"cameras\": [");
        for (int i = 0; i < CAMS.Length; i++)
        {
            if (CAMS[i].id == "POV_Evening" && v02Cam) { sb.Append((i > 0 ? ", " : "") + "{\"id\": \"CM_A01_" + CAMS[i].id + "\", \"pos\": " + J(v02Pos) + ", \"forward\": " + J(v02Rot * Vector3.forward) + ", \"vfov\": " + J(v02Fov, "F2") + ", \"from\": \"V02 01's first camera (A_V02_Bake.anim)\"}"); continue; }
            sb.Append((i > 0 ? ", " : "") + "{\"id\": \"CM_A01_" + CAMS[i].id + "\", \"pos\": " + J(CAMS[i].pos) + ", \"aim\": " + J(CAMS[i].aim) + ", \"vfov\": " + J(CAMS[i].vfov, "F1") + "}");
        }
        sb.AppendLine("]");
        sb.AppendLine("}");
        string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../../ImPossible-Characters/docs/checks/ingame/anim01_r3_unity.json"));
        File.WriteAllText(path, sb.ToString());
        PoseAt(pd, 0);
        return sb.ToString();
    }

    // ---------------------------------------------------------------- the bars (user 11-13 20:00, fix 6)
    static readonly SortedDictionary<string, int[]> barStat = new SortedDictionary<string, int[]>();   // shot -> frames looked at, frames with something over a bar, worst pixel count, its frame, frames with a faint glow, brightest value
    /// <summary>Renders frames [from, from + count) every step-th at 480 x 270 with the bars on and the text off, and counts
    /// the pixels of the two bars (20 rows of each) that something is drawn over (a channel above 48 of 255). A fainter
    /// glow (13-48) is counted apart: the camera's bloom spreads a few levels of light from a bright picture into the bars
    /// here, because the capture draws the bars before the post-processing (in Play they are an overlay, after it). plane: where the bars' plane sits (-1 = as in the
    /// movie, 2 % behind the near plane; 0.3 = the r2 fault, to show that this check sees it). from = 0 starts a new
    /// count; every call writes docs/checks/ingame/outName with what it has so far.</summary>
    public static string Bars(int from, int count, int step = 1, float plane = -1f, string outName = "anim01_r3_bars.json")
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        if (from == 0) barStat.Clear();
        var pd = Director(); var skins = Skins(); foreach (var sk in skins) sk.forceMatrixRecalculationPerRender = true;
        var sh = new Shooter(true); sh.planeOverride = plane;
        var texts = Find(CANVAS).GetComponentsInChildren<TMP_Text>(true); foreach (var x in texts) x.enabled = false;
        const int W = 480, H = 270, ROWS = 20;
        var rt = new RenderTexture(W, H, 24); var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        int last = Mathf.Min(from + count, FRAMES);
        for (int f = from; f < last; f += step)
        {
            double t = f / 30.0; PoseAt(pd, t); sh.ToShot(t); sh.Render(rt);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null;
            var px = tex.GetPixels32(); int bad = 0, faint = 0, top = 0;
            for (int y = 0; y < ROWS; y++) for (int x = 0; x < W; x++)
                for (int side = 0; side < 2; side++)
                {
                    var a = px[(side == 0 ? y : H - 1 - y) * W + x]; int m = Mathf.Max(a.r, Mathf.Max(a.g, a.b));
                    if (m > 48) bad++; else if (m > 12) faint++; if (m > top) top = m;
                }
            string k = SHOT[ShotAt(t)]; if (!barStat.ContainsKey(k)) barStat[k] = new[] { 0, 0, 0, -1, 0, 0 };
            var st = barStat[k]; st[0]++; if (bad > 0) st[1]++; if (bad > st[2]) { st[2] = bad; st[3] = f; } if (faint > 0) st[4]++; if (top > st[5]) st[5] = top;
        }
        foreach (var x in texts) x.enabled = true;
        sh.Done(); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
        foreach (var sk in skins) sk.forceMatrixRecalculationPerRender = false;
        int looked = 0, leaking = 0; foreach (var kv in barStat) { looked += kv.Value[0]; leaking += kv.Value[1]; }
        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine(" \"tool\": \"Anim01GameBuild.Bars (Unity game project, Edit mode: the movie's own render path at 480 x 270, bars on, text off)\",");
        sb.AppendLine(" \"date\": \"" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\",");
        sb.AppendLine(" \"what\": \"pixels of the two black bars (20 rows of each, of 21.6) with something drawn over them (a channel above 48 of 255); a faint glow (13-48) is counted apart: the camera's bloom spreads a few levels from a bright picture into the bars in this capture, where the bars are drawn before the post-processing (in Play they are an overlay, after it)\",");
        sb.AppendLine(" \"bars_plane\": \"" + (plane > 0f ? J(plane) + " m in front of the lens (the r2 setting)" : "2 % behind the near plane (the movie's setting)") + "\", \"frames_up_to\": " + last + ", \"every\": " + step + ",");
        sb.Append(" \"per_shot\": {"); bool first = true;
        foreach (var kv in barStat) { sb.Append((first ? "" : ", ") + "\"" + kv.Key + "\": {\"frames\": " + kv.Value[0] + ", \"frames_with_something_over_the_bars\": " + kv.Value[1] + ", \"worst_pixels\": " + kv.Value[2] + (kv.Value[3] >= 0 ? ", \"worst_frame\": " + kv.Value[3] : "") + ", \"frames_with_a_faint_glow\": " + kv.Value[4] + ", \"brightest_value_of_255\": " + kv.Value[5] + "}"); first = false; }
        sb.AppendLine("},");
        sb.AppendLine(" \"frames\": " + looked + ", \"frames_with_something_over_the_bars\": " + leaking + ", \"pass\": " + (leaking == 0 ? "true" : "false"));
        sb.AppendLine("}");
        File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../../ImPossible-Characters/docs/checks/ingame", outName)), sb.ToString());
        return sb.ToString();
    }
}
