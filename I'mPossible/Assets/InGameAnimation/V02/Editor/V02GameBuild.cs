// V02 ("No Known Address", 50.70 s since r4; r3 was 47.93 s, r2 44.63 s) in the real room: the game project's scene PostOffice_animate3 (user 11-14 03:10,
// docs/shots/v02.md). As V01 (V01GameBuild.cs): the motion is not made here. CharacterTest (Assets/01_Scenes/V02,
// V02Build.Bake) writes the finished cutscene down after the Synty clips, the door-push arm rig, the face driver, the
// look-at and the head calm have run, as one clip of our own:
//   A_V02_Bake.anim   paths "Emilia/..." (root in the room's metres, every bone, every blend shape), "Props/..." (the hand
//                     letter and the desk letter), "Door/PR_DoorHinge" (the push's turn), "Cams/..." (nine shot cameras)
//   V02_bake.json     cuts, shot names, the texts as spans, the letters' meshes and materials, the stand-in hinge
// This file puts that into animate3 under one root "V02":
//   Scene()     root V02 (Animator), Emilia (PF_Emilia 1.1x, her own Animator and drivers off), the two letters with the
//               envelope's face picture (r7, user 11-15; TMP words before), ten cameras (06 is Bodhi's desk clock, made here: user
//               11-14 02:10), the door follower (the team's leaf turns with the baked hinge), the evening (Anim01Look with
//               the team's S02 evening and the desk clock at 5:48), what is switched off while V02 runs, bars and texts,
//               and the floor lift (V02Ground: the real tiles and rug are 7.5 and 18 mm above CharacterTest's floor)
//   Timeline()  TL_V02: Cinemachine cuts, the baked clip, the desk's front row away in the inserts 03 and 09, texts
//   Sheet() / Movie() / Reload(): Edit mode, like V01GameBuild
// Everything this file adds to the scene is under "V02", "Timeline_V02" and "V02_Text". Team objects are only switched
// while V02 is sampled or played (V01Look, Anim01Look, V02DoorFollow put them back) and are back when the scene is reloaded.
// Bodhi's hands in 03, 07 and 09 are the hands chat's prefabs and clips (board V->H-07, 11-14 04:14): Arms() below.
// r3 (user 11-14 05:15 and 06:40; the motion is CharacterTest's, baked): 07 lasts 1.5 s longer and his fingers twitch twice,
// 01 is on the letter in her hand, she laughs in 05 (closed smile eyes: V01SmileEyes, as V01), her hand goes down onto the
// letter in 09 and the cut to 10 comes once she is upright again, she looks at him 0.7 s before she turns, and the door
// swings shut behind her: V02 now ends with the door CLOSED (r2 ended with it open, where the game's Open() puts it).
// r4 (user 11-14, r4 and r4b): 01 is Bodhi's point of view in one take (0-7.07 s, everything after it 2.767 s later): his
// desk with the stamp in his right hand and the letter before him, the door swings INTO the room (the baked hinge turns
// negative; V02DoorFollow turns the team's leaf the same way) and she walks in from the hall, a glance at the red desk
// clock (the camera is baked on the middle of its face) and back to her. His hands in 01: BodhiArms_01 below.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using Unity.Cinemachine;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

public static class V02GameBuild
{
    public const string DIR = "Assets/InGameAnimation/V02/";
    public const string SCENE = "Assets/Scenes/PostOffice_animate3.unity";
    public const string TL = DIR + "TL_V02.playable", BAKE = DIR + "A_V02_Bake.anim", DATA = DIR + "V02_bake.json";
    public const string ROOT = "V02", DIRECTOR = "Timeline_V02", CANVAS = "V02_Text";
    const string EMILIA = "Assets/InGameAnimation/Characters/Emilia/Prefabs/PF_Emilia.prefab";
    const string BODHI = "Assets/InGameAnimation/Characters/Bodhi/";
    const string FONT = "Assets/Fonts/AlegreyaSans-Bold SDF.asset";                // captions, as V01
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ---------------------------------------------------------------- the letter and its words
    // The envelope's words (user 11-14 02:10 "NO KNOWN ADDRESS 로 그대로 둘께"), printed on the letter's top face in the
    // team's envelope font and ink (PostOfficeS02Controller's "S02 Envelope Overlay": AlegreyaSans-BoldItalic, (.16, .12, .09)).
    public const string ENVELOPE_WORDS = "NO KNOWN ADDRESS";
    const string ENVELOPE_FONT = "Assets/Fonts/AlegreyaSans-BoldItalic SDF.asset";
    static readonly Color ENVELOPE_INK = new Color(0.16f, 0.12f, 0.09f);
    const float WORDS_WIDTH = 0.80f;      // of the letter's long side
    // The letter: CharacterTest's cube in the team's envelope paper colour (Envelope_New_Normal "Solid_paper_cream"), so it
    // reads as one of the room's envelopes. Our own material (the team's FBX is not referenced).
    const string LETTER_MAT = DIR + "Props/M_Prop_Letter.mat";
    static readonly Color LETTER_PAPER = new Color(0.910f, 0.839f, 0.733f);
    // r7 (user 11-15 14:40): the envelope's face is a picture (Higgsfield gpt_image_2_6 from our prompt, laid on this paper
    // colour by tools/shots/letter_face_compose.ps1; record docs/checks/ingame/letter_v02_face.json). It lies on the top face
    // in place of the TMP words; the words come back only if the picture is missing.
    const string FACE_TEX = DIR + "Props/T_Prop_Letter_V02_Face.png";
    const string FACE_MAT = DIR + "Props/M_Prop_Letter_V02_Face.mat";
    const float FACE_ABOVE = 0.0004f;     // m above the paper, as the words were
    // The real green blotter's top is 0.8115 (a flat plane, MCP probe 11-14); CharacterTest's stand-in was 0.814, where the desk
    // letter lay 1 mm above it. Both letters come down 2.5 mm so the desk letter lies 1 mm above the real one.
    const float LETTERS_DOWN = 0.0025f;

    // ---------------------------------------------------------------- shot 06: Bodhi's desk clock (user 11-14 02:10)
    // "Bodhi's eyes go to the clock": from his eye (V02's POV in CharacterTest) to the team's red quartz clock on his desk's
    // left, its face turned toward his chair (21 deg off the line to his eye). The hands read 5:48, a minute after the time
    // card "5:47 PM" (proposal 11-14 03:05; the user may give another time: CLOCK_MINUTES).
    const string CLOCK = "H3 Chapter Flow/Clock/QuartzClock_FBX";
    public const float CLOCK_MINUTES = 17 * 60 + 48;
    static readonly Vector3 POV = new Vector3(-1.42f, 1.58f, 3.28f);
    public static Vector3 ClockCamPos = POV; public static float ClockFov = 13f;     // as CharacterTest's 06 on the wall clock

    // ---------------------------------------------------------------- the evening (Anim01Look; the team's S02 evening,
    // PostOfficeS02Controller.ApplyEveningLighting: sun (1, .67, .40) x 3 at (18, 235, 0), lamp (1, .76, .43) x 2.2, plus
    // Anim01's last frame: the painting outside tinted, the desk lamp's bulb lit (docs/shots/anim01.md))
    static readonly Color EVE_SUN = new Color(1f, 0.67f, 0.40f), EVE_LAMP = new Color(1f, 0.76f, 0.43f), EVE_BACK = new Color(0.55f, 0.45f, 0.47f);
    const float EVE_PITCH = 18f, EVE_YAW = 235f, EVE_SUN_I = 3f, EVE_LAMP_I = 2.2f;

    // ---------------------------------------------------------------- what is off while V02 runs
    public static readonly string[] HIDE = {
        "Character_BusinessMan_Suit_01", "Character_Male_Jacket_01", "S1 Opening/NPCs",    // the scene's people: only the game flow poses them (T-pose here)
        "H4 S06 Emilia Bag", "S06EmiliaObj", "S10Basket/S10_FifthBasket",                // later chapters' things (S06, S10)
        "S1 Opening/Emilia Coffee Cup", "Directional Light/volumeLight" };              // the team's S02 evening: the morning cup away, the daytime light volumes off
    static readonly string[] OTHER_ROOTS = { "Anim01", "Anim01_Text", "V01", "V01_Text" };
    // Inserts 03 and 09: she is cheated 73 cm further in (CharacterTest: letter01's desk is lower and nearer), which puts her
    // where the desk's front row stands. As V01's 06 and 09, that row is away for those two shots (active flag only, only
    // while the Timeline runs).
    static readonly string[] FRONT_ROW = { "box2/boxempty (1)", "box2/boxempty (2)", "box2/boxempty (3)", "box2/Mail_Stack_3 (1)", "box2/Mail_Stack_3 (2)", "box2/Mail_Stack_3 (3)" };
    const string FRONT_NOTES = "box2/boxnote";
    const string DOOR_LEAF = "PostalOffice_MODELS/Staff_Only_Door/Staff_Door_Model/Staff_Door_ROOT/Wooden_Door", DOOR_HINGE = "H3 Chapter Flow/Anchors/Door Hinge";

    // Bodhi's hands (hands chat, board V->H-07, in the game project 11-14 04:14; user 03:46 "추천안으로 확정"): prefabs and
    // clips in Characters/Bodhi, no team code (the Timeline plays the clips), placed as the hands chat gives them (yaw 180):
    //   07      PF_Bodhi_FPArms_V02 (1.4x) at (-1.42, 0.808, 3.3531): Rest laid so that its loop seam (frame 0) falls on
    //           30.0 s, the twitch (0.6 s; its first and last frame are Rest's frame 0) from 30.0 s. r3 (user 11-14 05:15:
    //           07 is 1.5 s longer and the fingers twitch twice, "as if he were thinking"): Rest's frame 0 held for 0.5 s
    //           (the 3 s loop would not be back on frame 0 for the second twitch; it only breathes), the twitch again from
    //           31.1 s at 0.9x (0.667 s, so the two are not one move copied), then Rest from frame 0 to the cut
    //   03, 09  PF_Bodhi_FPArms_V02_Insert (the 1.15x copy) at (-1.400, 0.828, 3.2531), uniform scale 0.82143, InsertRest (a loop)
    //   01      r5 (user 11-15 "V02 01의 보디 손을 손 채팅이 끝낸 멈칫 클립으로 지금 바꿔줘"; hands chat's answer to V->H-08,
    //           11-14 14:02/14:11): PF_Bodhi_FPArms_V02 (as 07) with A_Bodhi_FP_V02_Flinch from 0.0 s (2.0 s: a breath at
    //           0.43 s, the stamp hand freezes and lifts 2.2 cm at 0.87-1.0 s as the door opens, eases to 1.4 cm by 1.3 s),
    //           its last frame held to the cut. Its frame 0 is Work_A's frame 0, the r4 stand-in (PF_Bodhi_FPArms_Anim01,
    //           Work_A frame 0 held), so the first picture is the same. He is out of the picture once his eyes go up to the
    //           door (V02GameCheck r5.bodhi_hands_01)
    // Both carry copies of the team's top letter and Return stamp, at the same place in the room (nothing jumps at the cuts
    // into and out of 03 and 09). The team's own (TEAM_PROPS, standing 25 cm away) are not drawn while V02 runs
    // (V02PropsHide, forceRenderingOff as the game arms' BodhiFPArms.hideWhileShown); no other shot sees that part of the desk.
    public const double TWITCH = 32.7667, TWITCH_LEN = 0.6, TWITCH2 = 33.8667, TWITCH2_SPEED = 0.9;
    public const string FLINCH = "A_Bodhi_FP_V02_Flinch"; public const double FLINCH_LEN = 2.0;
    sealed class ArmClip { public string clip; public double from, to, clipIn, speed = 1.0; public bool endOnSeam, hold; }
    sealed class Arm { public string name, prefab; public Vector3 pos; public float scale; public int[] shots; public ArmClip[] clips; }
    static Arm[] Arms()
    {
        return new[] {
            new Arm { name = "BodhiArms_07", prefab = "PF_Bodhi_FPArms_V02", pos = new Vector3(-1.42f, 0.808f, 3.3531f), scale = 1f, shots = new[] { 6 }, clips = new[] {
                new ArmClip { clip = "A_Bodhi_FP_V02_Rest", from = CutT(6), to = TWITCH, endOnSeam = true },
                new ArmClip { clip = "A_Bodhi_FP_V02_Twitch", from = TWITCH, to = TWITCH + TWITCH_LEN },
                new ArmClip { clip = "A_Bodhi_FP_V02_Rest", from = TWITCH + TWITCH_LEN, to = TWITCH2, hold = true },
                new ArmClip { clip = "A_Bodhi_FP_V02_Twitch", from = TWITCH2, to = TWITCH2 + TWITCH_LEN / TWITCH2_SPEED, speed = TWITCH2_SPEED },
                new ArmClip { clip = "A_Bodhi_FP_V02_Rest", from = TWITCH2 + TWITCH_LEN / TWITCH2_SPEED, to = CutT(7) } } },
            new Arm { name = "BodhiArms_03_09", prefab = "PF_Bodhi_FPArms_V02_Insert", pos = new Vector3(-1.400f, 0.828f, 3.2531f), scale = 0.82143f, shots = new[] { 2, 8 }, clips = new[] {
                new ArmClip { clip = "A_Bodhi_FP_V02_InsertRest", from = CutT(2), to = CutT(3) },
                new ArmClip { clip = "A_Bodhi_FP_V02_InsertRest", from = CutT(8), to = CutT(9) } } },
            new Arm { name = "BodhiArms_01", prefab = "PF_Bodhi_FPArms_V02", pos = new Vector3(-1.42f, 0.808f, 3.3531f), scale = 1f, shots = new[] { 0 }, clips = new[] {
                new ArmClip { clip = FLINCH, from = 0.0, to = FLINCH_LEN },
                new ArmClip { clip = FLINCH, from = FLINCH_LEN, to = CutT(1), clipIn = FLINCH_LEN, hold = true } } },
        };
    }
    public static readonly string[] ARM_NAMES = { "BodhiArms_07", "BodhiArms_03_09", "BodhiArms_01" };
    public static readonly int[][] ARM_SHOTS = { new[] { 6 }, new[] { 2, 8 }, new[] { 0 } };
    public static readonly string[] TEAM_PROPS = {
        "S1 Opening/Letter Pile/Letter 1/letternew",
        "S1 Opening/ReturnStamp/Stamp_Set/Stamp_Set_Model/Stamp_Set_ROOT/Stamp_Base",
        "S1 Opening/ReturnStamp/Stamp_Set/Stamp_Set_Model/Stamp_Set_ROOT/Ink_Pad",
        "S1 Opening/ReturnStamp/Stamp_Set/Stamp_Set_Model/Stamp_Set_ROOT/Stamp_Neck",
        "S1 Opening/ReturnStamp/Stamp_Set/Stamp_Set_Model/Stamp_Set_ROOT/Stamp_Handle",
        "S1 Opening/ReturnStamp/Stamp Label RETURN" };

    // ---------------------------------------------------------------- the baked data
    [Serializable] public class Span { public int a, b; public string text; }
    [Serializable] public class TextDef { public float size; public string color, align, font, style; public float[] anchor_min, anchor_max, offset_min, offset_max; public Span[] spans; }
    [Serializable] public class TextSet { public TextDef Line, Step, Note; }
    [Serializable] public class PropDef { public string name, mesh, mesh_name; public string[] materials; }
    [Serializable] public class Bar { public string name; public float[] anchor_min, anchor_max; }
    [Serializable] public class Data { public string source; public float end; public int frames; public float stage_scale; public float[] cut; public string[] shots; public string[] cams_left_out; public float emilia_scale_in_stage; public float[] door_hinge, door_leaf_size; public PropDef[] props; public TextSet text; public Bar[] letterbox; }
    static Data data;
    public static Data D() { if (data == null) data = JsonUtility.FromJson<Data>(File.ReadAllText(DATA)); return data; }
    public static int Frames { get { return D().frames - 1; } }
    /// <summary>The frame where CharacterTest's Timeline cut. Its shot clips start at the float cut times, so a cut lands on
    /// the first frame at or after (float)cut: 11.8 cut at frame 355, not 354 (11.8f is above 354/30), and 4.3, 23.6, 29.6
    /// also one frame later than rounding. Everything baked switches on these frames (her cheat into the insert 03 at 355:
    /// with rounded cuts the 03 camera showed her one frame before she was moved, 11-14 04:00).</summary>
    public static long CutFrame(int i)
    {
        var c = D().cut; if (i <= 0) return 0; if (i >= c.Length - 1) return (long)Math.Round(c[c.Length - 1] * 30.0);
        double s = (double)(float)c[i]; long f = (long)Math.Ceiling(s * 30.0 - 1e-9);
        while (f / 30.0 < s) f++; while (f > 0 && (f - 1) / 30.0 >= s) f--; return f;
    }
    public static double CutT(int i) { return CutFrame(i) / 30.0; }
    public static int ShotAt(double t) { var c = D().cut; int i = 0; long f = (long)Math.Round(t * 30.0); while (i < c.Length - 2 && f >= CutFrame(i + 1)) i++; return i; }

    // ---------------------------------------------------------------- helpers
    public static GameObject Find(string name)
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name == name) return go;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t.gameObject;
        }
        return null;
    }
    public static Transform Path(string path)
    {
        int i = path.IndexOf('/'); string head = i < 0 ? path : path.Substring(0, i);
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == head) return i < 0 ? go.transform : go.transform.Find(path.Substring(i + 1));
        return null;
    }
    static GameObject Child(Transform parent, string name) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
    /// <summary>A clip from a to b, both snapped to the 30 fps grid.</summary>
    static void Dur(TimelineClip c, double a, double b) { a = Math.Round(a * 30.0) / 30.0; b = Math.Round(b * 30.0) / 30.0; c.start = a; double d = b - a; while (a + d > b) d -= 1e-12; c.duration = d; }
    static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString("#" + hex, out c); return c; }
    static Sprite WhiteSprite() { return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/InGameAnimation/Anim01/Props/T_Anim01_White.png"); }
    static AnimationCurve Curve(AnimationClip clip, string path, string prop)
    { foreach (var b in AnimationUtility.GetCurveBindings(clip)) if (b.path == path && b.propertyName == prop) return AnimationUtility.GetEditorCurve(clip, b); return null; }
    static Vector3 ClockFace() { var h = Path(CLOCK + "/HourArm"); return h != null ? h.position : new Vector3(-0.209f, 1.036f, 2.946f); }

    static Material LetterMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(LETTER_MAT);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Prop_Letter" };
            AssetDatabase.CreateAsset(m, LETTER_MAT);
        }
        m.SetColor("_BaseColor", LETTER_PAPER); if (m.HasProperty("_Color")) m.SetColor("_Color", LETTER_PAPER);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(m); return m;
    }

    /// <summary>The envelope face material (URP Lit, the picture as base map, the paper's smoothness), or null without the picture.</summary>
    static Material FaceMaterial()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(FACE_TEX); if (tex == null) return null;
        var m = AssetDatabase.LoadAssetAtPath<Material>(FACE_MAT);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Prop_Letter_V02_Face" };
            AssetDatabase.CreateAsset(m, FACE_MAT);
        }
        m.SetTexture("_BaseMap", tex); if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        m.SetColor("_BaseColor", Color.white); if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(m); return m;
    }

    // ================================================================ scene
    public static string Scene()
    {
        if (EditorApplication.isPlaying) return "stop Play first";
        var sb = new StringBuilder(); data = null; var d = D();
        var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (active.path != SCENE && active.isDirty) return "the open scene has unsaved changes: tell the user first";
        // always from disk: sampling (Sheet, Movie, the check) switches team objects without marking the scene dirty, and the
        // save below would keep them (11-14 03:45: seven team objects were saved switched off this way; put back from animate2)
        active = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single); sb.AppendLine("opened the scene from disk");
        foreach (string old in new[] { ROOT, DIRECTOR, CANVAS })
        { var go = Find(old); if (go != null) { UnityEngine.Object.DestroyImmediate(go); sb.AppendLine("removed " + old); } }

        var dirGo = new GameObject(DIRECTOR); var pd = dirGo.AddComponent<PlayableDirector>();
        pd.playOnAwake = false; pd.extrapolationMode = DirectorWrapMode.Hold; pd.timeUpdateMode = DirectorUpdateMode.GameTime;
        var root = new GameObject(ROOT); var ra = root.AddComponent<Animator>(); ra.applyRootMotion = false; ra.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // our own camera for the Cinemachine track (the team's Main Camera is left alone); its Camera stays off
        var main = Camera.main;
        var camGo = Child(root.transform, "V02_Camera"); var cam = camGo.AddComponent<Camera>(); if (main != null) cam.CopyFrom(main); cam.enabled = false;
        var uacdMain = main != null ? main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
        var uacd = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (uacdMain != null) { uacd.renderPostProcessing = uacdMain.renderPostProcessing; uacd.antialiasing = uacdMain.antialiasing; uacd.antialiasingQuality = uacdMain.antialiasingQuality; uacd.renderShadows = uacdMain.renderShadows; }
        camGo.AddComponent<CinemachineBrain>();

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BAKE); if (clip == null) return "missing " + BAKE;
        var bindings = AnimationUtility.GetCurveBindings(clip);

        // cameras: the baked ones take pose and lens from the clip (V01CamLens copies the keyed field of view into the lens);
        // 06 is placed here on the desk clock
        var cams = Child(root.transform, "Cams");
        for (int i = 0; i < d.shots.Length; i++)
        {
            string n = "CM_" + (i + 1).ToString("00"); var go = Child(cams.transform, n); var cm = go.AddComponent<CinemachineCamera>(); cm.Priority = 0;
            var lens = cm.Lens; lens.NearClipPlane = 0.03f; lens.FarClipPlane = 200f;
            bool baked = Array.IndexOf(d.cams_left_out ?? new string[0], n) < 0;
            if (baked)
            {
                var c = Curve(clip, "Cams/" + n, "field of view"); if (c != null) { lens.FieldOfView = c.Evaluate((float)CutT(i)); if (c.length > 1) sb.AppendLine(n + ": the lens moves in the clip (" + c.length + " keys)"); }
                cm.Lens = lens;
                var cc = go.AddComponent<Camera>(); cc.enabled = false; cc.fieldOfView = lens.FieldOfView; cc.nearClipPlane = 0.03f; go.AddComponent<V01CamLens>();
            }
            else
            {
                lens.FieldOfView = ClockFov; cm.Lens = lens;
                go.transform.position = ClockCamPos; go.transform.rotation = Quaternion.LookRotation(ClockFace() - ClockCamPos, Vector3.up);
                sb.AppendLine(n + ": the desk clock from " + ClockCamPos.ToString("F3") + " at " + ClockFace().ToString("F3") + ", vertical fov " + ClockFov.ToString("F1", Inv));
            }
        }

        // Emilia: the prefab at the game's 1.1x. The clip is the finished pose, so her own Animator and drivers are off.
        var emiPf = AssetDatabase.LoadAssetAtPath<GameObject>(EMILIA); if (emiPf == null) return "missing " + EMILIA;
        var emi = (GameObject)PrefabUtility.InstantiatePrefab(emiPf, root.transform); emi.name = "Emilia"; emi.transform.localScale = Vector3.one * d.emilia_scale_in_stage;
        int off = 0;
        foreach (var mb in emi.GetComponents<MonoBehaviour>()) if (mb != null && mb.GetType().Name.StartsWith("Character")) { mb.enabled = false; off++; }
        var ea = emi.GetComponent<Animator>(); if (ea != null) ea.enabled = false;
        sb.AppendLine("Emilia: scale " + d.emilia_scale_in_stage + ", drivers off " + off + ", own Animator off");

        // the letters (CharacterTest's cubes, the team's envelope paper), each with the envelope's face picture on its top
        // face (r7; the TMP words before)
        var props = Child(root.transform, "Props"); props.transform.localPosition = new Vector3(0f, -LETTERS_DOWN, 0f);
        var mat = LetterMaterial(); var faceMat = FaceMaterial(); var wordsFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ENVELOPE_FONT);
        foreach (var p in d.props)
        {
            if (p.mesh_name != "Cube") { sb.AppendLine("unexpected prop mesh " + p.mesh_name + " for " + p.name); continue; }
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); go.transform.SetParent(props.transform, false);
            go.name = p.name; go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            // the size the clip gives it (constant): the words are made at that size so they keep their own proportions
            var s = new Vector3(Curve(clip, "Props/" + p.name, "m_LocalScale.x").Evaluate(0f), Curve(clip, "Props/" + p.name, "m_LocalScale.y").Evaluate(0f), Curve(clip, "Props/" + p.name, "m_LocalScale.z").Evaluate(0f));
            go.transform.localScale = s;
            sb.AppendLine(faceMat != null ? Face(go.transform, s, faceMat) : Words(go.transform, s, wordsFont));
        }

        // r6 (user 11-15): Bodhi's cup, the paper crane and the letters that landed in the trays stay where Anim01 leaves them
        sb.AppendLine(DeskThings(root.transform));

        // the door: the stand-in hinge the clip turns, and the follower that turns the team's leaf by it
        var doorGo = Child(root.transform, "Door"); var hingeGo = Child(doorGo.transform, "PR_DoorHinge");
        if (d.door_hinge != null && d.door_hinge.Length == 3) hingeGo.transform.localPosition = new Vector3(d.door_hinge[0], d.door_hinge[1], d.door_hinge[2]);
        var follow = doorGo.AddComponent<V02DoorFollow>(); follow.bakedHinge = hingeGo.transform; follow.leaf = Path(DOOR_LEAF); follow.hinge = Path(DOOR_HINGE);
        if (follow.leaf == null || follow.hinge == null) sb.AppendLine("DOOR NOT FOUND: leaf " + (follow.leaf != null) + ", hinge " + (follow.hinge != null));
        else { follow.Capture(); sb.AppendLine("door: the team's leaf turns about its hinge anchor " + follow.hinge.position.ToString("F3") + " (stand-in hinge " + hingeGo.transform.position.ToString("F3") + ")"); }

        // the real floor under her: CharacterTest's floor is y 0, the room's tiles and the rug in front of the desk are higher
        {
            var gr = Child(root.transform, "Ground").AddComponent<V02Ground>(); gr.director = pd;
            gr.lifted = new[] { emi.transform, props.transform.Find("PR_Letter_Hand") };
            sb.AppendLine(GroundCurve(gr, clip, root.transform, d));
        }

        // what is switched off in the room while V02 runs
        var look = Child(root.transform, "Look").AddComponent<V01Look>(); var hide = new List<GameObject>();
        foreach (string h in HIDE) { var t = Path(h); if (t == null) sb.AppendLine("hide: no " + h); else hide.Add(t.gameObject); }
        foreach (string h in OTHER_ROOTS) { var t = Path(h); if (t != null) hide.Add(t.gameObject); }
        look.hide = hide.ToArray();

        // closed smile eyes (r3: the Laugh in 05): lashes hidden, lids and eyeballs in skin colour while the arcs show, as
        // CharacterFacial52 does in CharacterTest (the clip only switches the arc mesh; V01GameBuild r7c)
        {
            var smile = Child(root.transform, "SmileEyes").AddComponent<V01SmileEyes>();
            var hideR = new List<Renderer>(); var skinR = new List<Renderer>(); string hideNames = "Lash", skinNames = "UpperLid, Sclera, Iris, Highlight";
            var f52 = emi.GetComponent("CharacterFacial52");
            if (f52 != null)
            {
                var ty = f52.GetType(); Func<string, object> F = n => { var fi = ty.GetField(n); return fi != null ? fi.GetValue(f52) : null; };
                if (F("smileSkinColor") is Color) smile.skinColor = (Color)F("smileSkinColor"); if (F("smileSkinShade") is float) smile.skinShade = (float)F("smileSkinShade");
                if (F("smileHideMeshNames") is string) hideNames = (string)F("smileHideMeshNames"); if (F("smileSkinMeshNames") is string) skinNames = (string)F("smileSkinMeshNames");
                var arcsArr = F("smileEyeArcs") as Renderer[]; if (arcsArr != null && arcsArr.Length > 0) smile.arcs = arcsArr[0];
            }
            foreach (var r in emi.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("SmileEyes")) { if (smile.arcs == null) smile.arcs = r; continue; }
                foreach (var p in hideNames.Split(',')) if (p.Trim().Length > 0 && r.name.Contains(p.Trim())) { hideR.Add(r); break; }
                foreach (var p in skinNames.Split(',')) if (p.Trim().Length > 0 && r.name.Contains(p.Trim())) { skinR.Add(r); break; }
            }
            smile.hide = hideR.ToArray(); smile.skin = skinR.ToArray();
            sb.AppendLine("smile eyes: arcs " + (smile.arcs != null ? smile.arcs.name : "none") + ", hide " + hideR.Count + ", skin " + skinR.Count);
        }

        // the evening and the desk clock (Anim01Look, the same component Anim01 drives; this one holds the evening)
        {
            var evGo = Child(root.transform, "Evening"); var ev = evGo.AddComponent<Anim01Look>();
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            { if (l.type == LightType.Directional && l.name == "Directional Light") ev.sun = l; if (l.type == LightType.Point && l.name == "Point Light") ev.lamp = l; }
            var paint = Path("PostalOffice_MODELS/Golden Sunset Over a Tuscan Town_0"); ev.backdrop = paint != null ? paint.GetComponent<SpriteRenderer>() : null;
            ev.hourHand = Path(CLOCK + "/HourArm"); ev.minuteHand = Path(CLOCK + "/MinuteArm");
            var lampT = Path("PostalOffice_MODELS/Desk_lamp_01/default"); var lampR = lampT != null ? lampT.GetComponent<Renderer>() : null;
            if (lampR != null)
            {
                var lm = lampR.sharedMaterials; int slot = -1; for (int i = 0; i < lm.Length; i++) if (lm[i] != null && lm[i].name.StartsWith("FFEB3B")) slot = i;
                var on = AssetDatabase.LoadAssetAtPath<Material>("Assets/InGameAnimation/Anim01/Props/M_Anim01_BulbOn.mat"); var offM = AssetDatabase.LoadAssetAtPath<Material>("Assets/InGameAnimation/Anim01/Props/M_Anim01_BulbOff.mat");
                if (slot >= 0 && on != null && offM != null) { ev.bulbRenderer = lampR; ev.bulbSlot = slot; ev.bulbOn = on; ev.bulbOff = offM; sb.AppendLine(Anim01GameBuild.LampBall(ev, evGo.transform, lampR, slot)); }
                else sb.AppendLine("lamp bulb: slot " + slot + ", materials " + (on != null) + " " + (offM != null));
            }
            ev.Capture();
            ev.drive = 1f; ev.sunPitch = EVE_PITCH; ev.sunYaw = EVE_YAW; ev.sunIntensity = EVE_SUN_I; ev.sunColor = EVE_SUN;
            ev.lampIntensity = EVE_LAMP_I; ev.lampColor = EVE_LAMP; ev.backdropTint = EVE_BACK; ev.hazeAlpha = 0f; ev.shaftAlpha = 0f; ev.bulb = 1f;
            ev.clockMinutes = CLOCK_MINUTES; ev.deskLevel = 0f; ev.towerLevel = 0f; ev.stampStep = 0f;
            // the second hand ticks (off the 12-6 line of the hour hand, one tick in the shot)
            var tick = evGo.AddComponent<V02ClockTick>(); tick.hand = Path(CLOCK + "/SeecondArm"); tick.director = pd; tick.Capture();
            if (tick.hand == null) sb.AppendLine("desk clock second hand not found");
            sb.AppendLine("evening: sun " + (ev.sun != null) + ", lamp " + (ev.lamp != null) + ", painting " + (ev.backdrop != null) + ", clock hands " + (ev.hourHand != null && ev.minuteHand != null) + " at " + Mathf.FloorToInt(CLOCK_MINUTES / 60) + ":" + ((int)CLOCK_MINUTES % 60).ToString("00") + ", bulb " + (ev.bulbRenderer != null));
        }

        // Bodhi's hands: off until the Timeline turns them on in their shots
        var hands = Child(root.transform, "BodhiHands");
        foreach (var a in Arms())
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(BODHI + "Prefabs/" + a.prefab + ".prefab");
            if (pf == null) { sb.AppendLine("no prefab " + a.prefab + ": " + a.name + " left out"); continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, hands.transform); go.name = a.name;
            go.transform.SetPositionAndRotation(a.pos, Quaternion.Euler(0, 180, 0)); go.transform.localScale = Vector3.one * a.scale;
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; go.SetActive(false);
            int mb = 0; foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) if (m != null) mb++;
            sb.AppendLine("Bodhi's hands " + a.name + ": " + a.prefab + " at " + go.transform.position.ToString("F4") + ", scale " + go.transform.lossyScale.x.ToString("F5", Inv) + ", controller " + (an.runtimeAnimatorController != null ? an.runtimeAnimatorController.name : "none") + ", scripts " + mb);
        }
        // the team's top letter and Return stamp: not drawn while V02 runs (the hands' copies stand where Stop set them down)
        {
            var ph = Child(root.transform, "TeamPropsHidden").AddComponent<V02PropsHide>(); var rs = new List<Renderer>();
            foreach (var p in TEAM_PROPS) { var t = Path(p); if (t == null) { sb.AppendLine("team prop not found: " + p); continue; } rs.AddRange(t.GetComponents<Renderer>()); }
            // r6: the rest of the team's letter pile (Anim01's PileFill copy lies there: DeskThings)
            var pileT = Path(TEAM_PILE); int nPile = 0;
            if (pileT == null) sb.AppendLine("team pile not found: " + TEAM_PILE);
            else foreach (var r in pileT.GetComponentsInChildren<Renderer>(true)) if (!rs.Contains(r)) { rs.Add(r); nPile++; }
            ph.renderers = rs.ToArray(); sb.AppendLine("team props not drawn while V02 runs: " + rs.Count + " renderers (" + nPile + " of the team's letter pile)");
        }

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
            // r8 (user 11-16): the spoken lines inside the lower black bar, a little above its middle (as V01)
            float barTop = 0.08f; foreach (var bar in d.letterbox) if (bar.name == "Letterbox_Bottom") barTop = bar.anchor_max[1];
            V01GameBuild.LineInBar(canvasGo.transform.Find("Line").GetComponent<TextMeshProUGUI>(), barTop);
            sb.AppendLine("Line: inside the lower bar (0-" + barTop.ToString("F3", Inv) + " of the height), raised " + V01GameBuild.LINE_RAISE.ToString("F3", Inv) + ", one row");
        }

        // every path of the clip must find its object
        int missing = 0; var seen = new HashSet<string>();
        foreach (var b in bindings) if (seen.Add(b.path) && root.transform.Find(b.path) == null) { missing++; if (missing <= 8) sb.AppendLine("clip path not in the scene: " + b.path); }
        sb.AppendLine("clip paths " + seen.Count + ", not found " + missing);
        root.transform.SetAsLastSibling();
        // at rest V02 is off (Anim01 and V01 share this scene); the tools and, later, the game flow switch it on
        root.SetActive(false); canvasGo.SetActive(false);
        AssetDatabase.SaveAssets();
        bool saved = EditorSceneManager.SaveScene(active);
        sb.AppendLine("saved " + saved);
        return sb.ToString();
    }

    // ---------------------------------------------------------------- r6: the desk as Anim01 leaves it (user 11-15)
    // "이음매의 카메라와 컵·종이학도 다 맞춰줘": the cut from Anim01's last frame into V02's first shows one picture. The Anim01
    // root is off while V02 runs (OTHER_ROOTS), so V02 holds still copies of what Anim01 leaves on the desk: Bodhi's takeaway
    // cup and the paper crane on its lid (Anim01GameBuild.PropsEnd: after T's time-lapse jumps), and the two letters that
    // landed in the Return and Hold trays. Those in the desk's front row trays are away with the row in 03 and 09 (Timeline).
    // Also Anim01's pick-up pile (PileFill, six letters under the hand letter, user 11-15 seam: the team's pile under it had
    // other letter edges, the only difference left at the cut, MCP pixel diff): the team's pile is not drawn while V02 runs
    // (TEAM_PILE, with the top letter the hands carry: TEAM_PROPS).
    public static readonly string[] DESK_THINGS = { "Props/PR_Cup_Bodhi", "Props/PR_Crane", "Desk/Landed_Return", "Desk/Landed_Hold", "Desk/PileFill" };
    public const string TEAM_PILE = "S1 Opening/Letter Pile";
    static string DeskThings(Transform root)
    {
        var a01 = Path(Anim01GameBuild.ROOT); if (a01 == null) return "DESK THINGS: no Anim01 root (Anim01 is built before V02)";
        var g = Child(root, "DeskThings"); var sb = new StringBuilder("desk things as Anim01 leaves them:");
        Vector3 cupP, craneP; float cupY; Quaternion craneR; Anim01GameBuild.PropsEnd(out cupP, out cupY, out craneP, out craneR);
        foreach (var p in DESK_THINGS)
        {
            var src = a01.Find(p); string n = p.Substring(p.IndexOf('/') + 1); if (src == null) { sb.Append(" no Anim01/" + p + ";"); continue; }
            var go = UnityEngine.Object.Instantiate(src.gameObject, g.transform); go.name = n; go.SetActive(true);
            go.transform.SetPositionAndRotation(src.position, src.rotation); go.transform.localScale = src.lossyScale;
            if (n == "PR_Cup_Bodhi") go.transform.SetPositionAndRotation(cupP, Quaternion.Euler(0f, cupY, 0f));
            if (n == "PR_Crane") go.transform.SetPositionAndRotation(craneP, craneR);
            sb.Append(" " + n + " " + go.transform.position.ToString("F4") + (n == "PR_Crane" ? " " + go.GetComponent<MeshFilter>().sharedMesh.name : "") + ";");
        }
        return sb.ToString();
    }
    /// <summary>The desk things that lie in a front row tray (their box centre over a front row object's box): away with the row.</summary>
    static List<GameObject> DeskThingsInFrontRow(Transform root, List<GameObject> row)
    {
        var l = new List<GameObject>(); var g = root.Find("DeskThings"); if (g == null) return l;
        foreach (Transform c in g)
        {
            var r = c.GetComponent<Renderer>(); if (r == null) continue; var p = r.bounds.center;
            foreach (var go in row)
            {
                var rr = go.GetComponentsInChildren<Renderer>(true); if (rr.Length == 0) continue; var b = rr[0].bounds; foreach (var x in rr) b.Encapsulate(x.bounds);
                if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z) { l.Add(c.gameObject); break; }
            }
        }
        return l;
    }

    /// <summary>The flat team meshes lying on the floor (the tiles, the rugs: the same test as V02GameCheck's feet), as world
    /// triangles a, b, c in a row.</summary>
    public static List<Vector3> FloorTris(Transform skip)
    {
        var tris = new List<Vector3>();
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || (skip != null && r.transform.IsChildOf(skip))) continue; var b = r.bounds;
            if (!(b.max.y < 0.08f && b.size.y < 0.08f && (b.size.x > 0.4f || b.size.z > 0.4f))) continue;
            var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
            var M = r.transform.localToWorldMatrix;
            using (var arr = Mesh.AcquireReadOnlyMeshData(mf.sharedMesh))
            {
                var md = arr[0]; var v = new NativeArray<Vector3>(md.vertexCount, Allocator.Temp); md.GetVertices(v);
                for (int s = 0; s < md.subMeshCount; s++)
                {
                    var sm = md.GetSubMesh(s); if (sm.topology != MeshTopology.Triangles) continue;
                    var idx = new NativeArray<int>(sm.indexCount, Allocator.Temp); md.GetIndices(idx, s);
                    for (int i = 0; i + 2 < idx.Length; i += 3) { tris.Add(M.MultiplyPoint3x4(v[idx[i]])); tris.Add(M.MultiplyPoint3x4(v[idx[i + 1]])); tris.Add(M.MultiplyPoint3x4(v[idx[i + 2]])); }
                    idx.Dispose();
                }
                v.Dispose();
            }
        }
        return tris;
    }

    /// <summary>The highest floor triangle over (x, z); false where there is none (outside the room).</summary>
    public static bool FloorAt(List<Vector3> tris, Vector3 p, out float y)
    {
        y = -9f; bool any = false; var P = new Vector2(p.x, p.z);
        for (int i = 0; i + 2 < tris.Count; i += 3)
        {
            Vector3 a = tris[i], b = tris[i + 1], c = tris[i + 2];
            if (p.x < Mathf.Min(a.x, Mathf.Min(b.x, c.x)) || p.x > Mathf.Max(a.x, Mathf.Max(b.x, c.x)) || p.z < Mathf.Min(a.z, Mathf.Min(b.z, c.z)) || p.z > Mathf.Max(a.z, Mathf.Max(b.z, c.z))) continue;
            Vector2 A = new Vector2(a.x, a.z), B = new Vector2(b.x, b.z), C = new Vector2(c.x, c.z);
            float den = (B.y - C.y) * (A.x - C.x) + (C.x - B.x) * (A.y - C.y); if (Mathf.Abs(den) < 1e-10f) continue;
            float l1 = ((B.y - C.y) * (P.x - C.x) + (C.x - B.x) * (P.y - C.y)) / den, l2 = ((C.y - A.y) * (P.x - C.x) + (A.x - C.x) * (P.y - C.y)) / den, l3 = 1f - l1 - l2;
            if (l1 < -1e-4f || l2 < -1e-4f || l3 < -1e-4f) continue;
            y = Mathf.Max(y, l1 * a.y + l2 * b.y + l3 * c.y); any = true;
        }
        return any;
    }

    /// <summary>V02Ground's lift: the floor under her root path in the clip (held where she walks out of the room), smoothed
    /// over 0.3 s, and 0 in the desk inserts 03 and 09 (snapped to the 30 fps grid like the shot clips).</summary>
    static string GroundCurve(V02Ground gr, AnimationClip clip, Transform root, Data d)
    {
        var tris = FloorTris(root);
        var cx = Curve(clip, "Emilia", "m_LocalPosition.x"); var cz = Curve(clip, "Emilia", "m_LocalPosition.z");
        if (cx == null || cz == null || tris.Count == 0) return "GROUND: no root curves or no floor (" + tris.Count / 3 + " triangles)";
        int n = d.frames; var h = new float[n]; float last = 0f; int none = 0; float lo = 9f, hi = -9f;
        for (int f = 0; f < n; f++)
        {
            float t = f / 30f, y; var p = root.TransformPoint(new Vector3(cx.Evaluate(t), 0f, cz.Evaluate(t)));
            if (FloorAt(tris, p, out y)) last = y; else none++;
            h[f] = last; lo = Mathf.Min(lo, last); hi = Mathf.Max(hi, last);
        }
        var keys = new List<Keyframe>(); float prev = float.NaN;
        for (int f = 0; f < n; f++)
        {
            float s = 0f; for (int k = -4; k <= 4; k++) s += h[Mathf.Clamp(f + k, 0, n - 1)]; float v = s / 9f;
            // keep a key where the lift changes (and the ends): steady stretches need none
            bool edge = f == 0 || f == n - 1 || Mathf.Abs(v - prev) > 1e-6f || (f + 1 < n && Mathf.Abs(Avg(h, f + 1) - v) > 1e-6f);
            if (edge) keys.Add(new Keyframe(f / 30f, v)); prev = v;
        }
        var curve = new AnimationCurve(keys.ToArray());
        for (int i = 0; i < curve.length; i++) AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
        for (int i = 0; i < curve.length; i++) AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
        gr.lift = curve;
        gr.zeroFrom = new[] { CutT(2), CutT(8) };
        gr.zeroTo = new[] { CutT(3), CutT(9) };
        return "ground: floor " + (tris.Count / 3) + " triangles, under her " + (lo * 1000f).ToString("F1", Inv) + ".." + (hi * 1000f).ToString("F1", Inv) + " mm (" + none + " frames outside the room hold the last), " + curve.length + " keys, 0 in 03 and 09";
    }
    static float Avg(float[] h, int f) { float s = 0f; for (int k = -4; k <= 4; k++) s += h[Mathf.Clamp(f + k, 0, h.Length - 1)]; return s / 9f; }

    /// <summary>The envelope's face picture on the letter's top face (+y of the cube): a quad over the whole face, FACE_ABOVE
    /// above the paper, the picture's long side along the letter's long side and its top towards +z, so it reads upright for
    /// whoever the letter's -z side faces, as the words did (Bodhi, once it lies on his desk). The unit quad turned like the
    /// words spans the cube's unit face, so it needs no scale of its own.</summary>
    static string Face(Transform letter, Vector3 s, Material faceMat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = "Envelope_Face"; go.transform.SetParent(letter, false);
        bool longX = s.x >= s.z;
        // the quad faces -z (+90 about x turns it up) with its picture's x on the cube's x and its picture's top on +z
        go.transform.localRotation = Quaternion.Euler(90f, longX ? 0f : 90f, 0f);
        go.transform.localPosition = new Vector3(0f, 0.5f + FACE_ABOVE / Mathf.Max(1e-5f, s.y), 0f);
        go.transform.localScale = Vector3.one;
        var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = faceMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var tex = faceMat.GetTexture("_BaseMap");
        float pic = tex != null ? (float)tex.width / tex.height : 0f, face = Mathf.Max(s.x, s.z) / Mathf.Max(1e-5f, Mathf.Min(s.x, s.z));
        return "letter " + letter.name + " " + (s * 100f).ToString("F1") + " cm: face picture " + (tex != null ? tex.width + "x" + tex.height : "none")
            + " (long : short " + pic.ToString("F4", Inv) + ", the face " + face.ToString("F4", Inv) + "), " + (FACE_ABOVE * 1000f).ToString("F1", Inv) + " mm above the paper";
    }

    /// <summary>The envelope's words on the letter's top face (+y of the cube), along its long side, upright for whoever the
    /// letter's -z side faces (Bodhi, once it lies on his desk: checked in V02GameCheck). The cube's size s is undone on the
    /// words so the type keeps its proportions.</summary>
    static string Words(Transform letter, Vector3 s, TMP_FontAsset font)
    {
        var go = new GameObject("Envelope_Words"); go.transform.SetParent(letter, false);
        var t = go.AddComponent<TextMeshPro>(); if (font != null) t.font = font;
        t.text = ENVELOPE_WORDS; t.color = ENVELOPE_INK; t.fontSize = 10f; t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; t.richText = false;
        t.rectTransform.sizeDelta = new Vector2(20f, 2f);
        t.ForceMeshUpdate();
        float w0 = Mathf.Max(1e-4f, t.textBounds.size.x), h0 = t.textBounds.size.y;
        bool longX = s.x >= s.z; float longSide = longX ? s.x : s.z, k = longSide * WORDS_WIDTH / w0;
        // lying on the top face (TMP faces -z: +90 about x turns it up), along the long side; 0.4 mm above the paper
        go.transform.localRotation = Quaternion.Euler(90f, longX ? 0f : 90f, 0f);
        go.transform.localPosition = new Vector3(0f, 0.5f + 0.0004f / Mathf.Max(1e-5f, s.y), 0f);
        // the cube's scale is per axis; after the 90 deg turn the words' x lies on the cube's x (or z), their y on its z (or x)
        go.transform.localScale = longX ? new Vector3(k / s.x, k / s.z, k / s.y) : new Vector3(k / s.z, k / s.x, k / s.y);
        var r = go.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return "letter " + letter.name + " " + (s * 100f).ToString("F1") + " cm: words " + (longSide * WORDS_WIDTH * 100f).ToString("F1", Inv) + " cm wide, " + (h0 * k * 100f).ToString("F2", Inv) + " cm tall";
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
        var brain = root.transform.Find("V02_Camera").GetComponent<CinemachineBrain>();
        var camTrack = tl.CreateTrack<CinemachineTrack>(null, "Cameras: " + d.shots.Length + " shots (Cinemachine; 06 = Bodhi's desk clock)"); pd.SetGenericBinding(camTrack, brain);
        for (int i = 0; i < d.shots.Length; i++)
        {
            var c = camTrack.CreateClip<CinemachineShot>(); Dur(c, CutT(i), CutT(i + 1)); c.displayName = d.shots[i];
            var shot = (CinemachineShot)c.asset; shot.DisplayName = c.displayName; shot.VirtualCamera.exposedName = "v02_cam_" + (i + 1).ToString("00");
            pd.SetReferenceValue(shot.VirtualCamera.exposedName, root.transform.Find("Cams/CM_" + (i + 1).ToString("00")).GetComponent<CinemachineCamera>()); EditorUtility.SetDirty(shot);
        }

        // ---- the baked cutscene
        var stage = tl.CreateTrack<AnimationTrack>(null, "V02 baked in CharacterTest: Emilia (body, face, door push), letters, door turn, camera moves (one clip)"); pd.SetGenericBinding(stage, root.GetComponent<Animator>());
        stage.trackOffset = TrackOffset.ApplySceneOffsets;
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BAKE);
        var sc = stage.CreateClip(clip); sc.start = 0; sc.duration = d.end; sc.displayName = "V02 baked (whole scene)"; ((AnimationPlayableAsset)sc.asset).removeStartOffset = false;

        // ---- the desk's front row: away in the inserts 03 and 09
        {
            var row = new List<GameObject>(); foreach (string n in FRONT_ROW) { var t = Path(n); if (t == null) sb.AppendLine("front row: no " + n); else row.Add(t.gameObject); }
            var notes = Path(FRONT_NOTES);
            if (notes != null) foreach (Transform c in notes)
            {
                var rr = c.GetComponentsInChildren<Renderer>(true); if (rr.Length == 0) continue; var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds);
                if (b.center.x > -2.65f && b.center.x < -0.55f && b.center.z > 2.0f && b.center.z < 2.65f) row.Add(c.gameObject);
            }
            // r6: Anim01's landed letters lying in those trays go with them
            var inRow = DeskThingsInFrontRow(root.transform, row); row.AddRange(inRow);
            foreach (var go in inRow) sb.AppendLine("desk front row: + DeskThings/" + go.name + " (lies in a front row tray)");
            var fg = tl.CreateTrack<GroupTrack>(null, "Desk front row (team trays, mail, labels): away in 03 and 09 (insert cheat)");
            double[] on = { 0, CutT(2), CutT(3), CutT(8), CutT(9), d.end };
            foreach (var go in row)
            {
                var act = tl.CreateTrack<ActivationTrack>(fg, go.name); pd.SetGenericBinding(act, go); act.postPlaybackState = ActivationTrack.PostPlaybackState.Revert;
                for (int i = 0; i < on.Length; i += 2) { var c = act.CreateDefaultClip(); Dur(c, on[i], on[i + 1]); c.displayName = "on the desk"; }
            }
            sb.AppendLine("desk front row: " + row.Count + " team objects off in 03 and 09");
        }

        // ---- Bodhi's hands (V->H-07): each prefab on in its shots (on the cut frames), its clips at their times
        {
            var grp = tl.CreateTrack<GroupTrack>(null, "Bodhi's hands (hands chat's prefabs and clips, V->H-07)");
            foreach (var a in Arms())
            {
                var t = root.transform.Find("BodhiHands/" + a.name); if (t == null) { sb.AppendLine("no " + a.name + " in the scene"); continue; }
                var act = tl.CreateTrack<ActivationTrack>(grp, a.name + " on"); pd.SetGenericBinding(act, t.gameObject); act.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;
                foreach (int s in a.shots) { var on = act.CreateDefaultClip(); Dur(on, CutT(s), CutT(s + 1)); on.displayName = "shot " + (s + 1).ToString("00"); }
                var at = tl.CreateTrack<AnimationTrack>(grp, a.name + " clips"); at.trackOffset = TrackOffset.ApplySceneOffsets; pd.SetGenericBinding(at, t.GetComponent<Animator>());
                foreach (var c in a.clips)
                {
                    var ac = AssetDatabase.LoadAssetAtPath<AnimationClip>(BODHI + "Animations/" + c.clip + ".anim"); if (ac == null) { sb.AppendLine("missing hand clip " + c.clip); continue; }
                    if (c.to <= c.from + 1e-6) { sb.AppendLine("  " + a.name + ": " + c.clip + " LEFT OUT, no room (" + c.from.ToString("F3", Inv) + " to " + c.to.ToString("F3", Inv) + " s: an old bake?)"); continue; }
                    var tc = at.CreateClip(ac); Dur(tc, c.from, c.to); tc.displayName = c.clip + (c.hold ? " (frame held)" : c.speed != 1.0 ? " (" + c.speed.ToString("F2", Inv) + "x)" : ""); tc.easeInDuration = 0; tc.easeOutDuration = 0; ((AnimationPlayableAsset)tc.asset).removeStartOffset = false;
                    // a held frame: the clip stands still at its clip-in (1/1000 speed, as CharacterTest's holds)
                    tc.timeScale = c.hold ? 0.001 : c.speed;
                    tc.clipIn = c.endOnSeam ? Math.Max(0.0, ac.length - tc.duration) : c.clipIn;
                    sb.AppendLine("  " + a.name + ": " + c.clip + " " + tc.start.ToString("F4", Inv) + "-" + tc.end.ToString("F4", Inv) + " s, clip-in " + tc.clipIn.ToString("F4", Inv) + ", speed " + tc.timeScale.ToString("F3", Inv) + " (clip " + ac.length.ToString("F3", Inv) + " s, loop " + ac.isLooping + ")");
                }
            }
        }

        // ---- texts (the envelope's words are on the letter now, so that stage direction is left out)
        Func<string, CaptionTextTrack> textTrack = n => { var t = tl.CreateTrack<CaptionTextTrack>(null, n); pd.SetGenericBinding(t, canvas.Find(n.Substring(0, n.IndexOf(':'))).GetComponent<TMP_Text>()); return t; };
        Action<CaptionTextTrack, double, double, string> addText = (t, a, b, x) => { var c = t.CreateClip<CaptionTextClip>(); Dur(c, a, b); ((CaptionTextClip)c.asset).text = x; c.displayName = x; EditorUtility.SetDirty(c.asset); };
        var line = textTrack("Line: subtitles"); foreach (var s in d.text.Line.spans) addText(line, s.a / 30.0, s.b / 30.0, s.text);
        var note = textTrack("Note: stage directions (review only)");
        foreach (var s in d.text.Note.spans) { if (s.text.Contains("[Envelope]")) continue; addText(note, s.a / 30.0, s.b / 30.0, s.text); }
        var step = textTrack("Step: shot names (review only)"); for (int i = 0; i < d.shots.Length; i++) addText(step, CutT(i), CutT(i + 1), d.shots[i] + (i == 5 ? " (desk clock)" : ""));

        sb.AppendLine("clips held past the end: " + Anim01GameBuild.HoldPastEnd(tl, d.end));
        sb.AppendLine(Ch1Sound.Apply("V02", tl, pd, root));         // 11-16: the environment sounds (Ch1Sound.cs)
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

    /// <summary>Reopens animate3 from disk: sampling in Edit mode poses the scene and switches team objects.</summary>
    public static string Reload()
    {
        if (EditorApplication.isPlaying) return "stop Play first";
        var s = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        return "reopened " + s.path + ", dirty " + s.isDirty;
    }

    // ================================================================ sampling in Edit mode
    public static PlayableDirector Director() { var pd = Find(DIRECTOR).GetComponent<PlayableDirector>(); pd.RebuildGraph(); return pd; }
    public static void PoseAt(PlayableDirector pd, double t)
    {
        var r = Find(ROOT); if (!r.activeSelf) r.SetActive(true); var cv = Find(CANVAS); if (!cv.activeSelf) cv.SetActive(true);
        var look = r.GetComponentInChildren<V01Look>(true); if (look != null) look.Apply(true);
        var props = r.GetComponentInChildren<V02PropsHide>(true); if (props != null) props.Apply(true);
        pd.time = Math.Min(t, D().end - 1e-4); pd.Evaluate();
        var ground = r.GetComponentInChildren<V02Ground>(true); if (ground != null) ground.Apply();
        var ev = r.GetComponentInChildren<Anim01Look>(true); if (ev != null) ev.Apply();
        var tick = r.GetComponentInChildren<V02ClockTick>(true); if (tick != null) tick.Apply();
        var door = r.GetComponentInChildren<V02DoorFollow>(true); if (door != null) door.Apply();
        var smile = r.GetComponentInChildren<V01SmileEyes>(true); if (smile != null) smile.Apply();
    }
    public static List<SkinnedMeshRenderer> Skins() { var root = Find(ROOT); return root != null ? new List<SkinnedMeshRenderer>(root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) : new List<SkinnedMeshRenderer>(); }

    public sealed class Shooter
    {
        public Camera cam; Canvas canvas; CanvasScaler scaler; System.Reflection.MethodInfo handle; GameObject go; bool text; TMP_Text[] texts; Material over;
        readonly List<Image> bars = new List<Image>(); Material barMat;
        public Shooter(bool withText)
        {
            text = withText;
            var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var mainCam = Camera.main; var cg = Find(CANVAS); canvas = cg.GetComponent<Canvas>(); scaler = cg.GetComponent<CanvasScaler>(); handle = typeof(CanvasScaler).GetMethod("Handle", BF);
            texts = cg.GetComponentsInChildren<TMP_Text>(true);
            go = new GameObject("_tmpV02Cam") { hideFlags = HideFlags.HideAndDontSave }; cam = go.AddComponent<Camera>(); cam.CopyFrom(mainCam); cam.enabled = false;
            var uacd = mainCam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (uacd != null) { var d = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); d.renderPostProcessing = uacd.renderPostProcessing; d.antialiasing = uacd.antialiasing; d.antialiasingQuality = uacd.antialiasingQuality; d.renderShadows = uacd.renderShadows; }
            if (text) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; Plane(); } else canvas.enabled = false;
            // the bars are painted into the picture (as V01GameBuild r7c: a canvas plane at the lens dropped them in a few frames)
            if (text) foreach (var img in cg.GetComponentsInChildren<Image>(true)) if (img.name.StartsWith("Letterbox_") && img.enabled) { bars.Add(img); img.enabled = false; }
        }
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
        /// least 12 cm high (06's 13 deg lens left 7 cm at 0.3 m and TextMeshPro drew filled boxes, 11-14).</summary>
        float TextPlane() { return Mathf.Min(Mathf.Max(0.3f, 0.06f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)), cam.farClipPlane * 0.5f); }
        public void ToShot(double t)
        {
            var c = Find(ROOT).transform.Find("Cams/CM_" + (ShotAt(t) + 1).ToString("00")).GetComponent<CinemachineCamera>();
            cam.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation); var lens = c.GetComponent<V01CamLens>(); if (lens != null) lens.Copy();
            cam.fieldOfView = c.Lens.FieldOfView; cam.nearClipPlane = 0.03f; Plane();
        }
        public void View(string vw)
        {
            var fp = vw.Split(','); var fv = new float[7]; for (int i = 0; i < 7; i++) fv[i] = float.Parse(fp[i].Trim(), Inv);
            cam.transform.position = new Vector3(fv[0], fv[1], fv[2]); cam.transform.LookAt(new Vector3(fv[3], fv[4], fv[5])); cam.fieldOfView = fv[6]; cam.nearClipPlane = 0.03f; Plane();
        }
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
            cam.targetTexture = null; RenderTexture.active = rt;
        }
        public void Done()
        {
            if (text) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; handle.Invoke(scaler, null); } else canvas.enabled = true;
            if (over != null) UnityEngine.Object.DestroyImmediate(over);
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
            if (vw.Length > 0) sh.View(vw); else sh.ToShot(t);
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
        Reload();   // the sampled state is not marked dirty: put the scene back so nothing of it can be saved
        return "wrote " + path + "\n" + log;
    }

    /// <summary>Renders frames [from, from + count) at 30 fps to dir/f_00000.jpg (the shot cameras, or the fixed view
    /// "x,y,z,ax,ay,az,fov"). Edit mode.</summary>
    public static string Movie(string dir, int from, int count, int width = 1920, string view = "")
    {
        if (EditorApplication.isPlaying) return "Edit mode only";
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Directory.CreateDirectory(dir);
        var pd = Director(); var skins = Skins(); foreach (var s in skins) s.forceMatrixRecalculationPerRender = true;
        PoseAt(pd, from / 30.0);
        var sh = new Shooter(view.Length == 0);
        int height = width * 9 / 16;
        var rt = new RenderTexture(width, height, 24); rt.antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        int last = Mathf.Min(from + count, Frames), done = 0;
        for (int f = from; f < last; f++)
        {
            double t = f / 30.0; PoseAt(pd, t); if (view.Length > 0) sh.View(view); else sh.ToShot(t); sh.Render(rt);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); RenderTexture.active = null;
            File.WriteAllBytes(System.IO.Path.Combine(dir, "f_" + f.ToString("00000") + ".jpg"), tex.EncodeToJPG(93));
            done++;
        }
        sh.Done(); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
        foreach (var s in skins) s.forceMatrixRecalculationPerRender = false;
        Reload();   // as Sheet()
        return "frames " + from + ".." + (from + done - 1) + " of " + Frames + ", " + sw.ElapsedMilliseconds + " ms";
    }
}
