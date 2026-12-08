// Bodhi's first-person arms in the team's game project (ImPossible-Characters/docs/24_postoffice_ingame.md §4.6,
// 2026-11-12): everything from the files our Blender tools export (stage 1 arms FBX, stage 2 clips and prop motion).
// From UnityMCP execute_code (each returns a report):
//   BodhiFPSetup.Run()    the steps below. Run it again after a new export: assets are refilled in place (GUIDs kept),
//                         so a Timeline that uses the clips keeps working.
//   BodhiFPSetup.Check()  samples every clip on the prefab: the hand stamp (while in the hand; on and off as the props
//                         say), the hand letter and the crane against the Blender poses, and both wrists against
//                         Blender's (this checks the import axes), in mm and degrees; the crane mesh's size and paper
//                         centre in crane space against Blender's.
//   BodhiFPSetup.Nest()   puts PF_Bodhi_FPArms under BodhiArms in Prefabs/InGameAnimation.prefab, inactive. A separate
//                         call on purpose: that prefab is shared with the Chapter 1 work (docs/26).
//   BodhiFPSetup.RunV01(), CheckV01(), PackV01()   the V01 cutscene's inserts (06 cup take, 09 cheers), handed to the
//                         V01 chat as a .unitypackage for the CharacterTest project: see "V01" below.
//   BodhiFPSetup.RunAnim01(), CheckAnim01(), PackAnim01()   the work loops for Anim01 (the time passage after V01) with
//                         stand-in props and no team code, handed to the V01 chat the same way: see "Anim01" below.
//   BodhiFPSetup.RunV01Desk(), CheckV01Desk()   V01's first-person arms at the desk (1.4 x, no team code) for V01 in
//                         this project's PostOffice_animate3 (11-13 22:02): shot 12's paper crane, see "V01 desk" below.
//   BodhiFPSetup.RunV02(), CheckV02()   V02's hands (1.4 x at the desk: shot 01's start and 07's twitch; 1.15 x for the
//                         envelope insert; no team code) for the V01 chat's V02 in PostOffice_animate3 (11-14): see "V02" below.
// Run():
// 1. CopyIn: <repo>/ImPossible-Characters/Characters/Bodhi/export/SK_Bodhi_FPArms.fbx, export/anim/A_Bodhi_FP_*.fbx and
//    *.props.json, OfficeWorker_1's textures T_OfficeWorker_1_Hair / _Clothing.png (as T_Bodhi_*) -> Characters/Bodhi/;
//    the user's new paper crane Characters/prop/export/SM_PaperCrane_v2.fbx and its two textures -> Characters/Bodhi/Props
//    as SM_Bodhi_HandCrane (ImportCrane after Import sets it up as the V01 chat's copy in Anim01/Props, with its material).
//    Skipped when the repository is not beside this project (e.g. the team's Perforce copy).
// 2. Textures: Emilia's import settings for the same part.
// 3. Materials: M_Bodhi_Hair (it paints the hands) and M_Bodhi_Clothing (the sleeves), ImPossible/Soft Toon with
//    OfficeWorker_1's values; M_Bodhi_Outline: OfficeWorker_1's outline, width x 1.4 (the arms are 1.4 x), the mouth and
//    eye holes moved out of the way (the arms have no face).
// 4. Import: SK_Emilia.fbx's model settings, Generic (bone rotations play exactly as keyed, docs/24 §4.3), Old_Hair /
//    Old_Clothing remapped; the clips: Generic, the arms' avatar, no compression, loop flags.
// 5. Outline mesh SK_Bodhi_FPArms_Outline.asset (CharacterOutlineBuilder, no reference: width factor 1 everywhere).
// 6. Clips A_Bodhi_FP_*.anim: the FBX clip's curves, the hand letter's and the paper crane's curves (from *.props.json;
//    the crane shows only in Halt), the hand stamp's on/off (off while the props say the stamp is at home: Halt) and
//    sound events.
// 7. Controller AC_Bodhi_FP: Work_A -> Work_B -> Work_A ...; bool Stop: at the end of the loop -> Stop -> Rest;
//    Enter (the hands come up into the work camera, 2026-11-13) -> Work_A; Halt (V01 shots 02-03, 2026-11-13 night: the
//    empty right hand stops short as the crane lands, twitches, draws back; the stamp stays at home) holds its last
//    frame. The default state stays Work_A. (HaltStamp, the first Halt with the stamp in the hand, is exported beside
//    the others but not brought in: add it to Clips to use it.)
// 8. Prefab PF_Bodhi_FPArms: a variant of the arms model with the controller, BodhiFPArms, the outline renderer, the
//    hand letter (the team's letternew mesh and material) and the hand stamp, a child of the right hand bone: the whole
//    Return stamp as the team's S1OpeningController moves it (Stamp_Set base, ink pad, neck and handle, and the "Return"
//    label, a TextMeshPro copied whole), and the paper crane HandCrane, hidden outside Halt: from 11-13 night (user: the
//    game arms get the new crane too) the user's new crane SM_Bodhi_HandCrane with M_Bodhi_HandCrane, landing where V01
//    leaves it on the pile (the Halt props' crane kind "new"); with an older props file (kind "team") the team's S1
//    Opening/Paper Crane Table/Crane mesh and material at letter size. No new mesh but the outline. Shadows off. Saved in
//    frame 0 of Work_A. Needs PostOffice_animate2 open: the props' meshes and rest places are read from it (the scene is
//    not changed).
// Space: Blender's armature space (x Bodhi's left, -y forward, z up, metres; the props JSON) -> the prefab root's local
// space. The FBX goes out with -Z forward and Y up and Unity flips x, so (x, y, z) -> (-x, z, -y). The root stands on
// the props JSON's origin_unity with yaw 180.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BodhiFPSetup
{
    const string Dir = "Assets/InGameAnimation/Characters/Bodhi";
    const string ModelPath = Dir + "/Models/SK_Bodhi_FPArms.fbx";
    const string OutlinePath = Dir + "/Models/SK_Bodhi_FPArms_Outline.asset";
    const string AnimDir = Dir + "/Animations";
    const string ControllerPath = AnimDir + "/AC_Bodhi_FP.controller";
    const string PrefabPath = Dir + "/Prefabs/PF_Bodhi_FPArms.prefab";
    const string RootPrefabPath = "Assets/InGameAnimation/Prefabs/InGameAnimation.prefab";
    const string EmiliaDir = "Assets/InGameAnimation/Characters/Emilia";
    const string Slot = "BodhiArms";
    const string BodyName = "Bodhi_Body";
    const float ArmScale = 1.4f;                                    // docs/24 §4.4
    static readonly string[] Clips = { "Work_A", "Work_B", "Stop", "Rest", "Enter", "Halt" };
    // copied in and imported with Clips but baked only for Anim01 (not in the game's controller): PickStamp (11-14, V01
    // shot 12's last frame -> the right hand takes the Return stamp from its place -> Work_A frame 0, docs/24 §6 "도장 집기")
    // and Anim01_Sip (11-14, Anim01 shot 02, the coffee sip: its FBX is A_Bodhi_FP_Anim01_Sip already, so A01Anim keeps
    // that name; docs/24 §6 "11-14 Anim01 커피 한 모금 손", board H->V-15)
    static readonly string[] A01Only = { "PickStamp", "Anim01_Sip" };
    static readonly HashSet<string> Looping = new HashSet<string> { "Work_A", "Work_B", "Rest" };
    static readonly string[] Parts = { "Hair", "Clothing" };         // the FBX's Old_Hair (hands) and Old_Clothing (sleeves)
    // the team's props in PostOffice_animate2, from the scene root (BodhiFPArms.hideWhileShown hides the same ones)
    const string LetterPath = "S1 Opening/Letter Pile/Letter 1/letternew";
    const string StampRoot = "S1 Opening/ReturnStamp/Stamp_Set/Stamp_Set_Model/Stamp_Set_ROOT/";
    static readonly string[] StampParts = { "Stamp_Base", "Ink_Pad", "Stamp_Neck", "Stamp_Handle" };   // the base first: its bounds give the foot
    const string StampLabel = "S1 Opening/ReturnStamp/Stamp Label RETURN";   // on the pad's front: it moves with the stamp too
    const string CranePath = "S1 Opening/Paper Crane Table/Crane";           // the team's origami-crane.fbx: Halt's crane, at letter size
    const string CraneClip = "Halt";                                         // the clip whose props JSON has the crane

    static string ClipFbx(string c) => AnimDir + "/A_Bodhi_FP_" + c + ".fbx";
    static string ClipAnim(string c) => AnimDir + "/A_Bodhi_FP_" + c + ".anim";
    static string PropsJson(string c) => AnimDir + "/A_Bodhi_FP_" + c + ".props.json";
    static string Disk(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
    static string Repo(params string[] parts) =>
        Path.GetFullPath(Path.Combine(new[] { Application.dataPath, "..", "..", "..", "ImPossible-Characters" }.Concat(parts).ToArray()));

    public static string Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine(CopyIn());
        sb.AppendLine(Textures());
        sb.AppendLine(Materials());
        sb.AppendLine(Import());
        sb.AppendLine("import crane: " + ImportCrane());
        sb.AppendLine(Outline());
        sb.AppendLine(BakeClips());
        sb.AppendLine(Controller());
        sb.AppendLine(Prefab());
        sb.AppendLine(Check());
        return sb.ToString();
    }

    // 1 ------------------------------------------------------------------------------------------------------------
    public static string CopyIn()
    {
        if (!Directory.Exists(Repo())) return "copy-in: skipped (no ImPossible-Characters beside this project)";
        foreach (var sub in new[] { "Models", "Animations", "Textures", "Materials", "Prefabs" }) Directory.CreateDirectory(Disk(Dir + "/" + sub));
        var copied = new List<string>();
        int same = 0;
        Action<string, string> copy = (from, to) =>
        {
            if (!File.Exists(from)) throw new FileNotFoundException("missing " + from);
            string d = Disk(to);
            if (File.Exists(d) && File.ReadAllBytes(d).SequenceEqual(File.ReadAllBytes(from))) { same++; return; }
            File.Copy(from, d, true);
            copied.Add(Path.GetFileName(to));
        };
        copy(Repo("Characters", "Bodhi", "export", "SK_Bodhi_FPArms.fbx"), ModelPath);
        foreach (var c in Clips.Concat(A01Only))
        {
            copy(Repo("Characters", "Bodhi", "export", "anim", "A_Bodhi_FP_" + c + ".fbx"), ClipFbx(c));
            copy(Repo("Characters", "Bodhi", "export", "anim", "A_Bodhi_FP_" + c + ".props.json"), PropsJson(c));
        }
        foreach (var part in Parts)
            copy(Repo("Characters", "NPC", "OfficeWorker_1", "textures", "T_OfficeWorker_1_" + part + ".png"), Dir + "/Textures/T_Bodhi_" + part + ".png");
        // the user's new paper crane (Halt's crane from 11-13 night, the V01 desk's too): the V01 chat's export with its
        // textures, as SM_Bodhi_HandCrane (ImportCrane sets it up)
        Directory.CreateDirectory(Disk(CupDir));
        foreach (var f in CraneFiles) copy(Repo("Characters", "prop", "export", f[0]), CupDir + "/" + f[1]);
        AssetDatabase.Refresh();
        return "copy-in: " + (copied.Count > 0 ? string.Join(", ", copied) : "nothing new") + " (" + same + " unchanged)";
    }

    // 2 ------------------------------------------------------------------------------------------------------------
    public static string Textures()
    {
        var lines = new List<string>();
        foreach (var part in Parts)
        {
            var from = AssetImporter.GetAtPath(EmiliaDir + "/Textures/T_Emilia_" + part + ".png") as TextureImporter;
            var to = AssetImporter.GetAtPath(Dir + "/Textures/T_Bodhi_" + part + ".png") as TextureImporter;
            if (from == null || to == null) { lines.Add(part + ": " + (to == null ? "no T_Bodhi_" + part : "no template, Unity defaults")); continue; }
            var s = new TextureImporterSettings();
            from.ReadTextureSettings(s);
            to.SetTextureSettings(s);
            to.maxTextureSize = from.maxTextureSize; to.textureCompression = from.textureCompression;
            to.crunchedCompression = from.crunchedCompression; to.compressionQuality = from.compressionQuality;
            foreach (var plat in new[] { "Standalone", "Android", "iPhone", "WebGL" })
            {
                var ps = from.GetPlatformTextureSettings(plat);
                if (ps.overridden) to.SetPlatformTextureSettings(ps); else to.ClearPlatformTextureSettings(plat);
            }
            to.SaveAndReimport();
            lines.Add("T_Bodhi_" + part + " <- T_Emilia_" + part);
        }
        return "textures: " + string.Join("; ", lines);
    }

    // 3 ------------------------------------------------------------------------------------------------------------
    static Material MaterialAsset(string name, Shader shader, Action<Material> fill)
    {
        string path = Dir + "/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool fresh = m == null;
        if (fresh) m = new Material(shader) { name = name }; else m.shader = shader;
        fill(m);
        if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }

    public static string Materials()
    {
        var toon = Shader.Find("ImPossible/Soft Toon");
        var outline = Shader.Find("ImPossible/Outline");
        if (toon == null || outline == null) throw new InvalidOperationException("ImPossible/Soft Toon or ImPossible/Outline missing (Assets/InGameAnimation/Shared/Shaders)");
        var lines = new List<string>();
        foreach (var part in Parts)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Textures/T_Bodhi_" + part + ".png");
            var m = MaterialAsset("M_Bodhi_" + part, toon, x =>
            {   // the values of M_OfficeWorker_1_Hair / _Clothing (CharacterTest)
                x.SetTexture("_MainTex", tex); x.SetColor("_Color", Color.white); x.SetFloat("_ShadeStrength", 0.14f);
                x.SetFloat("_Environment", 1f); x.SetFloat("_Cull", 2f); x.SetFloat("_FaceOffEnabled", 0f);
                x.SetFloat("_EmissionStrength", 0f); x.SetColor("_EmissionColor", new Color(0f, 0f, 0f, 1f));
            });
            lines.Add(m.name + " [" + (tex ? tex.name : "NO TEXTURE") + "]");
        }
        var o = MaterialAsset("M_Bodhi_Outline", outline, x =>
        {   // M_OfficeWorker_1_Outline, its width (world metres) x 1.4; no face, so the mouth and eye holes far above
            x.SetColor("_OutlineColor", new Color(0.055f, 0.023f, 0.016f, 1f)); x.SetFloat("_OutlineWidth", 0.00054f * ArmScale);
            x.SetFloat("_FrontOnly", 0f);
            x.SetVector("_MouthCentre", new Vector4(0f, 100f, 0f, 0f)); x.SetVector("_MouthRadius", new Vector4(0.038f, 0.025f, 0f, 0f));
            x.SetVector("_EyeCentre", new Vector4(0f, 100f, 0f, 0f)); x.SetVector("_EyeRadius", new Vector4(0.035f, 0.03f, 0f, 0f));
        });
        lines.Add(o.name + " [width " + o.GetFloat("_OutlineWidth").ToString("F6", CultureInfo.InvariantCulture) + " m]");
        AssetDatabase.SaveAssets();
        return "materials: " + string.Join("; ", lines);
    }

    // 4 ------------------------------------------------------------------------------------------------------------
    static void CopyModelSettings(ModelImporter f, ModelImporter t)      // as CharacterNpcSetup (CharacterTest)
    {
        t.globalScale = f.globalScale; t.useFileUnits = f.useFileUnits; t.useFileScale = f.useFileScale;
        t.bakeAxisConversion = f.bakeAxisConversion; t.importBlendShapes = f.importBlendShapes;
        t.importBlendShapeDeformPercent = f.importBlendShapeDeformPercent; t.importVisibility = f.importVisibility;
        t.importCameras = f.importCameras; t.importLights = f.importLights; t.preserveHierarchy = f.preserveHierarchy;
        t.sortHierarchyByName = f.sortHierarchyByName; t.meshCompression = f.meshCompression; t.isReadable = f.isReadable;
        t.optimizeMeshPolygons = f.optimizeMeshPolygons; t.optimizeMeshVertices = f.optimizeMeshVertices;
        t.addCollider = f.addCollider; t.keepQuads = f.keepQuads; t.weldVertices = f.weldVertices; t.indexFormat = f.indexFormat;
        t.strictVertexDataChecks = f.strictVertexDataChecks; t.generateSecondaryUV = f.generateSecondaryUV;
        t.importNormals = f.importNormals; t.normalCalculationMode = f.normalCalculationMode;
        t.normalSmoothingSource = f.normalSmoothingSource; t.normalSmoothingAngle = f.normalSmoothingAngle;
        t.importBlendShapeNormals = f.importBlendShapeNormals; t.importTangents = f.importTangents;
        t.skinWeights = f.skinWeights;
        if (f.skinWeights == ModelImporterSkinWeights.Custom) { t.maxBonesPerVertex = f.maxBonesPerVertex; t.minBoneWeight = f.minBoneWeight; }   // else Unity warns they are ignored
        t.importConstraints = f.importConstraints; t.importAnimatedCustomProperties = f.importAnimatedCustomProperties;
        t.materialImportMode = f.materialImportMode; t.materialLocation = f.materialLocation;
        t.materialName = f.materialName; t.materialSearch = f.materialSearch; t.useSRGBMaterialColor = f.useSRGBMaterialColor;
    }

    public static string Import()
    {
        var emilia = AssetImporter.GetAtPath(EmiliaDir + "/Models/SK_Emilia.fbx") as ModelImporter;
        if (emilia == null) throw new FileNotFoundException(EmiliaDir + "/Models/SK_Emilia.fbx (its import settings are the template)");
        var imp = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        CopyModelSettings(emilia, imp);
        imp.importAnimation = false;
        imp.optimizeGameObjects = false;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        foreach (var kv in imp.GetExternalObjectMap()) if (kv.Key.type == typeof(Material)) imp.RemoveRemap(kv.Key);
        var remaps = new List<string>();
        foreach (var part in Parts)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Materials/M_Bodhi_" + part + ".mat");
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Old_" + part), m);
            remaps.Add("Old_" + part + " -> " + (m ? m.name : "(none)"));
        }
        imp.SaveAndReimport();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
        var lines = Clips.Concat(A01Only).Select(c => ImportClip(c, emilia, avatar)).ToList();
        return "import: model Generic, avatar " + (avatar ? avatar.name + " valid " + avatar.isValid : "MISSING") + ", normals " + imp.importNormals +
               ", remaps " + string.Join(", ", remaps) + "; clips: " + string.Join("; ", lines);
    }

    // a clip FBX: SK_Emilia.fbx's model settings, Generic on the arms' avatar, no compression, its take named
    // A_Bodhi_FP_<c> (looping when Looping has it)
    static string ImportClip(string c, ModelImporter emilia, Avatar avatar)
    {
        var ci = AssetImporter.GetAtPath(ClipFbx(c)) as ModelImporter;
        if (ci == null) throw new FileNotFoundException(ClipFbx(c) + " (run the copy-in)");
        CopyModelSettings(emilia, ci);
        ci.materialImportMode = ModelImporterMaterialImportMode.None;
        ci.importAnimation = true;
        // a clip FBX holds only the rig: without this Unity makes Bodhi_Rig the root and the curve paths
        // (mixamorig:Hips/...) miss the arms model's Bodhi_Rig/mixamorig:Hips/... (found 11-12 night)
        ci.preserveHierarchy = true;
        ci.optimizeGameObjects = false;
        ci.animationType = ModelImporterAnimationType.Generic;
        if (avatar) { ci.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; ci.sourceAvatar = avatar; }
        else ci.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        ci.animationCompression = ModelImporterAnimationCompression.Off;
        ci.resampleCurves = true;
        var takes = ci.defaultClipAnimations;
        if (takes.Length == 0) throw new InvalidDataException(ClipFbx(c) + ": no animation take");
        var take = takes[0];
        take.name = "A_Bodhi_FP_" + c;
        take.loopTime = Looping.Contains(c);
        take.loopPose = false;
        ci.clipAnimations = new[] { take };
        ci.SaveAndReimport();
        var clip = SourceClip(c);
        return c + " " + (clip ? Num(clip.length, "F3") + " s, " + AnimationUtility.GetCurveBindings(clip).Length + " curves" : "MISSING") +
               " (take " + take.takeName + " " + Num(take.firstFrame, "F0") + "-" + Num(take.lastFrame, "F0") + ")";
    }

    static AnimationClip SourceClip(string c) =>
        AssetDatabase.LoadAllAssetsAtPath(ClipFbx(c)).OfType<AnimationClip>().FirstOrDefault(x => x.name == "A_Bodhi_FP_" + c);

    // 5 ------------------------------------------------------------------------------------------------------------
    public static string Outline()
    {
        var body = BodyOf(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
        return "outline: " + CharacterOutlineBuilder.Build(body, Matrix4x4.identity, null, null, Matrix4x4.identity, 0.015f, OutlinePath);
    }

    // 6 ------------------------------------------------------------------------------------------------------------
    public static string BakeClips()
    {
        var lines = new List<string>();
        var modelRoot = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).transform;
        var handPath = AnimationUtility.CalculateTransformPath(FindDeep(modelRoot, "mixamorig:RightHand"), modelRoot);
        foreach (var c in Clips)
        {
            var src = SourceClip(c);
            if (src == null) throw new FileNotFoundException(ClipFbx(c) + ": no clip A_Bodhi_FP_" + c + " (run Import)");
            var pr = ReadProps(c);
            string path = ClipAnim(c);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool fresh = clip == null;
            if (fresh) clip = new AnimationClip { name = "A_Bodhi_FP_" + c }; else clip.ClearCurves();
            clip.frameRate = pr.fps;
            int bones;
            int rootCurves = CopyBoneCurves(clip, src, modelRoot, c, out bones);
            AddLetter(clip, pr);
            AddCrane(clip, pr);
            int homeFrames = AddStampShown(clip, pr, handPath);
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(src);
            settings.loopTime = Looping.Contains(c);
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            var events = Events(pr);
            AnimationUtility.SetAnimationEvents(clip, events);
            if (fresh) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
            lines.Add(c + " " + Num(clip.length, "F3") + " s (FBX " + Num(src.length, "F3") + " s, props " + pr.letter.Length + " frames" +
                      (pr.crane != null ? ", crane lands f" + Array.IndexOf(pr.craneState, "landed") : "") +
                      (homeFrames > 0 ? ", hand empty " + homeFrames + " frames (stamp at home)" : "") + "), bone curves " + bones +
                      " (all in the model, root curves dropped " + rootCurves + "), events " + (events.Length > 0 ? string.Join(" ", events.Select(e => e.stringParameter + "@f" + Mathf.RoundToInt(e.time * pr.fps))) : "none"));
        }
        AssetDatabase.SaveAssets();
        return "clips: " + string.Join("; ", lines);
    }

    // the clip FBX's curves, never the prefab root itself (it is placed in the scene: a root key would move it), every
    // path in the arms model. Returns how many root curves were left out.
    static int CopyBoneCurves(AnimationClip clip, AnimationClip src, Transform modelRoot, string c, out int bones)
    {
        var all = AnimationUtility.GetCurveBindings(src);
        var binds = all.Where(b => b.path.Length > 0).ToArray();
        var missing = binds.Where(b => modelRoot.Find(b.path) == null).Select(b => b.path).Distinct().ToArray();
        if (missing.Length > 0) throw new InvalidDataException(ClipFbx(c) + ": " + missing.Length + " curve paths are not in the arms model, e.g. " + missing[0]);
        AnimationUtility.SetEditorCurves(clip, binds, binds.Select(b => AnimationUtility.GetEditorCurve(src, b)).ToArray());
        bones = binds.Length;
        return all.Length - binds.Length;
    }

    // the hand letter (path HandLetter under the root; Anim01: under a bone, given that bone's matrix in root space for
    // every frame): one key per frame of the props JSON. Still frames (on the pile, in the basket) get flat tangents,
    // moving ones the mean of the two steps, and the landing frame arrives along its last step and then stops (no
    // overshoot into the basket).
    static void AddLetter(AnimationClip clip, Props pr, string p = "HandLetter", Matrix4x4[] parent = null)
    {
        int n = pr.letter.Length;
        float dt = 1f / pr.fps;
        var pos = new Vector3[n];
        var rot = new Quaternion[n];
        for (int i = 0; i < n; i++)
        {
            var m = parent == null ? Conv(pr.letter[i]) : parent[i].inverse * Conv(pr.letter[i]);
            pos[i] = m.GetColumn(3);
            var q = Rot(m);
            if (i > 0 && Quaternion.Dot(q, rot[i - 1]) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            rot[i] = q;
        }
        var still = pr.state.Select(s => s == "pile" || s == "basket").ToArray();
        Func<Func<int, float>, AnimationCurve> curve = v =>
        {
            var keys = new Keyframe[n];
            for (int i = 0; i < n; i++)
            {
                float left = i > 0 ? (v(i) - v(i - 1)) / dt : 0f, right = i < n - 1 ? (v(i + 1) - v(i)) / dt : 0f;
                float tin, tout;
                if (still[i]) tin = tout = 0f;
                else if (i < n - 1 && still[i + 1]) { tin = left; tout = 0f; }
                else tin = tout = i == 0 ? right : i == n - 1 ? left : 0.5f * (left + right);
                keys[i] = new Keyframe(i * dt, v(i), tin, tout);
            }
            return new AnimationCurve(keys);
        };
        clip.SetCurve(p, typeof(Transform), "localPosition.x", curve(i => pos[i].x));
        clip.SetCurve(p, typeof(Transform), "localPosition.y", curve(i => pos[i].y));
        clip.SetCurve(p, typeof(Transform), "localPosition.z", curve(i => pos[i].z));
        clip.SetCurve(p, typeof(Transform), "localRotation.x", curve(i => rot[i].x));
        clip.SetCurve(p, typeof(Transform), "localRotation.y", curve(i => rot[i].y));
        clip.SetCurve(p, typeof(Transform), "localRotation.z", curve(i => rot[i].z));
        clip.SetCurve(p, typeof(Transform), "localRotation.w", curve(i => rot[i].w));
    }

    // the paper crane (path HandCrane under the root), keyed in every clip because the controller does not write
    // defaults: in Halt one key per frame of the props JSON (scale 0 until it drops in, stepped), in the others hidden
    static void AddCrane(AnimationClip clip, Props pr)
    {
        const string p = "HandCrane";
        float dt = 1f / pr.fps;
        int n = pr.crane != null ? pr.crane.Length : 2;
        float end = (pr.letter.Length - 1) * dt;
        var pos = new Vector3[n];
        var rot = new Quaternion[n];
        var shown = new bool[n];
        var t = new float[n];
        for (int i = 0; i < n; i++)
        {
            var m = pr.crane != null ? Conv(pr.crane[i]) : Matrix4x4.identity;
            pos[i] = m.GetColumn(3);
            var q = pr.crane != null ? Rot(m) : Quaternion.identity;
            if (i > 0 && Quaternion.Dot(q, rot[i - 1]) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            rot[i] = q;
            shown[i] = pr.crane != null && pr.craneState[i] != "hidden";
            t[i] = pr.crane != null ? i * dt : i * end;
        }
        Func<Func<int, float>, AnimationCurve> curve = v =>
        {
            var keys = new Keyframe[n];
            for (int i = 0; i < n; i++)
            {
                bool still = pr.crane == null || pr.craneState[i] != "air";
                float left = i > 0 ? (v(i) - v(i - 1)) / dt : 0f, right = i < n - 1 ? (v(i + 1) - v(i)) / dt : 0f;
                float tin = still ? 0f : i == n - 1 ? left : 0.5f * (left + right), tout = tin;
                // the landing frame arrives along its last step and then stops (no overshoot into the letter)
                if (pr.crane != null && pr.craneState[i] == "landed" && i > 0 && pr.craneState[i - 1] == "air") { tin = left; tout = 0f; }
                keys[i] = new Keyframe(t[i], v(i), tin, tout);
            }
            return new AnimationCurve(keys);
        };
        Func<int, AnimationCurve> scale = _ =>
        {
            var keys = new Keyframe[n];
            for (int i = 0; i < n; i++) keys[i] = new Keyframe(t[i], shown[i] ? 1f : 0f, float.PositiveInfinity, float.PositiveInfinity);
            return new AnimationCurve(keys);
        };
        clip.SetCurve(p, typeof(Transform), "localPosition.x", curve(i => pos[i].x));
        clip.SetCurve(p, typeof(Transform), "localPosition.y", curve(i => pos[i].y));
        clip.SetCurve(p, typeof(Transform), "localPosition.z", curve(i => pos[i].z));
        clip.SetCurve(p, typeof(Transform), "localRotation.x", curve(i => rot[i].x));
        clip.SetCurve(p, typeof(Transform), "localRotation.y", curve(i => rot[i].y));
        clip.SetCurve(p, typeof(Transform), "localRotation.z", curve(i => rot[i].z));
        clip.SetCurve(p, typeof(Transform), "localRotation.w", curve(i => rot[i].w));
        foreach (var ax in new[] { "x", "y", "z" }) clip.SetCurve(p, typeof(Transform), "localScale." + ax, scale(0));
    }

    // the hand stamp on or off (GameObject active, path <right hand>/HandStamp), keyed in every clip because the controller
    // does not write defaults: on while the props JSON has the stamp in the hand, off while it is at home (Halt, 11-13
    // night: the empty hand). While it is off BodhiFPArms lets the team's own Return stamp show where it stands.
    // Returns the number of frames with the hand empty.
    static int AddStampShown(AnimationClip clip, Props pr, string handPath)
    {
        float dt = 1f / pr.fps;
        int n = pr.stamp.Length, home = 0;
        var keys = new List<Keyframe>();
        for (int i = 0; i < n; i++)
        {
            if (pr.stampHome[i]) home++;
            if (i == 0 || i == n - 1 || pr.stampHome[i] != pr.stampHome[i - 1])
                keys.Add(new Keyframe(i * dt, pr.stampHome[i] ? 0f : 1f, float.PositiveInfinity, float.PositiveInfinity));
        }
        clip.SetCurve(handPath + "/HandStamp", typeof(GameObject), "m_IsActive", new AnimationCurve(keys.ToArray()));
        return home;
    }

    // the work loops' sounds (BodhiFPArms.OnHandCue -> S1AudioFeedback): the stamp's foot at its lowest, the last frame
    // the letter lies on the pile (the thumb is under it), the frame it lands in the basket
    static AnimationEvent[] Events(Props pr)
    {
        if (pr.land < 0) return new AnimationEvent[0];
        int strike = 0;
        float low = float.MaxValue;
        for (int i = 0; i < pr.stamp.Length; i++) if (pr.stamp[i].m23 < low - 1e-5f) { low = pr.stamp[i].m23; strike = i; }
        int pick = Array.IndexOf(pr.state, "hand") - 1;
        Func<int, string, AnimationEvent> ev = (f, cue) => new AnimationEvent { time = f / (float)pr.fps, functionName = "OnHandCue", stringParameter = cue };
        return new[] { ev(strike, "StampImpact"), ev(pick, "LetterPickup"), ev(pr.land, "BasketDrop") };
    }

    // 7 ------------------------------------------------------------------------------------------------------------
    public static string Controller() => MakeController(ControllerPath, Clips, ClipAnim);

    // the controller over these clips (the game's, and Anim01's without Halt): the transitions above, default Work_A
    static string MakeController(string path, string[] clips, Func<string, string> clipPath)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ac == null) ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        foreach (var prm in ac.parameters.ToArray()) ac.RemoveParameter(prm);
        ac.AddParameter("Stop", AnimatorControllerParameterType.Bool);
        var sm = ac.layers[0].stateMachine;
        foreach (var s in sm.states.ToArray()) sm.RemoveState(s.state);
        foreach (var t in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(t);
        var st = new Dictionary<string, AnimatorState>();
        float y = 0f;
        foreach (var c in clips)
        {
            var s = sm.AddState(c, new Vector3(300f, y += 70f, 0f));
            s.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath(c));
            s.writeDefaultValues = false;
            st[c] = s;
        }
        sm.defaultState = st["Work_A"];
        Func<string, string, AnimatorStateTransition> at = (a, b) =>
        {
            var t = st[a].AddTransition(st[b]);
            t.hasExitTime = true; t.exitTime = 1f; t.duration = 0f; t.hasFixedDuration = true;
            t.interruptionSource = TransitionInterruptionSource.None;
            return t;
        };
        // the clips start and end in the same pose (docs/24 §4.3), so no blending; Stop first: it wins at the loop's end
        at("Work_A", "Stop").AddCondition(AnimatorConditionMode.If, 0f, "Stop");
        at("Work_A", "Work_B");
        at("Work_B", "Stop").AddCondition(AnimatorConditionMode.If, 0f, "Stop");
        at("Work_B", "Work_A");
        at("Stop", "Rest");
        at("Enter", "Work_A");
        if (st.ContainsKey("PickStamp")) at("PickStamp", "Work_A");      // Anim01's: it ends in Work_A's frame 0
        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
        return "controller: " + path + " (states " + string.Join(", ", clips) + "; bool Stop)";
    }

    // 8 ------------------------------------------------------------------------------------------------------------
    public static string Prefab()
    {
        var crPr = ReadProps(CraneClip);
        if (crPr.crane == null) throw new InvalidDataException(PropsJson(CraneClip) + ": no crane");
        bool newCrane = crPr.craneKind == "new";
        var letterSrc = FindInScenes(LetterPath);
        var stampSrc = StampParts.Select(p => FindInScenes(StampRoot + p)).ToArray();
        var labelSrc = FindInScenes(StampLabel);
        var craneSrc = newCrane ? null : FindInScenes(CranePath);
        if (letterSrc == null || stampSrc.Any(t => t == null) || labelSrc == null || (!newCrane && craneSrc == null))
            throw new InvalidOperationException("open PostOffice_animate2: the hand props copy the team's " + LetterPath + ", " + StampRoot + "*, " + StampLabel +
                                                (newCrane ? "" : " and " + CranePath));
        var craneModel = newCrane ? AssetDatabase.LoadAssetAtPath<GameObject>(HandCraneFbx) : null;
        var craneMat = newCrane ? AssetDatabase.LoadAssetAtPath<Material>(HandCraneMat) : null;
        var crMf = craneModel ? craneModel.GetComponentInChildren<MeshFilter>(true) : null;
        if (newCrane && (crMf == null || craneMat == null))
            throw new InvalidOperationException("the new crane needs " + HandCraneFbx + " and " + HandCraneMat + " (CopyIn and ImportCrane)");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var outlineMesh = AssetDatabase.LoadAssetAtPath<Mesh>(OutlinePath);
        var outlineMat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Materials/M_Bodhi_Outline.mat");
        var workA = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim("Work_A"));
        if (!model || !ctrl || !outlineMesh || !outlineMat || !workA) throw new InvalidOperationException("run the steps before Prefab (model, controller, outline, clips)");
        var pr = ReadProps("Work_A");
        var lines = new List<string>();
        var stage = EditorSceneManager.NewPreviewScene();                   // the open scene stays untouched
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, stage);
        try
        {
            inst.name = "PF_Bodhi_FPArms";
            var body = BodyOf(inst);
            body.shadowCastingMode = ShadowCastingMode.Off; body.receiveShadows = false; body.updateWhenOffscreen = true;
            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; anim.updateMode = AnimatorUpdateMode.Normal;
            var smr = AddOutline(body, outlineMesh, outlineMat);
            var ol = smr.gameObject;
            // where the root will stand (Nest): the props JSON's origin, yaw 180
            var toRoot = Matrix4x4.TRS(pr.origin, Quaternion.Euler(0f, pr.yaw, 0f), Vector3.one).inverse;
            float err = 0f;
            // the hand letter: letter space at rest = the team letter's centre (renderer bounds, as measured for Blender), the root's axes
            var letter = new GameObject("HandLetter");
            letter.transform.SetParent(inst.transform, false);
            var lr = letterSrc.GetComponent<MeshRenderer>();
            var letterRest = Matrix4x4.Translate(toRoot.MultiplyPoint3x4(lr.bounds.center));
            err = Mathf.Max(err, CopyRenderer(letterSrc, letter.transform, letterRest.inverse * toRoot * letterSrc.localToWorldMatrix));
            // the hand stamp, on the right hand: stamp space at rest = the base's foot centre (where it sits on the ink pad), the root's axes
            var hand = FindDeep(inst.transform, "mixamorig:RightHand");
            var stamp = new GameObject("HandStamp");
            stamp.transform.SetParent(hand, false);
            var bb = stampSrc[0].GetComponent<Renderer>().bounds;
            var stampRest = Matrix4x4.Translate(toRoot.MultiplyPoint3x4(new Vector3(bb.center.x, bb.min.y, bb.center.z)));
            foreach (var s in stampSrc) err = Mathf.Max(err, CopyRenderer(s, stamp.transform, stampRest.inverse * toRoot * s.localToWorldMatrix));
            // the label: a TextMeshPro builds its mesh itself, so the whole object is copied (under the stamp, in the preview scene)
            var label = Object.Instantiate(labelSrc.gameObject, stamp.transform, false);
            label.name = labelSrc.name;
            err = Mathf.Max(err, SetLocal(label.transform, stampRest.inverse * toRoot * labelSrc.localToWorldMatrix));
            foreach (var r in label.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            // the paper crane (Halt, 2026-11-13). HandCrane = crane space in the root's axes (the clips key it; hidden =
            // scale 0); its child maps the mesh's own coordinates there. Check() measures this against Blender.
            var crane = new GameObject("HandCrane");
            crane.transform.SetParent(inst.transform, false);
            string craneInfo;
            if (newCrane)
            {
                // the user's new crane (user 11-13 night: the game arms get it too), where V01 leaves it on the pile: the
                // V01 chat's export copied in as SM_Bodhi_HandCrane (Unity: the head +z, up +y, origin the middle of its
                // bottom) turned 180 degrees about y, CraneSpan across the wings, its origin on the props JSON's bottom
                // (crane space: half its height over that point, Blender's axes with the head at +y)
                var crMesh = crMf.sharedMesh;
                float sCrane = CraneSpan / Mathf.Max(1e-6f, crMesh.bounds.size.x);
                var km = new GameObject("SM_Bodhi_HandCrane");
                km.transform.SetParent(crane.transform, false);
                km.transform.localPosition = KM.MultiplyPoint3x4(crPr.craneBottom);
                km.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                km.transform.localScale = Vector3.one * sCrane;
                km.AddComponent<MeshFilter>().sharedMesh = crMesh;
                var kr = km.AddComponent<MeshRenderer>();
                kr.sharedMaterials = Enumerable.Repeat(craneMat, Mathf.Max(1, crMesh.subMeshCount)).ToArray();
                kr.shadowCastingMode = ShadowCastingMode.Off; kr.receiveShadows = false;   // as the other hand props here
                craneInfo = crMesh.name + " [" + craneMat.name + "] x " + Num(sCrane, "F4") + ", its origin at " + Vec(km.transform.localPosition * 1000f, "F2") + " mm";
            }
            else
            {
                // the team's crane mesh and material at letter size (the first Halt; HaltStamp's props still say so).
                // Unity reads the Blender-made FBX as (-x, y, z) x 0.01 of Blender's import coordinates (Convert Units, no
                // axis baking), which the props JSON's mesh_to_crane takes to crane space.
                err = Mathf.Max(err, CopyRenderer(craneSrc, crane.transform, KM * crPr.meshToCrane * Matrix4x4.Scale(new Vector3(-100f, 100f, 100f))));
                craneInfo = craneSrc.name + " [" + string.Join(", ", craneSrc.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m ? m.name : "none")) +
                            "], mesh scale " + Num(crane.transform.GetChild(0).localScale.x, "F3");
            }
            crane.transform.localScale = Vector3.zero;
            // frame 0 of Work_A (the work pose) for the saved prefab, and the stamp's place on the hand from it
            workA.SampleAnimation(inst, 0f);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            err = Mathf.Max(err, SetLocal(stamp.transform, hand.worldToLocalMatrix * Conv(pr.stamp[0])));
            if (inst.GetComponent<BodhiFPArms>() == null) inst.AddComponent<BodhiFPArms>();
            bool ok;
            PrefabUtility.SaveAsPrefabAsset(inst, PrefabPath, out ok);
            lines.Add((ok ? "saved " : "FAILED ") + PrefabPath);
            lines.Add("hand letter: " + letterSrc.name + " [" + string.Join(", ", lr.sharedMaterials.Select(m => m ? m.name : "none")) + "]");
            lines.Add("hand crane (" + crPr.craneKind + "): " + craneInfo);
            lines.Add("hand stamp: " + string.Join(", ", stampSrc.Select(t => t.name)) + ", " + label.name + " on " + hand.name + ", local pos " +
                      Vec(stamp.transform.localPosition * 1000f, "F1") + " mm, rot " + Vec(stamp.transform.localEulerAngles, "F1") + ", hand bone scale " + Vec(hand.lossyScale, "F4"));
            lines.Add("outline: " + ol.name + " (" + smr.sharedMesh.subMeshCount + " x " + outlineMat.name + ")");
            lines.Add("matrix decomposition error max " + err.ToString("E1", CultureInfo.InvariantCulture));
        }
        finally { Object.DestroyImmediate(inst); EditorSceneManager.ClosePreviewScene(stage); }
        return "prefab: " + string.Join("; ", lines);
    }

    // the outline renderer, as the NPCs' (CharacterNpcSetup): beside the body, the same bones
    static SkinnedMeshRenderer AddOutline(SkinnedMeshRenderer body, Mesh outlineMesh, Material outlineMat)
    {
        var ol = new GameObject(BodyName + "_Outline");
        ol.transform.SetParent(body.transform.parent, false);
        ol.transform.localPosition = body.transform.localPosition; ol.transform.localRotation = body.transform.localRotation;
        ol.transform.localScale = body.transform.localScale; ol.layer = body.gameObject.layer;
        var smr = ol.AddComponent<SkinnedMeshRenderer>();
        smr.sharedMesh = outlineMesh; smr.bones = body.bones; smr.rootBone = body.rootBone; smr.localBounds = body.localBounds;
        smr.sharedMaterials = Enumerable.Repeat(outlineMat, outlineMesh.subMeshCount).ToArray();
        smr.shadowCastingMode = ShadowCastingMode.Off; smr.receiveShadows = false; smr.updateWhenOffscreen = true;
        ol.AddComponent<CharacterOutlineFollow>().source = body;
        return smr;
    }

    static float CopyRenderer(Transform src, Transform parent, Matrix4x4 local)
    {
        var mf = src.GetComponent<MeshFilter>();
        var mr = src.GetComponent<MeshRenderer>();
        if (mf == null || mr == null) throw new InvalidOperationException(src.name + ": expected a MeshFilter and a MeshRenderer");
        var go = new GameObject(src.name) { layer = src.gameObject.layer };
        go.transform.SetParent(parent, false);
        float err = SetLocal(go.transform, local);
        go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterials = mr.sharedMaterials;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return err;
    }

    // check -------------------------------------------------------------------------------------------------------
    public static string Check()
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (pf == null) throw new FileNotFoundException(PrefabPath);
        var stage = EditorSceneManager.NewPreviewScene();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, stage);      // the root at the origin: world = root space
        var lines = new List<string>();
        try
        {
            var hand = FindDeep(inst.transform, "mixamorig:RightHand");
            var handL = FindDeep(inst.transform, "mixamorig:LeftHand");
            var stamp = FindDeep(inst.transform, "HandStamp");
            var letter = inst.transform.Find("HandLetter");
            var crane = inst.transform.Find("HandCrane");
            foreach (var c in Clips)
            {
                var pr = ReadProps(c);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(c));
                var inv = pr.stampInHand.inverse;
                float sp = 0f, sa = 0f, lp = 0f, la = 0f, wp = 0f, wl = 0f, cp = 0f, ca = 0f;
                int cs = 0, ss = 0, home = 0;
                for (int f = 0; f < pr.stamp.Length; f++)
                {
                    clip.SampleAnimation(inst, f / (float)pr.fps);
                    var L = Conv(pr.letter[f]);
                    if (stamp.gameObject.activeSelf == pr.stampHome[f]) ss++;          // on while in the hand, off while at home
                    if (pr.stampHome[f]) home++;
                    else
                    {   // the hand stamp against Blender's (at home the hand stamp is off and the team's shows)
                        var S = Conv(pr.stamp[f]);
                        sp = Mathf.Max(sp, Vector3.Distance(stamp.position, S.GetColumn(3)));
                        sa = Mathf.Max(sa, Quaternion.Angle(stamp.rotation, Rot(S)));
                    }
                    // the wrists (hand bone heads) against Blender's: from the props' wrists, or in older files the stamp's hand matrix
                    var wr = pr.wristR != null ? KM.MultiplyPoint3x4(pr.wristR[f]) : (Vector3)Conv(pr.stamp[f] * inv).GetColumn(3);
                    wp = Mathf.Max(wp, Vector3.Distance(hand.position, wr));
                    if (pr.wristL != null) wl = Mathf.Max(wl, Vector3.Distance(handL.position, KM.MultiplyPoint3x4(pr.wristL[f])));
                    lp = Mathf.Max(lp, Vector3.Distance(letter.position, L.GetColumn(3)));
                    la = Mathf.Max(la, Quaternion.Angle(letter.rotation, Rot(L)));
                    bool shown = pr.crane != null && pr.craneState[f] != "hidden";
                    if ((crane.localScale.x > 0.5f) != shown) cs++;                  // shown when it should be, hidden otherwise
                    if (pr.crane != null)
                    {
                        var C = Conv(pr.crane[f]);
                        cp = Mathf.Max(cp, Vector3.Distance(crane.position, C.GetColumn(3)));
                        ca = Mathf.Max(ca, Quaternion.Angle(crane.rotation, Rot(C)));
                    }
                }
                lines.Add(c + " (" + pr.stamp.Length + " frames): stamp " + Num(sp * 1000f, "F2") + " mm " + Num(sa, "F2") + " deg, letter " +
                          Num(lp * 1000f, "F2") + " mm " + Num(la, "F2") + " deg, right wrist " + Num(wp * 1000f, "F2") + " mm, left wrist " +
                          (pr.wristL != null ? Num(wl * 1000f, "F2") + " mm" : "(not in the props)") + ", crane " +
                          (pr.crane != null ? Num(cp * 1000f, "F2") + " mm " + Num(ca, "F2") + " deg, " : "") + "wrong visibility frames " + cs +
                          ", hand stamp wrong on/off frames " + ss + (home > 0 ? " (hand empty " + home + " frames: the hand stamp is off and not compared there)" : ""));
            }
            lines.Add(CraneMeshCheck(crane, ReadProps(CraneClip)));
        }
        finally { Object.DestroyImmediate(inst); EditorSceneManager.ClosePreviewScene(stage); }
        return "check (largest gap to the Blender poses): " + string.Join("; ", lines);
    }

    // the crane mesh in crane space (Blender's axes) against the props JSON: its bounding box (size and centre) and the
    // paper's area-weighted centre, which is off the box centre, so a turned or upside-down crane shows
    static string CraneMeshCheck(Transform crane, Props pr)
    {
        var child = crane.GetChild(0);
        var mesh = child.GetComponent<MeshFilter>().sharedMesh;
        var toCrane = KM.transpose * Matrix4x4.TRS(child.localPosition, child.localRotation, child.localScale);
        var v = mesh.vertices;
        var tri = mesh.triangles;
        var lo = Vector3.one * float.MaxValue;
        var hi = -lo;
        var p = v.Select(x => toCrane.MultiplyPoint3x4(x)).ToArray();
        foreach (var q in p) { lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
        var acc = Vector3.zero;
        float area = 0f;
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector3 a = p[tri[i]], b = p[tri[i + 1]], c = p[tri[i + 2]];
            float w = Vector3.Cross(b - a, c - a).magnitude / 2f;
            acc += (a + b + c) / 3f * w;
            area += w;
        }
        var cen = acc / area;
        return "crane mesh in crane space (" + mesh.name + ", " + v.Length + " vertices): size " + Vec((hi - lo) * 1000f, "F1") + " mm (Blender " +
               Vec(pr.craneSize * 1000f, "F1") + "), box centre off " + Num(((lo + hi) / 2f).magnitude * 1000f, "F2") + " mm, paper centre " +
               Vec(cen * 1000f, "F2") + " mm (Blender " + Vec(pr.craneCentroid * 1000f, "F2") + ")";
    }

    // nest ----------------------------------------------------------------------------------------------------------
    public static string Nest()
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (pf == null) throw new FileNotFoundException(PrefabPath + " (run Run first)");
        var pr = ReadProps("Work_A");
        var root = PrefabUtility.LoadPrefabContents(RootPrefabPath);
        string what;
        try
        {
            var slot = root.transform.Find(Slot);
            if (slot == null) throw new InvalidOperationException(RootPrefabPath + ": no " + Slot);
            var arms = slot.Find(pf.name);
            what = arms ? "updated " : "added ";
            if (arms == null) arms = ((GameObject)PrefabUtility.InstantiatePrefab(pf, slot)).transform;
            arms.name = pf.name;
            arms.SetPositionAndRotation(root.transform.TransformPoint(pr.origin), root.transform.rotation * Quaternion.Euler(0f, pr.yaw, 0f));
            arms.localScale = Vector3.one;
            arms.gameObject.SetActive(false);
            // the automatic stamping after V01 plays the hands (BodhiAutoStamp, on the active slot, not on the arms)
            var auto = slot.GetComponent<BodhiAutoStamp>();
            if (auto == null) auto = slot.gameObject.AddComponent<BodhiAutoStamp>();
            auto.arms = arms.GetComponent<BodhiFPArms>();
            PrefabUtility.SaveAsPrefabAsset(root, RootPrefabPath);
            what += Slot + "/" + arms.name + " at " + Vec(arms.position, "F4") + " yaw " + Num(arms.eulerAngles.y, "F1") +
                    " (prefab root at " + Vec(root.transform.position, "F4") + "), inactive";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return "nest: " + what;
    }

    // V01 -----------------------------------------------------------------------------------------------------------
    // The paper crane cutscene V01, played in the CharacterTest project by the V01 chat (docs/24 §6 "V01 꾸러미",
    // 2026-11-13): Bodhi's right hand in the inserts 06 (he takes the cup Emilia holds out; two cameras, the user picks
    // one) and 09 (cheers), each clip on a copy of the arms at 1.15 x placed for its insert (the props JSON's "frame":
    // root at root_unity, yaw 180, uniform scale root_scale). The V01 chat imports PackV01's .unitypackage into
    // CharacterTest, so this prefab has no team code and no team mesh: no BodhiFPArms, no hand letter, stamp or crane, no
    // controller (the V01 Timeline plays the clips). The cup in the hand (HandCup) is a copy of the V01 chat's own
    // takeaway cup in its colours; the clips show it while it is in Bodhi's hand (size 0 while Emilia holds it: the V01
    // chat's cup shows then).
    //   RunV01()    copy-in, import, clips, prefab, check. Needs Run()'s model, materials and outline, no open scene.
    //   CheckV01()  the cup and both wrists against Blender every frame, the cup's base and turn in the room where the
    //               hand takes it and at the end, the cup mesh against the V01 numbers
    //   PackV01()   <repo>/ImPossible-Characters/Characters/Bodhi/export/unity/Bodhi_V01_Hands.unitypackage
    static readonly string[] V01Clips = { "V01_CupTake", "V01_CupTake_UpCam", "V01_Cheers" };
    const string V01PrefabPath = Dir + "/Prefabs/PF_Bodhi_FPArms_V01.prefab";
    const string CupDir = Dir + "/Props";
    const string CupFbx = CupDir + "/SM_Bodhi_HandCup.fbx";                // the V01 chat's SM_Crane01_TakeawayCup.fbx
    const string V01Dir = "01_Scenes/Crane01";                              // in CharacterTest's Assets: read only
    // the V01 chat's cup colours -> ours (the same files under our names)
    static readonly string[][] CupMats = { new[] { "M_Prop_Crane01_CupPaper", "M_Bodhi_CupPaper" }, new[] { "M_Prop_Crane01_CupLid", "M_Bodhi_CupLid" },
                                           new[] { "M_Prop_Crane01_SleeveBodhi", "M_Bodhi_CupSleeve" }, new[] { "M_Prop_Crane01_CupHole", "M_Bodhi_CupHole" },
                                           new[] { "M_Prop_Crane01_SeamBodhi", "M_Bodhi_CupSeam" } };
    const float CupHeight = 0.104f * 1.875f;                                // the cup as built (10.4 cm) at the V01 size (docs/24 §6)
    // the V01 cup has a sip hole in the lid (mesh +z) and a seam down the sleeve (mesh -150 degrees, a cream strip 1-2 mm
    // proud of it). The mesh is turned about its axis by a multiple of 30 degrees, so the 12-sided body the hand holds stays
    // as Blender checked it and only those two move: at 150 the seam is 2.9 mm or more off the hand in all three clips and
    // faces away from their insert cameras, and the hole faces Bodhi (06 19 degrees off, 09 29, the upper 06 camera 50).
    // 11-13 probe over every held frame (docs/24 §6 "V01 꾸러미")
    const float CupTurnDeg = 150f;
    static readonly string[] PackFile = { "Characters", "Bodhi", "export", "unity", "Bodhi_V01_Hands.unitypackage" };

    static string CharacterTest(params string[] parts) =>
        Path.GetFullPath(Path.Combine(new[] { Application.dataPath, "..", "..", "ImPossible_CharacterTest", "Assets" }.Concat(parts).ToArray()));

    public static string RunV01()
    {
        var sb = new StringBuilder();
        sb.AppendLine(CopyInV01());
        sb.AppendLine(ImportV01());
        sb.AppendLine(BakeV01());
        sb.AppendLine(PrefabV01());
        sb.AppendLine(CheckV01());
        return sb.ToString();
    }

    static string Need(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("missing " + path);
        return path;
    }

    public static string CopyInV01()
    {
        if (!Directory.Exists(Repo())) return "copy-in V01: skipped (no ImPossible-Characters beside this project)";
        Directory.CreateDirectory(Disk(CupDir));
        var files = new List<KeyValuePair<string, byte[]>>();
        Action<string, byte[]> add = (to, data) => files.Add(new KeyValuePair<string, byte[]>(to, data));
        foreach (var c in V01Clips)
        {
            add(ClipFbx(c), File.ReadAllBytes(Need(Repo("Characters", "Bodhi", "export", "anim", "A_Bodhi_FP_" + c + ".fbx"))));
            add(PropsJson(c), File.ReadAllBytes(Need(Repo("Characters", "Bodhi", "export", "anim", "A_Bodhi_FP_" + c + ".props.json"))));
        }
        add(CupFbx, File.ReadAllBytes(Need(CharacterTest(V01Dir, "Props", "SM_Crane01_TakeawayCup.fbx"))));
        foreach (var m in CupMats)
        {
            string text = File.ReadAllText(Need(CharacterTest(V01Dir, m[0] + ".mat")));
            if (!text.Contains("m_Name: " + m[0])) throw new InvalidDataException(m[0] + ".mat has no m_Name " + m[0]);
            add(CupDir + "/" + m[1] + ".mat", new UTF8Encoding(false).GetBytes(text.Replace("m_Name: " + m[0], "m_Name: " + m[1])));
        }
        var copied = new List<string>();
        foreach (var kv in files)
        {
            string d = Disk(kv.Key);
            if (File.Exists(d) && File.ReadAllBytes(d).SequenceEqual(kv.Value)) continue;
            File.WriteAllBytes(d, kv.Value);
            copied.Add(Path.GetFileName(kv.Key));
        }
        AssetDatabase.Refresh();
        return "copy-in V01: " + (copied.Count > 0 ? string.Join(", ", copied) : "nothing new") + " (" + (files.Count - copied.Count) + " unchanged)";
    }

    public static string ImportV01()
    {
        var emilia = AssetImporter.GetAtPath(EmiliaDir + "/Models/SK_Emilia.fbx") as ModelImporter;
        var avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
        if (emilia == null || avatar == null) throw new InvalidOperationException("run Run() first: SK_Emilia.fbx's settings and the arms' avatar are the templates");
        var lines = V01Clips.Select(c => ImportClip(c, emilia, avatar)).ToList();
        // the cup: Unity's defaults as in CharacterTest, without the animation
        var ci = AssetImporter.GetAtPath(CupFbx) as ModelImporter;
        if (ci == null) throw new FileNotFoundException(CupFbx + " (run CopyInV01)");
        if (ci.importAnimation || ci.animationType != ModelImporterAnimationType.None)
        {
            ci.importAnimation = false;
            ci.animationType = ModelImporterAnimationType.None;
            ci.SaveAndReimport();
        }
        var mesh = AssetDatabase.LoadAllAssetsAtPath(CupFbx).OfType<Mesh>().FirstOrDefault();
        lines.Add("cup " + (mesh ? mesh.name + " " + mesh.vertexCount + " vertices, " + mesh.subMeshCount + " parts, bounds centre " +
                                   Vec(mesh.bounds.center, "F4") + " size " + Vec(mesh.bounds.size, "F4") : "NO MESH"));
        return "import V01: " + string.Join("; ", lines);
    }

    public static string BakeV01()
    {
        var lines = new List<string>();
        var modelRoot = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).transform;
        foreach (var c in V01Clips)
        {
            var src = SourceClip(c);
            if (src == null) throw new FileNotFoundException(ClipFbx(c) + ": no clip A_Bodhi_FP_" + c + " (run ImportV01)");
            var pr = ReadProps(c);
            if (pr.cup == null) throw new InvalidDataException(PropsJson(c) + ": no cup");
            string path = ClipAnim(c);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool fresh = clip == null;
            if (fresh) clip = new AnimationClip { name = "A_Bodhi_FP_" + c }; else clip.ClearCurves();
            clip.frameRate = pr.fps;
            int bones;
            int rootCurves = CopyBoneCurves(clip, src, modelRoot, c, out bones);
            int held = AddCup(clip, pr);
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(src);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
            if (fresh) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
            lines.Add(c + " " + Num(clip.length, "F3") + " s (" + pr.cup.Length + " frames, the cup in the hand from f" + Array.IndexOf(pr.cupState, "hand") +
                      ", " + held + " frames), bone curves " + bones + " (root curves dropped " + rootCurves + ")");
        }
        AssetDatabase.SaveAssets();
        return "clips V01: " + string.Join("; ", lines);
    }

    // the cup in Bodhi's hand (path HandCup under the root): one key per frame of the props JSON (cup space in the root's
    // axes; the matrices carry 1 / root_scale, so the cup keeps its size in the room), its size stepped: 0 while Emilia
    // holds it, the cup's from half a frame before the hand takes it (so a sample at the grab frame always shows it).
    // Returns the frames in the hand.
    static int AddCup(AnimationClip clip, Props pr)
    {
        const string p = "HandCup";
        int n = pr.cup.Length, held = 0;
        float fps = pr.fps;
        var pos = new Vector3[n];
        var rot = new Quaternion[n];
        var size = new float[n];
        for (int i = 0; i < n; i++)
        {
            var m = Conv(pr.cup[i]);
            pos[i] = m.GetColumn(3);
            var q = Rot(m);
            if (i > 0 && Quaternion.Dot(q, rot[i - 1]) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            rot[i] = q;
            bool inHand = pr.cupState[i] == "hand";
            if (inHand) held++;
            size[i] = inHand ? ((Vector3)m.GetColumn(0)).magnitude : 0f;
        }
        Func<Func<int, float>, AnimationCurve> curve = v =>
        {
            var keys = new Keyframe[n];
            for (int i = 0; i < n; i++)
            {
                float left = i > 0 ? (v(i) - v(i - 1)) * fps : 0f, right = i < n - 1 ? (v(i + 1) - v(i)) * fps : 0f;
                float tan = i == 0 ? right : i == n - 1 ? left : 0.5f * (left + right);
                keys[i] = new Keyframe(i / fps, v(i), tan, tan);
            }
            return new AnimationCurve(keys);
        };
        clip.SetCurve(p, typeof(Transform), "localPosition.x", curve(i => pos[i].x));
        clip.SetCurve(p, typeof(Transform), "localPosition.y", curve(i => pos[i].y));
        clip.SetCurve(p, typeof(Transform), "localPosition.z", curve(i => pos[i].z));
        clip.SetCurve(p, typeof(Transform), "localRotation.x", curve(i => rot[i].x));
        clip.SetCurve(p, typeof(Transform), "localRotation.y", curve(i => rot[i].y));
        clip.SetCurve(p, typeof(Transform), "localRotation.z", curve(i => rot[i].z));
        clip.SetCurve(p, typeof(Transform), "localRotation.w", curve(i => rot[i].w));
        var sk = new List<Keyframe> { new Keyframe(0f, size[0], float.PositiveInfinity, float.PositiveInfinity) };
        for (int i = 1; i < n; i++)
            if (Mathf.Abs(size[i] - size[i - 1]) > 1e-6f) sk.Add(new Keyframe((i - 0.5f) / fps, size[i], float.PositiveInfinity, float.PositiveInfinity));
        if (sk[sk.Count - 1].time < (n - 1) / fps - 1e-6f) sk.Add(new Keyframe((n - 1) / fps, size[n - 1], float.PositiveInfinity, float.PositiveInfinity));
        foreach (var ax in new[] { "x", "y", "z" }) clip.SetCurve(p, typeof(Transform), "localScale." + ax, new AnimationCurve(sk.ToArray()));
        return held;
    }

    public static string PrefabV01()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var outlineMesh = AssetDatabase.LoadAssetAtPath<Mesh>(OutlinePath);
        var outlineMat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Materials/M_Bodhi_Outline.mat");
        var cupModel = AssetDatabase.LoadAssetAtPath<GameObject>(CupFbx);
        var first = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(V01Clips[0]));
        if (!model || !outlineMesh || !outlineMat || !cupModel || !first) throw new InvalidOperationException("run Run() and the V01 steps before PrefabV01 (model, outline, cup, clips)");
        var cupMf = cupModel.GetComponentInChildren<MeshFilter>(true);
        var cupMr = cupMf ? cupMf.GetComponent<MeshRenderer>() : null;
        if (cupMr == null) throw new InvalidDataException(CupFbx + ": no mesh renderer");
        // the V01 chat's slots in its order: sleeve, seam, hole, lid, the paper for the rest (Crane01V2Build.Scene, Bodhi's cup)
        var mats = CupMats.ToDictionary(m => m[1], m => AssetDatabase.LoadAssetAtPath<Material>(CupDir + "/" + m[1] + ".mat"));
        if (mats.Values.Any(m => m == null)) throw new FileNotFoundException("cup materials missing in " + CupDir + " (run CopyInV01)");
        var slots = cupMr.sharedMaterials.Select(m => m ? m.name : "").ToArray();
        var use = slots.Select(n => n.Contains("Sleeve") ? mats["M_Bodhi_CupSleeve"] : n.Contains("Seam") ? mats["M_Bodhi_CupSeam"]
                                  : n.Contains("Hole") ? mats["M_Bodhi_CupHole"] : n.Contains("Lid") ? mats["M_Bodhi_CupLid"] : mats["M_Bodhi_CupPaper"]).ToArray();
        var mesh = cupMf.sharedMesh;
        float s = CupHeight / Mathf.Max(1e-6f, mesh.bounds.size.y);         // to metres whatever the import scale is, as the V01 chat does
        var lines = new List<string>();
        var stage = EditorSceneManager.NewPreviewScene();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, stage);
        try
        {
            inst.name = "PF_Bodhi_FPArms_V01";
            var body = BodyOf(inst);
            body.shadowCastingMode = ShadowCastingMode.Off; body.receiveShadows = false; body.updateWhenOffscreen = true;
            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = null; anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; anim.updateMode = AnimatorUpdateMode.Normal;
            var smr = AddOutline(body, outlineMesh, outlineMat);
            // HandCup = cup space (origin at the base's centre, y up) in the root's axes; its child the V01 mesh at the V01 size.
            // Shadows as the V01 chat's cups (Unity's defaults), so the swap does not show
            var cup = new GameObject("HandCup");
            cup.transform.SetParent(inst.transform, false);
            var cm = new GameObject("SM_Bodhi_HandCup");
            cm.transform.SetParent(cup.transform, false);
            cm.transform.localRotation = Quaternion.Euler(0f, CupTurnDeg, 0f);
            cm.transform.localScale = Vector3.one * s;
            cm.AddComponent<MeshFilter>().sharedMesh = mesh;
            cm.AddComponent<MeshRenderer>().sharedMaterials = use;
            cup.transform.localScale = Vector3.zero;
            first.SampleAnimation(inst, 0f);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            bool ok;
            PrefabUtility.SaveAsPrefabAsset(inst, V01PrefabPath, out ok);
            lines.Add((ok ? "saved " : "FAILED ") + V01PrefabPath + " (pose: " + first.name + " frame 0)");
            lines.Add("hand cup: " + mesh.name + " x " + Num(s, "F4") + ", slots " + string.Join(", ", slots.Select((n, i) => n + " -> " + use[i].name)));
            lines.Add("outline: " + smr.name + " (" + smr.sharedMesh.subMeshCount + " x " + outlineMat.name + "), animator without a controller");
        }
        finally { Object.DestroyImmediate(inst); EditorSceneManager.ClosePreviewScene(stage); }
        return "prefab V01: " + string.Join("; ", lines);
    }

    public static string CheckV01()
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(V01PrefabPath);
        if (pf == null) throw new FileNotFoundException(V01PrefabPath + " (run RunV01)");
        var stage = EditorSceneManager.NewPreviewScene();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, stage);       // the root at the origin: world = root space
        var lines = new List<string>();
        try
        {
            var hand = FindDeep(inst.transform, "mixamorig:RightHand");
            var handL = FindDeep(inst.transform, "mixamorig:LeftHand");
            var cup = inst.transform.Find("HandCup");
            foreach (var c in V01Clips)
            {
                var pr = ReadProps(c);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(c));
                float cp = 0f, ca = 0f, cs = 0f, wp = 0f, wl = 0f;
                int vis = 0;
                for (int f = 0; f < pr.cup.Length; f++)
                {
                    clip.SampleAnimation(inst, f / (float)pr.fps);
                    var C = Conv(pr.cup[f]);
                    bool inHand = pr.cupState[f] == "hand";
                    if ((cup.localScale.x > 1e-3f) != inHand) vis++;
                    if (inHand)
                    {
                        cp = Mathf.Max(cp, Vector3.Distance(cup.position, C.GetColumn(3)));
                        ca = Mathf.Max(ca, Quaternion.Angle(cup.rotation, Rot(C)));
                        cs = Mathf.Max(cs, Mathf.Abs(cup.localScale.x - ((Vector3)C.GetColumn(0)).magnitude));
                    }
                    if (pr.wristR != null) wp = Mathf.Max(wp, Vector3.Distance(hand.position, KM.MultiplyPoint3x4(pr.wristR[f])));
                    if (pr.wristL != null) wl = Mathf.Max(wl, Vector3.Distance(handL.position, KM.MultiplyPoint3x4(pr.wristL[f])));
                }
                // in the room, where the V01 chat puts this copy: the cup's base and the mesh's turn about the up axis
                // (its y rotation, hole and seam included) where the hand takes it and at the end; the V01 chat's own cup
                // must stand at the same turn where they swap
                var room = new List<string>();
                if (pr.hasFrame)
                {
                    inst.transform.SetPositionAndRotation(pr.root, Quaternion.Euler(0f, pr.rootYaw, 0f));
                    inst.transform.localScale = Vector3.one * pr.rootScale;
                    foreach (int f in new[] { Mathf.Max(0, pr.cupGrab), pr.cup.Length - 1 })
                    {
                        clip.SampleAnimation(inst, f / (float)pr.fps);
                        var mesh = cup.GetChild(0);
                        room.Add("f" + f + " base " + Vec(cup.position, "F4") + " cup mesh y " + Num(mesh.eulerAngles.y, "F2") + ", up " +
                                 Num(Vector3.Angle(mesh.up, Vector3.up), "F2") + " deg off, height " + Num(mesh.lossyScale.y * mesh.GetComponent<MeshFilter>().sharedMesh.bounds.size.y * 1000f, "F1") + " mm");
                    }
                    inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    inst.transform.localScale = Vector3.one;
                }
                lines.Add(c + " (" + pr.cup.Length + " frames): cup " + Num(cp * 1000f, "F2") + " mm " + Num(ca, "F2") + " deg, size off " + Num(cs, "F5") +
                          ", wrong visibility frames " + vis + ", right wrist " + Num(wp * 1000f, "F2") + " mm, left wrist " + Num(wl * 1000f, "F2") +
                          " mm; in the room (root " + Vec(pr.root, "F4") + ", yaw " + Num(pr.rootYaw, "F0") + ", scale " + Num(pr.rootScale, "F5") + "): " + string.Join(", ", room));
            }
            lines.Add(CupMeshCheck(cup.GetChild(0)));
        }
        finally { Object.DestroyImmediate(inst); EditorSceneManager.ClosePreviewScene(stage); }
        return "check V01 (largest gap to the Blender poses): " + string.Join("; ", lines);
    }

    // the cup mesh as HandCup holds it (cup space, metres): height, base, the widest ring, the corners of its 12-sided
    // body (all parts but the hole and the seam) against the multiples of 30 degrees about the up axis (then the turn
    // leaves the shape the hand holds as Blender had it), and where the hole and the seam point (degrees, atan2(z, x))
    static string CupMeshCheck(Transform t)
    {
        var mesh = t.GetComponent<MeshFilter>().sharedMesh;
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CupFbx).GetComponentInChildren<MeshRenderer>(true);
        var slots = fbx ? fbx.sharedMaterials.Select(x => x ? x.name : "").ToArray() : new string[0];   // the V01 chat's slot names
        var m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
        var v = mesh.vertices.Select(x => m.MultiplyPoint3x4(x)).ToArray();
        float y0 = v.Min(p => p.y), y1 = v.Max(p => p.y);
        var low = v.Where(p => p.y < y0 + 1e-4f).ToArray();
        var bc = low.Aggregate(Vector3.zero, (a, p) => a + p) / low.Length;
        float widest = v.Max(p => new Vector2(p.x, p.z).magnitude), off = 0f;
        var parts = new List<string>();
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var ix = new HashSet<int>(mesh.GetTriangles(s));
            string slot = s < slots.Length ? slots[s] : "part " + s;
            if (slot.Contains("Hole") || slot.Contains("Seam"))
            {
                var mid = ix.Aggregate(Vector3.zero, (a, i) => a + v[i]) / ix.Count;
                parts.Add(slot + " at " + Num(Mathf.Atan2(mid.z, mid.x) * Mathf.Rad2Deg, "F1") + " deg");
                continue;
            }
            foreach (int i in ix)
            {
                var p = v[i];
                if (new Vector2(p.x, p.z).magnitude < 1e-3f) continue;
                float a = Mathf.Repeat(Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg, 30f);
                off = Mathf.Max(off, Mathf.Min(a, 30f - a));
            }
        }
        return "cup mesh " + mesh.name + " (" + mesh.vertexCount + " vertices, scale " + Num(t.localScale.x, "F4") + ", turned " + Num(t.localEulerAngles.y, "F0") + " deg): height " +
               Num((y1 - y0) * 1000f, "F1") + " mm (V01 " + Num(CupHeight * 1000f, "F1") + "), lowest point " + Num(y0 * 1000f, "F2") + " mm, base centre off the axis " +
               Num(new Vector2(bc.x, bc.z).magnitude * 1000f, "F2") + " mm, widest " + Num(widest * 2000f, "F1") + " mm across (V01 lid rim 151.9), body corners off the 30 degree steps " +
               Num(off, "F2") + " deg, " + string.Join(", ", parts);
    }

    public static string PackV01()
    {
        var paths = new List<string> { ModelPath, OutlinePath, Dir + "/Materials/M_Bodhi_Outline.mat", CupFbx, V01PrefabPath };
        paths.AddRange(Parts.Select(p => Dir + "/Materials/M_Bodhi_" + p + ".mat"));
        paths.AddRange(Parts.Select(p => Dir + "/Textures/T_Bodhi_" + p + ".png"));
        paths.AddRange(CupMats.Select(m => CupDir + "/" + m[1] + ".mat"));
        foreach (var c in V01Clips) { paths.Add(ClipAnim(c)); paths.Add(PropsJson(c)); }
        return Pack(paths, PackFile);
    }

    // a .unitypackage for CharacterTest: only these assets. The shaders and CharacterOutlineFollow (Shared) are in
    // CharacterTest already with the same GUIDs (checked 11-13), and a second copy there would move or replace them, so
    // every other dependency must be one of those, a package's or Unity's built-in (Anim01's stand-in cube and cylinder).
    static string Pack(List<string> paths, string[] packFile)
    {
        var missing = paths.Where(p => string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(p)) || !File.Exists(Disk(p))).ToArray();
        if (missing.Length > 0) throw new FileNotFoundException("not in the project: " + string.Join(", ", missing));
        var outside = AssetDatabase.GetDependencies(paths.ToArray(), true).Where(d => !paths.Contains(d)).ToArray();
        var bad = outside.Where(d => !d.StartsWith("Assets/InGameAnimation/Shared/") && !d.StartsWith("Packages/") &&
                                     !d.StartsWith("Library/unity default resources") && !d.StartsWith("Resources/unity_builtin_extra")).ToArray();
        if (bad.Length > 0) throw new InvalidOperationException("dependencies that CharacterTest would miss: " + string.Join(", ", bad));
        string file = Repo(packFile);
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        AssetDatabase.ExportPackage(paths.ToArray(), file, ExportPackageOptions.Default);
        return "pack: " + string.Join("/", packFile) + " (" + Num(new FileInfo(file).Length / 1024f, "F0") + " KB, " + paths.Count + " assets): " +
               string.Join(", ", paths.Select(Path.GetFileName)) + "; left out, already in CharacterTest or a package: " + string.Join(", ", outside.Select(Path.GetFileName));
    }

    // V01 desk ------------------------------------------------------------------------------------------------------
    // V01 in the game project (user 11-13 22:02: the V01 chat rebuilds V01 in PostOffice_animate3, board V->H-05): Bodhi's
    // arms at the desk in V01's first-person shots at the game's size (1.4 x on the game root: the props JSON's origin,
    // yaw 180, scale 1), no team code, for the V01 Timeline. Shot 12 (A_Bodhi_FP_V01_Crane, V01 62.9-68.9 s): he sets the
    // cup down, picks the paper crane off the next envelope by its tail, looks at it and sets it beside the cup. The
    // prefab has the arms, the outline, the paper crane (HandCrane: the user's new crane, the V01 chat's export
    // Characters/prop/export/SM_PaperCrane_v2.fbx copied with its textures as SM_Bodhi_HandCrane, so the hand keeps the
    // crane Blender checked even if V01's changes) and the cup (HandCup, the V01 cup as in PF_Bodhi_FPArms_V01); no
    // controller and no team code or mesh. The clip keys both for every frame, where they lie before and after the hand
    // too: the V01 chat hides its own crane and cup while it plays. The props cast and take shadows as the V01 chat's.
    // Shot 02 (A_Bodhi_FP_V01_Halt, 11-13 night) is the game's Halt motion on the same prefab, no events, both props hidden.
    // Shot 08's end (A_Bodhi_FP_V01_Toast, 11-14, board V->H-06, V01 44.0-45.6 s): the right hand raises the cup from shot
    // 12's start spot to V01's toast spot at the cut into 09; HandCup in the hand all clip long (shot 12's grip), HandCrane
    // hidden throughout (V01 turns its own Bodhi cup off for the clip's time).
    //   RunV01Desk()    copy-in, import, clips, prefab, check. Needs Run()'s model, materials, outline and Halt clip and
    //                   RunV01()'s cup; no open scene (the crane's import settings and material are the V01 chat's copies here).
    //   CheckV01Desk()  the crane, the cup and both wrists against Blender every frame; in the room: the crane's lowest
    //                   point and turn and the cup's base and turn at the first frame, the pinch and the last frame; the
    //                   crane mesh in crane space; V01_Halt: both wrists against the Halt props, the props hidden;
    //                   V01_Toast: the cup and both wrists every frame, the crane hidden, the cup's base in the room at
    //                   the first and the last frame
    static readonly string[] DeskClips = { "V01_Crane", "V01_Toast" };      // the first one poses the prefab
    // V01 shot 02 on the same prefab (board V->H-05: "되면 샷 02 Halt도 같은 프리팹에서 돌게(소리 이벤트 없는 판)"): the
    // game's Halt motion (the empty right hand stops short as the crane lands, twitches, draws back) as A_Bodhi_FP_V01_Halt:
    // its bone curves, no events, HandCrane and HandCup hidden throughout (V01 flies and lands its own crane there, as the
    // Halt props place it: the V01 pile, yaw 40; the cup comes later). The source is the game's Halt FBX (Run() imports it).
    static readonly string[][] DeskCopies = { new[] { "Halt", "V01_Halt" } };
    const string DeskPrefabPath = Dir + "/Prefabs/PF_Bodhi_FPArms_V01_Desk.prefab";
    const string V01CraneDir = "Assets/InGameAnimation/Anim01/Props";          // the V01 chat's copies here (read only)
    static readonly string[][] CraneFiles = { new[] { "SM_PaperCrane_v2.fbx", "SM_Bodhi_HandCrane.fbx" },
                                              new[] { "T_PaperCrane_v2_BaseColor.png", "T_Bodhi_HandCrane_BaseColor.png" },
                                              new[] { "T_PaperCrane_v2_Normal.png", "T_Bodhi_HandCrane_Normal.png" } };
    const string V01CraneMat = V01CraneDir + "/M_Prop_PaperCrane_v2.mat";
    const string HandCraneMat = CupDir + "/M_Bodhi_HandCrane.mat";
    const float CraneSpan = 0.194f;      // across the wings (user 11-13 20:14: as the old crane; docs/checks/ingame/papercrane_v2.json)
    static string HandCraneFbx => CupDir + "/" + CraneFiles[0][1];

    public static string RunV01Desk()
    {
        var sb = new StringBuilder();
        sb.AppendLine(CopyInDesk());
        sb.AppendLine(ImportDesk());
        sb.AppendLine(BakeDesk());
        sb.AppendLine(PrefabDesk());
        sb.AppendLine(CheckV01Desk());
        return sb.ToString();
    }

    public static string CopyInDesk()
    {
        if (!Directory.Exists(Repo())) return "copy-in V01 desk: skipped (no ImPossible-Characters beside this project)";
        Directory.CreateDirectory(Disk(CupDir));
        var files = new List<KeyValuePair<string, string>>();
        foreach (var c in DeskClips)
        {
            files.Add(new KeyValuePair<string, string>(Repo("Characters", "Bodhi", "export", "anim", "A_Bodhi_FP_" + c + ".fbx"), ClipFbx(c)));
            files.Add(new KeyValuePair<string, string>(Repo("Characters", "Bodhi", "export", "anim", "A_Bodhi_FP_" + c + ".props.json"), PropsJson(c)));
        }
        foreach (var f in CraneFiles) files.Add(new KeyValuePair<string, string>(Repo("Characters", "prop", "export", f[0]), CupDir + "/" + f[1]));
        var copied = new List<string>();
        foreach (var kv in files)
        {
            var data = File.ReadAllBytes(Need(kv.Key));
            string d = Disk(kv.Value);
            if (File.Exists(d) && File.ReadAllBytes(d).SequenceEqual(data)) continue;
            File.WriteAllBytes(d, data);
            copied.Add(Path.GetFileName(kv.Value));
        }
        AssetDatabase.Refresh();
        // the V01 chat's copies here should be the same files (then their import settings fit ours)
        bool same = CraneFiles.All(f => File.Exists(Disk(V01CraneDir + "/" + f[0])) &&
                                        File.ReadAllBytes(Disk(V01CraneDir + "/" + f[0])).SequenceEqual(File.ReadAllBytes(Disk(CupDir + "/" + f[1]))));
        return "copy-in V01 desk: " + (copied.Count > 0 ? string.Join(", ", copied) : "nothing new") + " (" + (files.Count - copied.Count) + " unchanged); the crane files are " +
               (same ? "the same as" : "NOT the same as") + " the V01 chat's in " + V01CraneDir;
    }

    public static string ImportDesk()
    {
        var emilia = AssetImporter.GetAtPath(EmiliaDir + "/Models/SK_Emilia.fbx") as ModelImporter;
        var avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
        if (emilia == null || avatar == null) throw new InvalidOperationException("run Run() first: SK_Emilia.fbx's settings and the arms' avatar are the templates");
        var lines = DeskClips.Select(c => ImportClip(c, emilia, avatar)).ToList();
        lines.Add(ImportCrane());
        return "import V01 desk: " + string.Join("; ", lines);
    }

    // the user's new crane (SM_Bodhi_HandCrane, copied in by CopyIn and CopyInDesk) for PF_Bodhi_FPArms' Halt and the V01
    // desk: the V01 chat's import settings for the same file, no animation, no materials (the prefabs set ours); the
    // textures with the V01 chat's settings; M_Bodhi_HandCrane the V01 chat's material with our textures
    public static string ImportCrane()
    {
        var lines = new List<string>();
        var src = AssetImporter.GetAtPath(V01CraneDir + "/" + CraneFiles[0][0]) as ModelImporter;
        var ci = AssetImporter.GetAtPath(HandCraneFbx) as ModelImporter;
        if (ci == null) throw new FileNotFoundException(HandCraneFbx + " (run CopyIn or CopyInDesk)");
        if (src != null)
        {
            ci.globalScale = src.globalScale; ci.useFileScale = src.useFileScale; ci.useFileUnits = src.useFileUnits; ci.bakeAxisConversion = src.bakeAxisConversion;
            ci.importNormals = src.importNormals; ci.normalCalculationMode = src.normalCalculationMode; ci.normalSmoothingAngle = src.normalSmoothingAngle;
            ci.normalSmoothingSource = src.normalSmoothingSource; ci.importTangents = src.importTangents; ci.meshCompression = src.meshCompression;
            ci.isReadable = src.isReadable; ci.optimizeMeshPolygons = src.optimizeMeshPolygons; ci.optimizeMeshVertices = src.optimizeMeshVertices;
            ci.weldVertices = src.weldVertices; ci.keepQuads = src.keepQuads; ci.indexFormat = src.indexFormat; ci.swapUVChannels = src.swapUVChannels;
            ci.generateSecondaryUV = src.generateSecondaryUV;
        }
        ci.importAnimation = false; ci.animationType = ModelImporterAnimationType.None; ci.materialImportMode = ModelImporterMaterialImportMode.None;
        ci.importCameras = false; ci.importLights = false; ci.importBlendShapes = false;
        ci.SaveAndReimport();
        var texLines = new List<string>();
        for (int i = 1; i < CraneFiles.Length; i++)
        {
            var ts = AssetImporter.GetAtPath(V01CraneDir + "/" + CraneFiles[i][0]) as TextureImporter;
            var td = AssetImporter.GetAtPath(CupDir + "/" + CraneFiles[i][1]) as TextureImporter;
            if (td == null) throw new FileNotFoundException(CupDir + "/" + CraneFiles[i][1] + " (run CopyIn or CopyInDesk)");
            if (ts != null)
            {
                var st = new TextureImporterSettings();
                ts.ReadTextureSettings(st);
                td.SetTextureSettings(st);
                td.textureType = ts.textureType; td.sRGBTexture = ts.sRGBTexture; td.maxTextureSize = ts.maxTextureSize;
                td.textureCompression = ts.textureCompression; td.crunchedCompression = ts.crunchedCompression; td.compressionQuality = ts.compressionQuality;
            }
            else if (CraneFiles[i][1].Contains("Normal")) td.textureType = TextureImporterType.NormalMap;
            td.SaveAndReimport();
            texLines.Add(CraneFiles[i][1] + " " + td.textureType + (td.sRGBTexture ? " sRGB" : " linear") + " max " + td.maxTextureSize);
        }
        // the material: the V01 chat's, its textures swapped for our copies (refilled in place: the GUID stays)
        var vm = AssetDatabase.LoadAssetAtPath<Material>(V01CraneMat);
        if (vm == null) throw new FileNotFoundException(V01CraneMat + " (the V01 chat's crane material: its shader and values)");
        var vBase = AssetDatabase.LoadAssetAtPath<Texture2D>(V01CraneDir + "/" + CraneFiles[1][0]);
        var vNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(V01CraneDir + "/" + CraneFiles[2][0]);
        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CupDir + "/" + CraneFiles[1][1]);
        var normTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CupDir + "/" + CraneFiles[2][1]);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(HandCraneMat);
        bool fresh = mat == null;
        if (fresh) mat = new Material(vm) { name = "M_Bodhi_HandCrane" };
        else { mat.shader = vm.shader; mat.CopyPropertiesFromMaterial(vm); }
        var swapped = new List<string>();
        foreach (var prop in mat.GetTexturePropertyNames())
        {
            var t = mat.GetTexture(prop);
            if (t == null) continue;
            if (t == vBase) { mat.SetTexture(prop, baseTex); swapped.Add(prop + " -> " + baseTex.name); }
            else if (t == vNorm) { mat.SetTexture(prop, normTex); swapped.Add(prop + " -> " + normTex.name); }
            else swapped.Add(prop + " KEPT " + t.name);
        }
        if (fresh) AssetDatabase.CreateAsset(mat, HandCraneMat); else EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        var mesh = AssetDatabase.LoadAllAssetsAtPath(HandCraneFbx).OfType<Mesh>().FirstOrDefault();
        lines.Add("crane " + (mesh ? mesh.name + " " + mesh.vertexCount + " vertices, " + mesh.subMeshCount + " parts, bounds centre " + Vec(mesh.bounds.center, "F4") +
                  " size " + Vec(mesh.bounds.size, "F4") : "NO MESH") + " (import scale " + Num(ci.globalScale, "F3") + ", file scale " + ci.useFileScale + "); " +
                  string.Join(", ", texLines) + "; material " + mat.name + " (" + mat.shader.name + "): " + string.Join(", ", swapped));
        return string.Join("; ", lines);
    }

    public static string BakeDesk()
    {
        var lines = new List<string>();
        var modelRoot = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).transform;
        foreach (var c in DeskClips)
        {
            var src = SourceClip(c);
            if (src == null) throw new FileNotFoundException(ClipFbx(c) + ": no clip A_Bodhi_FP_" + c + " (run ImportDesk)");
            var pr = ReadProps(c);
            bool s12 = pr.crane12 != null && pr.cup12 != null;
            if (!s12 && pr.cup08 == null) throw new InvalidDataException(PropsJson(c) + ": no crane12 and cup12 (shot 12) or cup08 (shot 08)");
            string path = ClipAnim(c);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool fresh = clip == null;
            if (fresh) clip = new AnimationClip { name = "A_Bodhi_FP_" + c }; else clip.ClearCurves();
            clip.frameRate = pr.fps;
            int bones;
            int rootCurves = CopyBoneCurves(clip, src, modelRoot, c, out bones);
            if (s12)
            {
                AddRiding(clip, "HandCrane", pr.crane12, pr.crane12State.Select(s => s != "hand").ToArray(), pr.fps);
                AddRiding(clip, "HandCup", pr.cup12, pr.cup12State.Select(s => s != "hand").ToArray(), pr.fps);
            }
            else
            {
                // shot 08: the cup rides the hand all clip long; no crane (size 0 throughout)
                AddRiding(clip, "HandCup", pr.cup08, pr.cup08State.Select(s => s != "hand").ToArray(), pr.fps);
                float end = (pr.cup08.Length - 1) / (float)pr.fps;
                var zero = new AnimationCurve(new Keyframe(0f, 0f, float.PositiveInfinity, float.PositiveInfinity),
                                              new Keyframe(end, 0f, float.PositiveInfinity, float.PositiveInfinity));
                foreach (var ax in new[] { "x", "y", "z" }) clip.SetCurve("HandCrane", typeof(Transform), "localScale." + ax, zero);
            }
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(src);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
            if (fresh) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
            if (s12)
                lines.Add(c + " " + Num(clip.length, "F3") + " s (" + pr.crane12.Length + " frames; the crane on the envelope f0-f" + (pr.crane12Pinch - 1) + ", in the hand f" +
                          pr.crane12Pinch + "-f" + pr.crane12Set + ", on the desk f" + (pr.crane12Set + 1) + "-; the cup in the hand f0-f" + (pr.cup12Release - 1) +
                          ", on the desk f" + pr.cup12Release + "-), bone curves " + bones + " (root curves dropped " + rootCurves + ")");
            else
                lines.Add(c + " " + Num(clip.length, "F3") + " s (" + pr.cup08.Length + " frames, V01 " + Num(pr.cup08StartS, "F1") + " s = f0; the cup in the hand " +
                          pr.cup08State.Count(s => s == "hand") + " frames, the crane hidden), bone curves " + bones + " (root curves dropped " + rootCurves + ")");
        }
        foreach (var dc in DeskCopies)
        {
            var src = SourceClip(dc[0]);
            if (src == null) throw new FileNotFoundException(ClipFbx(dc[0]) + ": no clip A_Bodhi_FP_" + dc[0] + " (run Run first)");
            var pr = ReadProps(dc[0]);
            string path = ClipAnim(dc[1]);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool fresh = clip == null;
            if (fresh) clip = new AnimationClip { name = "A_Bodhi_FP_" + dc[1] }; else clip.ClearCurves();
            clip.frameRate = pr.fps;
            int bones;
            int rootCurves = CopyBoneCurves(clip, src, modelRoot, dc[0], out bones);
            float end = (pr.stamp.Length - 1) / (float)pr.fps;
            var zero = new AnimationCurve(new Keyframe(0f, 0f, float.PositiveInfinity, float.PositiveInfinity),
                                          new Keyframe(end, 0f, float.PositiveInfinity, float.PositiveInfinity));
            foreach (var p in new[] { "HandCrane", "HandCup" })
                foreach (var ax in new[] { "x", "y", "z" }) clip.SetCurve(p, typeof(Transform), "localScale." + ax, zero);
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(src);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
            if (fresh) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
            lines.Add(dc[1] + " " + Num(clip.length, "F3") + " s (A_Bodhi_FP_" + dc[0] + "'s motion, " + pr.stamp.Length + " frames, no events, HandCrane and HandCup hidden" +
                      (pr.crane != null ? "; the " + pr.craneKind + " crane lands f" + Array.IndexOf(pr.craneState, "landed") + " in its props" : "") + "), bone curves " + bones +
                      " (root curves dropped " + rootCurves + ")");
        }
        AssetDatabase.SaveAssets();
        return "clips V01 desk: " + string.Join("; ", lines);
    }

    // a prop that lies still, rides the hand and lies still again (path under the root; shot 12: the crane envelope ->
    // hand -> desk, the cup hand -> desk): one key per frame of the props JSON, flat while it lies, the mean of the two
    // steps while it moves, and beside a still frame each side along its own step (it leaves and arrives without
    // overshooting); size 1 throughout (it shows the whole clip)
    static void AddRiding(AnimationClip clip, string p, Matrix4x4[] ms, bool[] still, int fps)
    {
        int n = ms.Length;
        float dt = 1f / fps;
        var pos = new Vector3[n];
        var rot = new Quaternion[n];
        for (int i = 0; i < n; i++)
        {
            var m = Conv(ms[i]);
            pos[i] = m.GetColumn(3);
            var q = Rot(m);
            if (i > 0 && Quaternion.Dot(q, rot[i - 1]) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            rot[i] = q;
        }
        Func<Func<int, float>, AnimationCurve> curve = v =>
        {
            var keys = new Keyframe[n];
            for (int i = 0; i < n; i++)
            {
                float left = i > 0 ? (v(i) - v(i - 1)) / dt : 0f, right = i < n - 1 ? (v(i + 1) - v(i)) / dt : 0f;
                float tin, tout;
                if (still[i]) tin = tout = 0f;
                else if (i == 0 || i == n - 1 || still[i - 1] || still[i + 1]) { tin = left; tout = right; }
                else tin = tout = 0.5f * (left + right);
                keys[i] = new Keyframe(i * dt, v(i), tin, tout);
            }
            return new AnimationCurve(keys);
        };
        clip.SetCurve(p, typeof(Transform), "localPosition.x", curve(i => pos[i].x));
        clip.SetCurve(p, typeof(Transform), "localPosition.y", curve(i => pos[i].y));
        clip.SetCurve(p, typeof(Transform), "localPosition.z", curve(i => pos[i].z));
        clip.SetCurve(p, typeof(Transform), "localRotation.x", curve(i => rot[i].x));
        clip.SetCurve(p, typeof(Transform), "localRotation.y", curve(i => rot[i].y));
        clip.SetCurve(p, typeof(Transform), "localRotation.z", curve(i => rot[i].z));
        clip.SetCurve(p, typeof(Transform), "localRotation.w", curve(i => rot[i].w));
        var one = new AnimationCurve(new Keyframe(0f, 1f, float.PositiveInfinity, float.PositiveInfinity),
                                     new Keyframe((n - 1) * dt, 1f, float.PositiveInfinity, float.PositiveInfinity));
        foreach (var ax in new[] { "x", "y", "z" }) clip.SetCurve(p, typeof(Transform), "localScale." + ax, one);
    }

    public static string PrefabDesk()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var outlineMesh = AssetDatabase.LoadAssetAtPath<Mesh>(OutlinePath);
        var outlineMat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Materials/M_Bodhi_Outline.mat");
        var cupModel = AssetDatabase.LoadAssetAtPath<GameObject>(CupFbx);
        var craneModel = AssetDatabase.LoadAssetAtPath<GameObject>(HandCraneFbx);
        var craneMat = AssetDatabase.LoadAssetAtPath<Material>(HandCraneMat);
        var first = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(DeskClips[0]));
        if (!model || !outlineMesh || !outlineMat || !cupModel || !craneModel || !craneMat || !first)
            throw new InvalidOperationException("run Run(), RunV01() and the V01 desk steps before PrefabDesk (model, outline, cup, crane, clips)");
        var cupMf = cupModel.GetComponentInChildren<MeshFilter>(true);
        var cupMr = cupMf ? cupMf.GetComponent<MeshRenderer>() : null;
        var crMf = craneModel.GetComponentInChildren<MeshFilter>(true);
        if (cupMr == null || crMf == null) throw new InvalidDataException("no mesh in " + CupFbx + " or " + HandCraneFbx);
        var mats = CupMats.ToDictionary(m => m[1], m => AssetDatabase.LoadAssetAtPath<Material>(CupDir + "/" + m[1] + ".mat"));
        if (mats.Values.Any(m => m == null)) throw new FileNotFoundException("cup materials missing in " + CupDir + " (run RunV01)");
        var slots = cupMr.sharedMaterials.Select(m => m ? m.name : "").ToArray();
        var use = slots.Select(n => n.Contains("Sleeve") ? mats["M_Bodhi_CupSleeve"] : n.Contains("Seam") ? mats["M_Bodhi_CupSeam"]
                                  : n.Contains("Hole") ? mats["M_Bodhi_CupHole"] : n.Contains("Lid") ? mats["M_Bodhi_CupLid"] : mats["M_Bodhi_CupPaper"]).ToArray();
        float sCup = CupHeight / Mathf.Max(1e-6f, cupMf.sharedMesh.bounds.size.y);
        var crMesh = crMf.sharedMesh;
        float sCrane = CraneSpan / Mathf.Max(1e-6f, crMesh.bounds.size.x);
        var lines = new List<string>();
        var stage = EditorSceneManager.NewPreviewScene();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, stage);
        try
        {
            inst.name = "PF_Bodhi_FPArms_V01_Desk";
            var body = BodyOf(inst);
            body.shadowCastingMode = ShadowCastingMode.Off; body.receiveShadows = false; body.updateWhenOffscreen = true;
            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = null; anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; anim.updateMode = AnimatorUpdateMode.Normal;
            var smr = AddOutline(body, outlineMesh, outlineMat);
            // HandCrane = crane space (the middle of the crane's bottom; Blender's axes with the head at +y) in the root's
            // axes, so the head is the root's -z; its child the mesh (Unity: the head +z, up +y, origin the middle of its
            // bottom) turned 180 degrees about y, CraneSpan across the wings
            var crane = new GameObject("HandCrane");
            crane.transform.SetParent(inst.transform, false);
            var km = new GameObject("SM_Bodhi_HandCrane");
            km.transform.SetParent(crane.transform, false);
            km.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            km.transform.localScale = Vector3.one * sCrane;
            km.AddComponent<MeshFilter>().sharedMesh = crMesh;
            km.AddComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(craneMat, Mathf.Max(1, crMesh.subMeshCount)).ToArray();
            // HandCup as in PF_Bodhi_FPArms_V01 (cup space: the base's centre, up)
            var cup = new GameObject("HandCup");
            cup.transform.SetParent(inst.transform, false);
            var cm = new GameObject("SM_Bodhi_HandCup");
            cm.transform.SetParent(cup.transform, false);
            cm.transform.localRotation = Quaternion.Euler(0f, CupTurnDeg, 0f);
            cm.transform.localScale = Vector3.one * sCup;
            cm.AddComponent<MeshFilter>().sharedMesh = cupMf.sharedMesh;
            cm.AddComponent<MeshRenderer>().sharedMaterials = use;
            first.SampleAnimation(inst, 0f);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            bool ok;
            PrefabUtility.SaveAsPrefabAsset(inst, DeskPrefabPath, out ok);
            lines.Add((ok ? "saved " : "FAILED ") + DeskPrefabPath + " (pose: " + first.name + " frame 0)");
            lines.Add("hand crane: " + crMesh.name + " x " + Num(sCrane, "F4") + " (" + crMesh.subMeshCount + " parts x " + craneMat.name + ")");
            lines.Add("hand cup: " + cupMf.sharedMesh.name + " x " + Num(sCup, "F4") + ", turned " + Num(CupTurnDeg, "F0") + ", slots " + string.Join(", ", slots.Select((n, i) => n + " -> " + use[i].name)));
            lines.Add("outline: " + smr.name + " (" + smr.sharedMesh.subMeshCount + " x " + outlineMat.name + "), animator without a controller");
        }
        finally { Object.DestroyImmediate(inst); EditorSceneManager.ClosePreviewScene(stage); }
        return "prefab V01 desk: " + string.Join("; ", lines);
    }

    public static string CheckV01Desk()
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(DeskPrefabPath);
        if (pf == null) throw new FileNotFoundException(DeskPrefabPath + " (run RunV01Desk)");
        var stage = EditorSceneManager.NewPreviewScene();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, stage);       // the root at the origin: world = root space
        var lines = new List<string>();
        try
        {
            var hand = FindDeep(inst.transform, "mixamorig:RightHand");
            var handL = FindDeep(inst.transform, "mixamorig:LeftHand");
            var crane = inst.transform.Find("HandCrane");
            var cup = inst.transform.Find("HandCup");
            foreach (var c in DeskClips)
            {
                var pr = ReadProps(c);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(c));
                if (clip == null) throw new FileNotFoundException(ClipAnim(c) + " (run BakeDesk)");
                if (pr.crane12 == null && pr.cup08 != null)
                {
                    lines.Add(CheckDesk08(c, pr, clip, inst, hand, handL, crane, cup));
                    continue;
                }
                float kp = 0f, ka = 0f, up = 0f, ua = 0f, wp = 0f, wl = 0f;
                int hidden = 0;
                for (int f = 0; f < pr.crane12.Length; f++)
                {
                    clip.SampleAnimation(inst, f / (float)pr.fps);
                    var K = Conv(pr.crane12[f]);
                    var U = Conv(pr.cup12[f]);
                    kp = Mathf.Max(kp, Vector3.Distance(crane.position, K.GetColumn(3)));
                    ka = Mathf.Max(ka, Quaternion.Angle(crane.rotation, Rot(K)));
                    up = Mathf.Max(up, Vector3.Distance(cup.position, U.GetColumn(3)));
                    ua = Mathf.Max(ua, Quaternion.Angle(cup.rotation, Rot(U)));
                    if (crane.localScale.x < 0.999f || cup.localScale.x < 0.999f) hidden++;
                    if (pr.wristR != null) wp = Mathf.Max(wp, Vector3.Distance(hand.position, KM.MultiplyPoint3x4(pr.wristR[f])));
                    if (pr.wristL != null) wl = Mathf.Max(wl, Vector3.Distance(handL.position, KM.MultiplyPoint3x4(pr.wristL[f])));
                }
                // in the room (the root on the props' origin, yaw 180): where the crane and the cup stand
                inst.transform.SetPositionAndRotation(pr.origin, Quaternion.Euler(0f, pr.yaw, 0f));
                var room = new List<string>();
                var kc = crane.GetChild(0);
                var kv = kc.GetComponent<MeshFilter>().sharedMesh.vertices;
                var uc = cup.GetChild(0);
                foreach (int f in new[] { 0, pr.crane12Pinch, pr.crane12.Length - 1 })
                {
                    clip.SampleAnimation(inst, f / (float)pr.fps);
                    float low = kv.Min(v => kc.TransformPoint(v).y);
                    room.Add("f" + f + " (" + pr.crane12State[f] + ") crane origin " + Vec(kc.position, "F4") + " lowest y " + Num(low, "F4") + ", crane mesh y " +
                             Num(kc.eulerAngles.y, "F1") + " (up " + Num(Vector3.Angle(kc.up, Vector3.up), "F1") + " deg off); cup base " + Vec(cup.position, "F4") +
                             " mesh y " + Num(uc.eulerAngles.y, "F1") + " (up " + Num(Vector3.Angle(uc.up, Vector3.up), "F1") + " deg off)");
                }
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                lines.Add(c + " (" + pr.crane12.Length + " frames): crane " + Num(kp * 1000f, "F2") + " mm " + Num(ka, "F2") + " deg, cup " + Num(up * 1000f, "F2") + " mm " +
                          Num(ua, "F2") + " deg, frames with a prop hidden " + hidden + ", right wrist " + Num(wp * 1000f, "F2") + " mm, left wrist " + Num(wl * 1000f, "F2") +
                          " mm; in the room (root " + Vec(pr.origin, "F4") + ", yaw " + Num(pr.yaw, "F0") + "): " + string.Join("; ", room));
            }
            // V01 shot 02: both wrists against the Halt props every frame, both props hidden every frame
            foreach (var dc in DeskCopies)
            {
                var pr = ReadProps(dc[0]);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(dc[1]));
                if (clip == null) throw new FileNotFoundException(ClipAnim(dc[1]) + " (run BakeDesk)");
                float wp = 0f, wl = 0f;
                int shown = 0;
                for (int f = 0; f < pr.stamp.Length; f++)
                {
                    clip.SampleAnimation(inst, f / (float)pr.fps);
                    if (crane.localScale.x > 1e-6f || cup.localScale.x > 1e-6f) shown++;
                    if (pr.wristR != null) wp = Mathf.Max(wp, Vector3.Distance(hand.position, KM.MultiplyPoint3x4(pr.wristR[f])));
                    if (pr.wristL != null) wl = Mathf.Max(wl, Vector3.Distance(handL.position, KM.MultiplyPoint3x4(pr.wristL[f])));
                }
                lines.Add(dc[1] + " (" + pr.stamp.Length + " frames, " + Num(clip.length, "F3") + " s, events " + AnimationUtility.GetAnimationEvents(clip).Length +
                          "): right wrist " + Num(wp * 1000f, "F2") + " mm, left wrist " + Num(wl * 1000f, "F2") + " mm, frames with a prop shown " + shown);
            }
            lines.Add(DeskCraneMeshCheck(crane.GetChild(0)));
            lines.Add(CupMeshCheck(cup.GetChild(0)));
        }
        finally { Object.DestroyImmediate(inst); EditorSceneManager.ClosePreviewScene(stage); }
        return "check V01 desk (largest gap to the Blender poses): " + string.Join("; ", lines);
    }

    // V01 shot 08's end on the desk prefab: the cup and both wrists against Blender every frame, the crane hidden every
    // frame; in the room (the root on the props' origin, yaw 180) the cup's base and how far its up is off at the first and
    // the last frame (the cut into 09)
    static string CheckDesk08(string c, Props pr, AnimationClip clip, GameObject inst, Transform hand, Transform handL, Transform crane, Transform cup)
    {
        float up = 0f, ua = 0f, wp = 0f, wl = 0f;
        int craneShown = 0, cupHidden = 0;
        for (int f = 0; f < pr.cup08.Length; f++)
        {
            clip.SampleAnimation(inst, f / (float)pr.fps);
            var U = Conv(pr.cup08[f]);
            up = Mathf.Max(up, Vector3.Distance(cup.position, U.GetColumn(3)));
            ua = Mathf.Max(ua, Quaternion.Angle(cup.rotation, Rot(U)));
            if (crane.localScale.x > 1e-6f) craneShown++;
            if (cup.localScale.x < 0.999f) cupHidden++;
            if (pr.wristR != null) wp = Mathf.Max(wp, Vector3.Distance(hand.position, KM.MultiplyPoint3x4(pr.wristR[f])));
            if (pr.wristL != null) wl = Mathf.Max(wl, Vector3.Distance(handL.position, KM.MultiplyPoint3x4(pr.wristL[f])));
        }
        inst.transform.SetPositionAndRotation(pr.origin, Quaternion.Euler(0f, pr.yaw, 0f));
        var room = new List<string>();
        var uc = cup.GetChild(0);
        foreach (int f in new[] { 0, pr.cup08.Length - 1 })
        {
            clip.SampleAnimation(inst, f / (float)pr.fps);
            room.Add("f" + f + " (V01 " + Num(pr.cup08StartS + f / (float)pr.fps, "F3") + " s) cup base " + Vec(cup.position, "F4") + " mesh y " + Num(uc.eulerAngles.y, "F1") +
                     " (up " + Num(Vector3.Angle(uc.up, Vector3.up), "F2") + " deg off)");
        }
        inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return c + " (" + pr.cup08.Length + " frames, " + Num(clip.length, "F3") + " s, events " + AnimationUtility.GetAnimationEvents(clip).Length + "): cup " +
               Num(up * 1000f, "F2") + " mm " + Num(ua, "F2") + " deg, frames with the cup hidden " + cupHidden + ", with the crane shown " + craneShown +
               ", right wrist " + Num(wp * 1000f, "F2") + " mm, left wrist " + Num(wl * 1000f, "F2") + " mm; in the room (root " + Vec(pr.origin, "F4") +
               ", yaw " + Num(pr.yaw, "F0") + "): " + string.Join("; ", room);
    }

    // the crane mesh as HandCrane holds it, in crane space (Blender's axes: x across the wings, y along the body with the
    // head at +y, z up; metres): its size, its lowest point (0: the origin is the middle of its bottom), the box centre
    // across and along, and where the highest point (the tail's tip) is along the body: behind (y < 0) when the head is +y
    static string DeskCraneMeshCheck(Transform child)
    {
        var mesh = child.GetComponent<MeshFilter>().sharedMesh;
        var toCrane = KM.transpose * Matrix4x4.TRS(child.localPosition, child.localRotation, child.localScale);
        var p = mesh.vertices.Select(x => toCrane.MultiplyPoint3x4(x)).ToArray();
        var lo = Vector3.one * float.MaxValue;
        var hi = -lo;
        foreach (var q in p) { lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
        var top = p.OrderByDescending(q => q.z).First();
        return "crane mesh in crane space (" + mesh.name + ", " + mesh.vertexCount + " vertices, scale " + Num(child.localScale.x, "F4") + "): size " + Vec((hi - lo) * 1000f, "F1") +
               " mm (Blender 194.0, 193.0, 114.5: across, along, up), lowest " + Num(lo.z * 1000f, "F2") + " mm, box centre across " + Num((lo.x + hi.x) * 500f, "F2") +
               " along " + Num((lo.y + hi.y) * 500f, "F2") + " mm, the tail's tip at " + Vec(top * 1000f, "F1") + " mm (behind: y < 0)";
    }

    // Anim01 ----------------------------------------------------------------------------------------------------------
    // The time passage after V01 (Anim01, board V->H-01, docs/24 §6 "Anim01 팔", 2026-11-13): the automatic stamping loops
    // on the 1.4 x arms with no team code. First made for the V01 chat's CharacterTest blockout as PackAnim01's
    // .unitypackage (no team mesh, user 11-13 13:50); then Anim01 moved into the game scene PostOffice_animate3 (user
    // 14:50, 15:05), where the prefab is used as it is. Beside PF_Bodhi_FPArms:
    //  - the props in hand (user 15:29, "진짜 소품으로 바꾸기"): PF_Bodhi_FPArms' own, the team's meshes and materials
    //    referenced (not copied) and the stamp's TextMeshPro "Return" label, each placed in its holder as there.
    //    PrefabAnim01(false) makes the stand-ins instead (for the package): the same size in Unity's own cube and
    //    cylinder, measured from those props: the stamp's ink pad a box; its base, neck and handle (8- and 10-sided
    //    prisms) cylinders of the same height and footprint area; the letter its bounding box (8.1 mm: the envelope is
    //    thinner at the edges). The team colours, the letter's times its texture's mean. No "Return" label.
    //  - the hand letter hangs from the left shoulder (path <left shoulder>/HandLetter), the stamp from the right hand, so
    //    an arm mask (AM_Bodhi_FP_LeftArm, AM_Bodhi_FP_RightArm) moves one arm together with its prop on a Timeline override
    //    track. The letter is baked in shoulder space, one key per frame (the shoulder sways a little), with the game's
    //    tangents (still on the pile and in the basket, the landing arrives and stops).
    //  - its own five clips (no crane; no sound events: their receiver is team code) and controller (no Halt).
    //  - PickStamp (11-14, user 04:35 "손과 잇는거 좋아"; board H->V-13/14): V01 shot 12's last frame -> the right hand takes
    //    the Return stamp from where the game keeps it -> Work_A frame 0 (35 frames; the controller goes on to Work_A).
    //    While carried the stamp turns in the hand (54 deg, to the work grip), so every clip keys HandStamp's place on the
    //    hand (one key per frame in PickStamp, the work grip held in the others). DeskStamp, a copy of the same props
    //    under the root where the game keeps the stamp, stands in for the team's stamp (Anim01 hides that one) until the
    //    hand closes on it: on in PickStamp's frames with the stamp at home, off everywhere else (saved hidden).
    //   RunAnim01()   clips, controller, prefab, masks, check. Needs Run()'s model, materials, outline, clips and
    //                 PF_Bodhi_FPArms; no open scene. When only the props change: PrefabAnim01, MasksAnim01, CheckAnim01.
    //   CheckAnim01() every frame against Blender, half a frame on against the game's letter, the masks on a layer mixer,
    //                 how far the props move when an arm plays other frames than the spine, the props against the game
    //                 arms' (team props) or the arms inside the stand-ins, the props' places in the room
    //   PackAnim01()  <repo>/ImPossible-Characters/Characters/Bodhi/export/unity/Bodhi_Anim01_Arms.unitypackage, with the
    //                 stand-ins only (no team mesh): PrefabAnim01(false), PackAnim01(), then PrefabAnim01() again
    static readonly string[] A01Clips = { "Work_A", "Work_B", "Stop", "Rest", "Enter", "PickStamp", "Anim01_Sip" };
    static string A01Anim(string c) => AnimDir + (c.StartsWith("Anim01_") ? "/A_Bodhi_FP_" : "/A_Bodhi_FP_Anim01_") + c + ".anim";
    const string DeskStampName = "DeskStamp";
    const string A01ControllerPath = AnimDir + "/AC_Bodhi_FP_Anim01.controller";
    const string A01PrefabPath = Dir + "/Prefabs/PF_Bodhi_FPArms_Anim01.prefab";
    static string MaskPath(string side) => AnimDir + "/AM_Bodhi_FP_" + side + "Arm.mask";
    const string LetterBone = "mixamorig:LeftShoulder";
    // the team's prop materials -> the stand-ins' (Props/), and the parts that are boxes (the others are round)
    static readonly string[][] StandInMats = { new[] { "Blue", "M_Bodhi_StandIn_Letter" }, new[] { "Solid_charcoal", "M_Bodhi_StandIn_Charcoal" },
                                               new[] { "Solid_wood_dark", "M_Bodhi_StandIn_WoodDark" }, new[] { "Solid_wood_mid", "M_Bodhi_StandIn_WoodMid" } };
    static readonly HashSet<string> BoxParts = new HashSet<string> { "letternew", "Ink_Pad" };
    static readonly string[] A01PackFile = { "Characters", "Bodhi", "export", "unity", "Bodhi_Anim01_Arms.unitypackage" };

    public static string RunAnim01(bool realProps = true)
    {
        var sb = new StringBuilder();
        sb.AppendLine(BakeAnim01());
        sb.AppendLine(MakeController(A01ControllerPath, A01Clips, A01Anim));
        sb.AppendLine(PrefabAnim01(realProps));
        sb.AppendLine(MasksAnim01());
        sb.AppendLine(CheckAnim01());
        return sb.ToString();
    }

    public static string BakeAnim01()
    {
        var lines = new List<string>();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null) throw new FileNotFoundException(ModelPath + " (run Run first)");
        var modelRoot = model.transform;
        string handPath = AnimationUtility.CalculateTransformPath(FindDeep(modelRoot, "mixamorig:RightHand"), modelRoot);
        string letterPath = AnimationUtility.CalculateTransformPath(FindDeep(modelRoot, LetterBone), modelRoot) + "/HandLetter";
        var stage = EditorSceneManager.NewPreviewScene();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, stage);      // the shoulder in root space, frame by frame
        try
        {
            var shoulder = FindDeep(inst.transform, LetterBone);
            var handT = FindDeep(inst.transform, "mixamorig:RightHand");
            // the work grip: the stamp's place on the hand in Work_A frame 0 (PrefabAnim01 saves HandStamp there)
            var srcA = SourceClip("Work_A");
            if (srcA == null) throw new FileNotFoundException(ClipFbx("Work_A") + " (run Run first)");
            srcA.SampleAnimation(inst, 0f);
            var grip = (inst.transform.worldToLocalMatrix * handT.localToWorldMatrix).inverse * Conv(ReadProps("Work_A").stamp[0]);
            foreach (var c in A01Clips)
            {
                var src = SourceClip(c);
                if (src == null) throw new FileNotFoundException(ClipFbx(c) + ": no clip A_Bodhi_FP_" + c + " (run Run first)");
                var pr = ReadProps(c);
                var parent = new Matrix4x4[pr.letter.Length];
                var handM = new Matrix4x4[pr.letter.Length];
                for (int i = 0; i < parent.Length; i++)
                {
                    src.SampleAnimation(inst, i / (float)pr.fps);
                    parent[i] = inst.transform.worldToLocalMatrix * shoulder.localToWorldMatrix;
                    handM[i] = inst.transform.worldToLocalMatrix * handT.localToWorldMatrix;
                }
                string path = A01Anim(c);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                bool fresh = clip == null;
                if (fresh) clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(path) }; else clip.ClearCurves();
                clip.frameRate = pr.fps;
                int bones;
                int rootCurves = CopyBoneCurves(clip, src, modelRoot, c, out bones);
                AddLetter(clip, pr, letterPath, parent);
                int home = AddStampShown(clip, pr, handPath);
                string place = AddStampPlace(clip, pr, handPath + "/HandStamp", handM, grip);
                int desk = AddDeskShown(clip, pr);
                clip.EnsureQuaternionContinuity();
                var settings = AnimationUtility.GetAnimationClipSettings(src);
                settings.loopTime = Looping.Contains(c);
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
                if (fresh) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
                lines.Add(c + " " + Num(clip.length, "F3") + " s (" + pr.letter.Length + " frames" + (settings.loopTime ? ", loop" : "") + "), bone curves " + bones +
                          " (root curves dropped " + rootCurves + "), stamp on the hand: " + place + (home > 0 ? ", hand empty " + home + " frames, " + DeskStampName + " on " + desk + " frames" : ""));
            }
        }
        finally { Object.DestroyImmediate(inst); EditorSceneManager.ClosePreviewScene(stage); }
        AssetDatabase.SaveAssets();
        return "clips Anim01 (letter under " + LetterBone + ", no crane, no events): " + string.Join("; ", lines);
    }

    // HandStamp's place on the hand (localPosition, localRotation; path <right hand>/HandStamp), keyed in every Anim01 clip
    // (PickStamp: the stamp turns in the hand): the props JSON's stamp in the hand bone's space, frame by frame. A clip
    // whose stamp stays on the work grip (within 0.05 mm, 0.01 deg) holds the grip itself (two keys); the others get one
    // key per frame, flat while the stamp is at home (hidden there) and the mean of the two steps while it moves.
    static string AddStampPlace(AnimationClip clip, Props pr, string p, Matrix4x4[] hand, Matrix4x4 grip)
    {
        int n = pr.stamp.Length;
        float dt = 1f / pr.fps, dp = 0f, da = 0f, ds = 0f;
        var pos = new Vector3[n];
        var rot = new Quaternion[n];
        var gs = new Vector3(grip.GetColumn(0).magnitude, grip.GetColumn(1).magnitude, grip.GetColumn(2).magnitude);
        for (int i = 0; i < n; i++)
        {
            var m = hand[i].inverse * Conv(pr.stamp[i]);
            pos[i] = m.GetColumn(3);
            var q = Rot(m);
            if (i > 0 && Quaternion.Dot(q, rot[i - 1]) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            rot[i] = q;
            var s = new Vector3(m.GetColumn(0).magnitude, m.GetColumn(1).magnitude, m.GetColumn(2).magnitude);
            ds = Mathf.Max(ds, Vector3.Distance(s, gs));
            if (pr.stampHome[i]) continue;
            dp = Mathf.Max(dp, Vector3.Distance(pos[i], grip.GetColumn(3)));
            da = Mathf.Max(da, Quaternion.Angle(q, Rot(grip)));
        }
        if (ds > 1e-4f) throw new InvalidDataException(clip.name + ": the stamp's scale on the hand changes (" + ds + ")");
        bool held = !pr.stampHome.Any(h => h) && dp < 5e-5f && da < 0.01f;
        float end = (n - 1) * dt;
        Func<Func<int, float>, AnimationCurve> curve = v =>
        {
            if (held) return new AnimationCurve(new Keyframe(0f, v(-1), 0f, 0f), new Keyframe(end, v(-1), 0f, 0f));
            var keys = new Keyframe[n];
            for (int i = 0; i < n; i++)
            {
                float left = i > 0 ? (v(i) - v(i - 1)) / dt : 0f, right = i < n - 1 ? (v(i + 1) - v(i)) / dt : 0f;
                float tan = pr.stampHome[i] ? 0f : i == 0 ? right : i == n - 1 ? left : 0.5f * (left + right);
                keys[i] = new Keyframe(i * dt, v(i), tan, tan);
            }
            return new AnimationCurve(keys);
        };
        var gp = (Vector3)grip.GetColumn(3);
        var gq = Rot(grip);
        if (Quaternion.Dot(gq, rot[0]) < 0f) gq = new Quaternion(-gq.x, -gq.y, -gq.z, -gq.w);
        clip.SetCurve(p, typeof(Transform), "localPosition.x", curve(i => i < 0 ? gp.x : pos[i].x));
        clip.SetCurve(p, typeof(Transform), "localPosition.y", curve(i => i < 0 ? gp.y : pos[i].y));
        clip.SetCurve(p, typeof(Transform), "localPosition.z", curve(i => i < 0 ? gp.z : pos[i].z));
        clip.SetCurve(p, typeof(Transform), "localRotation.x", curve(i => i < 0 ? gq.x : rot[i].x));
        clip.SetCurve(p, typeof(Transform), "localRotation.y", curve(i => i < 0 ? gq.y : rot[i].y));
        clip.SetCurve(p, typeof(Transform), "localRotation.z", curve(i => i < 0 ? gq.z : rot[i].z));
        clip.SetCurve(p, typeof(Transform), "localRotation.w", curve(i => i < 0 ? gq.w : rot[i].w));
        return held ? "the work grip held (off it " + Num(dp * 1000f, "F3") + " mm, " + Num(da, "F3") + " deg)"
                    : "keyed every frame (off the work grip up to " + Num(dp * 1000f, "F1") + " mm, " + Num(da, "F1") + " deg while in the hand)";
    }

    // DeskStamp on or off (GameObject active, under the root), keyed in every Anim01 clip: on while the props JSON has the
    // stamp at home (PickStamp's frames before the hand closes on it), off everywhere else. Returns the frames it is on.
    static int AddDeskShown(AnimationClip clip, Props pr)
    {
        float dt = 1f / pr.fps;
        int n = pr.stamp.Length, on = 0;
        var keys = new List<Keyframe>();
        for (int i = 0; i < n; i++)
        {
            if (pr.stampHome[i]) on++;
            if (i == 0 || i == n - 1 || pr.stampHome[i] != pr.stampHome[i - 1])
                keys.Add(new Keyframe(i * dt, pr.stampHome[i] ? 1f : 0f, float.PositiveInfinity, float.PositiveInfinity));
        }
        clip.SetCurve(DeskStampName, typeof(GameObject), "m_IsActive", new AnimationCurve(keys.ToArray()));
        return on;
    }

    public static string PrefabAnim01(bool realProps = true)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var game = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);               // the game's arms: their props (or the props' size)
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(A01ControllerPath);
        var outlineMesh = AssetDatabase.LoadAssetAtPath<Mesh>(OutlinePath);
        var outlineMat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Materials/M_Bodhi_Outline.mat");
        var workA = AssetDatabase.LoadAssetAtPath<AnimationClip>(A01Anim("Work_A"));
        if (!model || !game || !ctrl || !outlineMesh || !outlineMat || !workA) throw new InvalidOperationException("run Run(), BakeAnim01 and the Anim01 controller before PrefabAnim01");
        var srcLetter = game.transform.Find("HandLetter");
        var srcStamp = FindDeep(game.transform, "HandStamp");
        if (srcLetter == null || srcStamp == null) throw new InvalidDataException(PrefabPath + ": no HandLetter or HandStamp");
        var mats = realProps ? null : StandInMaterials(srcLetter, srcStamp);
        var pr = ReadProps("Work_A");
        var lines = new List<string>();
        var stage = EditorSceneManager.NewPreviewScene();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, stage);
        var gi = realProps ? (GameObject)PrefabUtility.InstantiatePrefab(game, stage) : null;   // the team props are copied from a copy of the game's arms
        try
        {
            inst.name = "PF_Bodhi_FPArms_Anim01";
            var body = BodyOf(inst);
            body.shadowCastingMode = ShadowCastingMode.Off; body.receiveShadows = false; body.updateWhenOffscreen = true;
            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; anim.updateMode = AnimatorUpdateMode.Normal;
            var smr = AddOutline(body, outlineMesh, outlineMat);
            var letter = new GameObject("HandLetter");
            letter.transform.SetParent(FindDeep(inst.transform, LetterBone), false);
            if (realProps) lines.Add(CopyProps(gi.transform.Find("HandLetter"), letter.transform));
            else foreach (Transform part in srcLetter) lines.Add(StandIn(srcLetter, part, letter.transform, mats));
            var hand = FindDeep(inst.transform, "mixamorig:RightHand");
            var stamp = new GameObject("HandStamp");
            stamp.transform.SetParent(hand, false);
            if (realProps) lines.Add(CopyProps(FindDeep(gi.transform, "HandStamp"), stamp.transform));
            else foreach (Transform part in srcStamp) if (StampParts.Contains(part.name)) lines.Add(StandIn(srcStamp, part, stamp.transform, mats));
            // the desk copy of the same stamp (PickStamp, 11-14): under the root where the game keeps it (PickStamp's frame
            // 0, the stamp at home), saved hidden; the clips show it while the hand has not taken the stamp
            var prPick = ReadProps("PickStamp");
            if (!prPick.stampHome[0]) throw new InvalidDataException(PropsJson("PickStamp") + ": the stamp is not at home in frame 0");
            var desk = new GameObject(DeskStampName);
            desk.transform.SetParent(inst.transform, false);
            if (realProps) lines.Add(CopyProps(FindDeep(gi.transform, "HandStamp"), desk.transform));
            else foreach (Transform part in srcStamp) if (StampParts.Contains(part.name)) lines.Add(StandIn(srcStamp, part, desk.transform, mats));
            // frame 0 of Work_A (the work pose) for the saved prefab, and the stamp's place on the hand from it, as Prefab()
            workA.SampleAnimation(inst, 0f);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            float err = SetLocal(stamp.transform, hand.worldToLocalMatrix * Conv(pr.stamp[0]));
            float deskErr = SetLocal(desk.transform, Conv(prPick.stamp[0]));
            desk.SetActive(false);
            lines.Add(DeskStampName + " at " + Vec(desk.transform.localPosition * 1000f, "F1") + " mm, rot " + Vec(desk.transform.localEulerAngles, "F1") +
                      " (root space, saved hidden), matrix error " + deskErr.ToString("E1", CultureInfo.InvariantCulture));
            bool ok;
            PrefabUtility.SaveAsPrefabAsset(inst, A01PrefabPath, out ok);
            lines.Insert(0, (ok ? "saved " : "FAILED ") + A01PrefabPath + " (" + (realProps ? "the team's props" : "stand-ins") + "; pose: Work_A frame 0, controller " +
                            ctrl.name + ", outline " + smr.name + ")");
            lines.Add("stamp on " + hand.name + " at " + Vec(stamp.transform.localPosition * 1000f, "F1") + " mm, rot " + Vec(stamp.transform.localEulerAngles, "F1") +
                      " (PF_Bodhi_FPArms " + Vec(srcStamp.localPosition * 1000f, "F1") + " mm, " + Vec(srcStamp.localEulerAngles, "F1") + "), matrix error " +
                      err.ToString("E1", CultureInfo.InvariantCulture));
        }
        finally { Object.DestroyImmediate(inst); if (gi != null) Object.DestroyImmediate(gi); EditorSceneManager.ClosePreviewScene(stage); }
        return "prefab Anim01: " + string.Join("; ", lines);
    }

    // PF_Bodhi_FPArms' props themselves under the new holder (user 15:29): every child of the game's holder copied as a
    // whole object (the team's meshes and materials are referenced, not copied; the stamp's TextMeshPro label builds
    // its own mesh), placed in the new holder as in its own. Both holders are the same prop space (the letter's or the
    // stamp's), so the same local values put the props where the game's arms have them.
    static string CopyProps(Transform src, Transform holder)
    {
        if (src == null) throw new InvalidDataException(PrefabPath + ": no prop holder for " + holder.name);
        var names = new List<string>();
        float dp = 0f, da = 0f, ds = 0f;
        foreach (Transform part in src)
        {
            var go = Object.Instantiate(part.gameObject, holder, false);
            go.name = part.name;
            dp = Mathf.Max(dp, Vector3.Distance(go.transform.localPosition, part.localPosition));
            da = Mathf.Max(da, Quaternion.Angle(go.transform.localRotation, part.localRotation));
            ds = Mathf.Max(ds, Vector3.Distance(go.transform.localScale, part.localScale));
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            var mr = go.GetComponent<MeshRenderer>();
            names.Add(part.name + (mr != null && !IsLabel(go.transform) ? " [" + string.Join(", ", mr.sharedMaterials.Select(m => m ? m.name : "none")) + "]" : ""));
        }
        if (dp > 1e-6f || da > 1e-3f || ds > 1e-6f) throw new InvalidOperationException(holder.name + ": a copied prop moved in its holder (" + dp + " m, " + da + " deg, scale " + ds + ")");
        return holder.name + " with PF_Bodhi_FPArms' props: " + string.Join(", ", names);
    }

    // the stamp's "Return" label (a TextMeshPro: the type is found by name, so this file needs no TextMeshPro reference)
    static Component LabelText(Transform t) => t.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "TextMeshPro");
    static bool IsLabel(Transform t) => LabelText(t) != null;

    // a prop part with a mesh of its own (the stand-ins, the team's letter and stamp parts; not the label)
    static bool IsShape(Transform t)
    {
        var mf = t.GetComponent<MeshFilter>();
        return mf != null && mf.sharedMesh != null && !IsLabel(t);
    }

    // the label as it builds itself: its text, the vertices of the mesh it makes, the renderer on or off
    static string LabelState(Transform t)
    {
        var tmp = LabelText(t);
        if (tmp == null) return t.name + ": no TextMeshPro";
        var force = tmp.GetType().GetMethod("ForceMeshUpdate", new[] { typeof(bool), typeof(bool) });
        if (force != null) force.Invoke(tmp, new object[] { true, false });
        var textProp = tmp.GetType().GetProperty("text");
        var text = textProp != null ? textProp.GetValue(tmp, null) as string : null;
        var mf = t.GetComponent<MeshFilter>();
        var mr = t.GetComponent<MeshRenderer>();
        return t.name + ": TextMeshPro \"" + text + "\", mesh " + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.vertexCount : 0) + " vertices, renderer " +
               (mr != null && mr.enabled ? "on" : "off") + ", font " + FontName(tmp);
    }

    static string FontName(Component tmp)
    {
        var p = tmp.GetType().GetProperty("font");
        var f = p != null ? p.GetValue(tmp, null) as Object : null;
        return f != null ? f.name : "none";
    }

    // one prop part of PF_Bodhi_FPArms as a stand-in under the new holder, placed in the holder as the part is in its own:
    // a box part as Unity's cube over the mesh's own bounds, a round part (the stamp's 8- and 10-sided prisms, standing on
    // the holder's y) as Unity's cylinder of the same height and footprint area (the area of its upward faces). The
    // primitives are the ones GameObject.CreatePrimitive uses ("Cylinder.fbx" is an older cylinder twice as wide), sized
    // by their own bounds.
    static string StandIn(Transform srcHolder, Transform part, Transform holder, Dictionary<string, Material> mats)
    {
        var mesh = part.GetComponent<MeshFilter>().sharedMesh;
        var teamMat = part.GetComponent<MeshRenderer>().sharedMaterial;
        Material mat;
        if (teamMat == null || !mats.TryGetValue(teamMat.name, out mat)) throw new InvalidDataException(part.name + ": no stand-in colour for its material");
        var toHolder = srcHolder.worldToLocalMatrix * part.localToWorldMatrix;
        var v = mesh.vertices.Select(x => toHolder.MultiplyPoint3x4(x)).ToArray();
        float y0 = v.Min(p => p.y), y1 = v.Max(p => p.y);
        bool isBox = BoxParts.Contains(part.name);
        var unit = Resources.GetBuiltinResource<Mesh>(isBox ? "Cube.fbx" : "New-Cylinder.fbx");
        if (unit == null || unit.name != (isBox ? "Cube" : "Cylinder")) throw new InvalidOperationException("Unity's " + (isBox ? "cube" : "cylinder") + " mesh not found");
        var ub = unit.bounds;
        var go = new GameObject("StandIn_" + part.name) { layer = holder.gameObject.layer };
        go.transform.SetParent(holder, false);
        string what;
        if (isBox)
        {
            var fit = Matrix4x4.TRS(mesh.bounds.center, Quaternion.identity, mesh.bounds.size) *
                      Matrix4x4.TRS(-Vector3.Scale(ub.center, new Vector3(1f / ub.size.x, 1f / ub.size.y, 1f / ub.size.z)), Quaternion.identity,
                                    new Vector3(1f / ub.size.x, 1f / ub.size.y, 1f / ub.size.z));
            SetLocal(go.transform, toHolder * fit);
            what = "box " + Vec(Vector3.Scale(go.transform.localScale, ub.size) * 1000f, "F1") + " mm";
        }
        else
        {
            var tri = mesh.triangles;
            float area = 0f;
            for (int i = 0; i < tri.Length; i += 3)
            {
                var n = Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]);
                if (n.y > 0.9f * n.magnitude) area += n.y / 2f;                       // an upward face's footprint
            }
            float r = Mathf.Sqrt(area / Mathf.PI), corner = v.Max(p => new Vector2(p.x, p.z).magnitude);
            var s = new Vector3(2f * r / ub.size.x, (y1 - y0) / ub.size.y, 2f * r / ub.size.z);
            go.transform.localScale = s;
            go.transform.localPosition = new Vector3((v.Min(p => p.x) + v.Max(p => p.x)) / 2f, (y0 + y1) / 2f, (v.Min(p => p.z) + v.Max(p => p.z)) / 2f) - Vector3.Scale(ub.center, s);
            what = "cylinder radius " + Num(r * 1000f, "F2") + " mm (the prism's corners " + Num(corner * 1000f, "F2") + ")";
        }
        go.AddComponent<MeshFilter>().sharedMesh = unit;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        return go.name + ": " + what + ", y " + Num(y0 * 1000f, "F1") + " to " + Num(y1 * 1000f, "F1") + " mm, " + mat.name;
    }

    // the stand-ins' materials (Props/M_Bodhi_StandIn_*.mat, URP Lit like the team's): the team material's base colour,
    // smoothness and metallic; for the letter its base colour times its texture's mean (the texture is not taken).
    // Keyed by the team material's name.
    static Dictionary<string, Material> StandInMaterials(Transform srcLetter, Transform srcStamp)
    {
        var team = new Dictionary<string, Material>();
        foreach (var r in srcLetter.GetComponentsInChildren<MeshRenderer>(true).Concat(srcStamp.GetComponentsInChildren<MeshRenderer>(true)))
            foreach (var m in r.sharedMaterials) if (m != null && !team.ContainsKey(m.name)) team[m.name] = m;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new InvalidOperationException("no Universal Render Pipeline/Lit shader");
        var made = new Dictionary<string, Material>();
        foreach (var sm in StandInMats)
        {
            Material t;
            if (!team.TryGetValue(sm[0], out t)) throw new InvalidDataException(PrefabPath + ": no prop material " + sm[0]);
            var colour = t.HasProperty("_BaseColor") ? t.GetColor("_BaseColor") : t.color;
            var tex = t.HasProperty("_BaseMap") ? t.GetTexture("_BaseMap") : null;
            if (tex != null) colour *= MeanColour(tex);
            colour.a = 1f;
            string path = CupDir + "/" + sm[1] + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool fresh = mat == null;
            if (fresh) mat = new Material(shader); else mat.shader = shader;
            mat.SetColor("_BaseColor", colour);
            foreach (var p in new[] { "_Smoothness", "_Metallic" }) if (t.HasProperty(p)) mat.SetFloat(p, t.GetFloat(p));
            if (fresh) AssetDatabase.CreateAsset(mat, path); else EditorUtility.SetDirty(mat);
            made[sm[0]] = mat;
        }
        AssetDatabase.SaveAssets();
        return made;
    }

    static Color MeanColour(Texture tex)
    {
        var rt = RenderTexture.GetTemporary(32, 32, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var prev = RenderTexture.active;
        Graphics.Blit(tex, rt);
        RenderTexture.active = rt;
        var t = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        t.ReadPixels(new Rect(0, 0, 32, 32), 0, 0);
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        var px = t.GetPixels();
        Object.DestroyImmediate(t);
        var sum = Color.clear;
        foreach (var p in px) sum += p;
        return sum / px.Length;
    }

    // the two arm masks for Timeline override tracks: one shoulder and everything under it (the arm, the hand, its prop);
    // the root, the spine and the other arm off. A Generic rig's mask goes by transform path.
    public static string MasksAnim01()
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(A01PrefabPath);
        if (pf == null) throw new FileNotFoundException(A01PrefabPath + " (run PrefabAnim01)");
        var lines = new List<string>();
        foreach (var side in new[] { "Left", "Right" })
        {
            string path = MaskPath(side);
            string top = AnimationUtility.CalculateTransformPath(FindDeep(pf.transform, "mixamorig:" + side + "Shoulder"), pf.transform);
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            bool fresh = mask == null;
            if (fresh) mask = new AvatarMask();
            mask.transformCount = 0;
            mask.AddTransformPath(pf.transform, true);
            var on = new List<string>();
            for (int i = 0; i < mask.transformCount; i++)
            {
                string p = mask.GetTransformPath(i);
                bool active = p == top || p.StartsWith(top + "/");
                mask.SetTransformActive(i, active);
                if (active) on.Add(p);
            }
            if (fresh) AssetDatabase.CreateAsset(mask, path); else EditorUtility.SetDirty(mask);
            lines.Add(Path.GetFileName(path) + " " + on.Count + " of " + mask.transformCount + " paths (from " + top.Substring(top.LastIndexOf('/') + 1) + ", with " +
                      string.Join(", ", on.Where(p => p.EndsWith("/HandLetter") || p.EndsWith("/HandStamp")).Select(p => p.Substring(p.LastIndexOf('/') + 1))) + ")");
        }
        AssetDatabase.SaveAssets();
        return "masks: " + string.Join("; ", lines);
    }

    public static string CheckAnim01()
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(A01PrefabPath);
        var game = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (pf == null || game == null) throw new FileNotFoundException(A01PrefabPath + " or " + PrefabPath + " (run RunAnim01)");
        var stage = EditorSceneManager.NewPreviewScene();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, stage);        // the root at the origin: world = root space
        var gi = (GameObject)PrefabUtility.InstantiatePrefab(game, stage);        // the game's arms: its letter between frames
        var baked = new Mesh();
        var lines = new List<string>();
        try
        {
            var hand = FindDeep(inst.transform, "mixamorig:RightHand");
            var handL = FindDeep(inst.transform, "mixamorig:LeftHand");
            var stamp = FindDeep(inst.transform, "HandStamp");
            var letter = FindDeep(inst.transform, "HandLetter");
            var gLetter = gi.transform.Find("HandLetter");
            var gStamp = FindDeep(gi.transform, "HandStamp");
            var body = BodyOf(inst);
            var all = letter.Cast<Transform>().Concat(stamp.Cast<Transform>()).ToArray();
            var shapes = all.Where(t => t.name.StartsWith("StandIn_")).ToArray();
            // the team's props (user 15:29): every part against the same part of the game's arms on the same frame
            var parts = all.Where(t => !t.name.StartsWith("StandIn_")).ToArray();
            var gParts = parts.Select(t => (t.parent == letter ? gLetter : gStamp).Find(t.name)).ToArray();
            if (gParts.Any(t => t == null)) throw new InvalidDataException(A01PrefabPath + ": a prop that " + PrefabPath + " does not have");
            foreach (var c in A01Clips)
            {
                var pr = ReadProps(c);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(A01Anim(c));
                var gclip = A01Only.Contains(c) ? null : AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(c));   // PickStamp: no game clip
                float sp = 0f, sa = 0f, lp = 0f, la = 0f, wp = 0f, wl = 0f, mid = 0f, pp = 0f, pa = 0f, ps = 0f;
                int off = 0, midAt = 0;
                var deep = new float[shapes.Length];
                var deepAt = new int[shapes.Length];
                for (int f = 0; f < pr.stamp.Length; f++)
                {
                    clip.SampleAnimation(inst, f / (float)pr.fps);
                    if (!stamp.gameObject.activeSelf) off++;
                    var S = Conv(pr.stamp[f]);
                    var L = Conv(pr.letter[f]);
                    sp = Mathf.Max(sp, Vector3.Distance(stamp.position, S.GetColumn(3)));
                    sa = Mathf.Max(sa, Quaternion.Angle(stamp.rotation, Rot(S)));
                    lp = Mathf.Max(lp, Vector3.Distance(letter.position, L.GetColumn(3)));
                    la = Mathf.Max(la, Quaternion.Angle(letter.rotation, Rot(L)));
                    if (pr.wristR != null) wp = Mathf.Max(wp, Vector3.Distance(hand.position, KM.MultiplyPoint3x4(pr.wristR[f])));
                    if (pr.wristL != null) wl = Mathf.Max(wl, Vector3.Distance(handL.position, KM.MultiplyPoint3x4(pr.wristL[f])));
                    if (shapes.Length > 0) Inside(body, baked, shapes, deep, deepAt, f);
                    if (parts.Length > 0 && gclip != null)
                    {
                        gclip.SampleAnimation(gi, f / (float)pr.fps);
                        for (int k = 0; k < parts.Length; k++)
                        {
                            pp = Mathf.Max(pp, Vector3.Distance(parts[k].position, gParts[k].position));
                            pa = Mathf.Max(pa, Quaternion.Angle(parts[k].rotation, gParts[k].rotation));
                            ps = Mathf.Max(ps, Vector3.Distance(parts[k].lossyScale, gParts[k].lossyScale));
                        }
                    }
                    if (f < pr.stamp.Length - 1 && gclip != null)
                    {   // half a frame on: the letter against the game's, which hangs from the root
                        float t = (f + 0.5f) / pr.fps;
                        clip.SampleAnimation(inst, t);
                        gclip.SampleAnimation(gi, t);
                        float d = Vector3.Distance(letter.position, gLetter.position);
                        if (d > mid) { mid = d; midAt = f; }
                    }
                }
                lines.Add(c + " (" + pr.stamp.Length + " frames): stamp " + Num(sp * 1000f, "F2") + " mm " + Num(sa, "F2") + " deg, letter " + Num(lp * 1000f, "F2") + " mm " +
                          Num(la, "F2") + " deg, " + (gclip != null ? "half a frame on against the game's letter " + Num(mid * 1000f, "F2") + " mm (f" + midAt + ".5), " : "") +
                          "right wrist " + Num(wp * 1000f, "F2") + " mm, left wrist " + Num(wl * 1000f, "F2") + " mm, stamp off frames " + off +
                          (parts.Length > 0 && gclip != null ? ", the " + parts.Length + " props against the game arms' " + Num(pp * 1000f, "F3") + " mm " + Num(pa, "F3") + " deg scale " +
                                                               Num(ps, "F5") : "") +
                          (shapes.Length > 0 ? ", arms inside the stand-ins " + string.Join(", ", shapes.Select((s, i) => s.name.Replace("StandIn_", "") + " " +
                                               Num(deep[i] * 1000f, "F1") + " mm" + (deep[i] > 0f ? " f" + deepAt[i] : ""))) : ""));
            }
            foreach (var t in stamp.Cast<Transform>().Where(IsLabel)) lines.Add("label " + LabelState(t) + " (the game arms': " + LabelState(gStamp.Find(t.name)) + ")");
            lines.Add(MaskTest(inst, "Left"));
            lines.Add(MaskTest(inst, "Right"));
            lines.Add(OutOfStep(inst));
            lines.Add(InTheRoom(inst));
            lines.Add(CheckPick(inst));
            lines.Add(CheckSip());
        }
        finally { Object.DestroyImmediate(baked); Object.DestroyImmediate(inst); Object.DestroyImmediate(gi); EditorSceneManager.ClosePreviewScene(stage); }
        return "check Anim01 (largest gap to the Blender poses): " + string.Join("; ", lines);
    }

    // Anim01 shot 02, the coffee sip (11-14, board H->V-15, ImPossible-Characters/docs/sync/anim01_sip_handoff.md): where
    // Anim01's cup (the V01 chat's PR_Cup_Bodhi) stands while A_Bodhi_FP_Anim01_Sip plays from Anim01's SipStartS.
    // t: seconds from the clip's frame 0 (Anim01 time - SipStartS), clamped to the clip, linear between the props JSON's
    // frames (cup02.unity: the base's centre in Anim01's Unity metres like CUP0 / CUP1, the yaw for
    // Quaternion.Euler(0, yaw, 0)). Frame 0 is CUP0 at yaw 0, the last frame CUP1 at CUP_YAW1 (-70). The list keeps the
    // yaw only: in the hand the cup tilts up to 0.2 deg (CheckSip).
    public const float SipStartS = 3f;
    public static float SipLength() { SipLoad(); return (sipBase.Length - 1) / (float)sipFps; }
    public static Vector3 SipCupPos(float t) { float u; int i = SipAt(t, out u); return Vector3.Lerp(sipBase[i], sipBase[Mathf.Min(i + 1, sipBase.Length - 1)], u); }
    public static float SipCupYaw(float t) { float u; int i = SipAt(t, out u); return Mathf.LerpAngle(sipYaw[i], sipYaw[Mathf.Min(i + 1, sipYaw.Length - 1)], u); }
    static Vector3[] sipBase;
    static float[] sipYaw;
    static int sipFps;
    static DateTime sipStamp;

    static int SipAt(float t, out float u)
    {
        SipLoad();
        float x = Mathf.Clamp(t * sipFps, 0f, sipBase.Length - 1);
        int i = Mathf.Min(Mathf.FloorToInt(x), sipBase.Length - 1);
        u = x - i;
        return i;
    }

    static void SipLoad()
    {
        string disk = Disk(PropsJson("Anim01_Sip"));
        var stamp = File.GetLastWriteTimeUtc(disk);
        if (sipBase != null && stamp == sipStamp) return;
        var j = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(disk));
        var rows = (List<object>)((Dictionary<string, object>)j["cup02"])["unity"];
        var b = new Vector3[rows.Count];
        var y = new float[rows.Count];
        for (int k = 0; k < rows.Count; k++)
        {
            var r = (Dictionary<string, object>)rows[k];
            if (Convert.ToInt32(r["f"], CultureInfo.InvariantCulture) != k) throw new InvalidDataException(disk + ": cup02.unity row " + k + " is not frame " + k);
            var bl = (List<object>)r["base"];
            b[k] = new Vector3(F(bl[0]), F(bl[1]), F(bl[2]));
            y[k] = F(r["yaw"]);
        }
        sipFps = Convert.ToInt32(j["fps"], CultureInfo.InvariantCulture);
        sipBase = b;
        sipYaw = y;
        sipStamp = stamp;
    }

    // SipCupPos / SipCupYaw against the props JSON's cup matrices (cup space -> armature space, Blender) on every frame:
    // the base in Anim01's space (the arms' root at the props' origin_unity, turned prefab_yaw_deg) and the cup's turn
    // from frame 0 (so the mesh's own axes drop out; what is left is the tilt the list leaves out)
    static string CheckSip()
    {
        const string c = "Anim01_Sip";
        if (!File.Exists(Disk(PropsJson(c)))) return "sip cup: no " + PropsJson(c);
        var pr = ReadProps(c);
        var j = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(Disk(PropsJson(c))));
        var mats = ((List<object>)((Dictionary<string, object>)j["cup02"])["matrices"]).Select(Mat).ToArray();
        var root = Matrix4x4.TRS(pr.origin, Quaternion.Euler(0f, pr.yaw, 0f), Vector3.one);
        Quaternion q0 = Quaternion.identity, y0 = Quaternion.identity;
        float dp = 0f, da = 0f;
        int atP = 0, atA = 0;
        for (int f = 0; f < mats.Length; f++)
        {
            var m = root * Conv(mats[f]);
            float t = f / (float)pr.fps;
            var q = Rot(m);
            var y = Quaternion.Euler(0f, SipCupYaw(t), 0f);
            if (f == 0) { q0 = q; y0 = y; }
            float d = Vector3.Distance(m.GetColumn(3), SipCupPos(t));
            float a = Quaternion.Angle(q * Quaternion.Inverse(q0), y * Quaternion.Inverse(y0));
            if (d > dp) { dp = d; atP = f; }
            if (a > da) { da = a; atA = f; }
        }
        return "sip cup (" + mats.Length + " frames, " + Num(SipLength(), "F3") + " s from " + Num(SipStartS, "F1") + " s; SipCupPos / SipCupYaw against the props' matrices): base " +
               Num(dp * 1000f, "F2") + " mm (f" + atP + "), turn " + Num(da, "F2") + " deg (f" + atA + ", the yaw-only list leaves out the tilt), start " +
               Vec(SipCupPos(0f), "F4") + " yaw " + Num(SipCupYaw(0f), "F1") + ", end " + Vec(SipCupPos(SipLength()), "F4") + " yaw " + Num(SipCupYaw(SipLength()), "F1");
    }

    // the skinned arms inside the stand-ins: the deepest vertex (metres) of the baked body in each shape (the shape as its
    // mesh is: a box, or a cylinder round in x and z), kept with its frame
    static void Inside(SkinnedMeshRenderer body, Mesh baked, Transform[] shapes, float[] deep, int[] at, int f)
    {
        body.BakeMesh(baked);
        var toWorld = body.transform.localToWorldMatrix;
        var v = baked.vertices.Select(p => toWorld.MultiplyPoint3x4(p)).ToArray();
        for (int s = 0; s < shapes.Length; s++)
        {
            var t = shapes[s];
            var unit = t.GetComponent<MeshFilter>().sharedMesh;
            var b = unit.bounds;
            var toLocal = t.worldToLocalMatrix;
            var sc = t.lossyScale;
            bool box = unit.name == "Cube";
            foreach (var p in v)
            {
                var q = toLocal.MultiplyPoint3x4(p) - b.center;
                float d = box ? Mathf.Min((b.extents.x - Mathf.Abs(q.x)) * sc.x, Mathf.Min((b.extents.y - Mathf.Abs(q.y)) * sc.y, (b.extents.z - Mathf.Abs(q.z)) * sc.z))
                              : Mathf.Min((b.extents.x - new Vector2(q.x, q.z).magnitude) * sc.x, (b.extents.y - Mathf.Abs(q.y)) * sc.y);
                if (d > deep[s]) { deep[s] = d; at[s] = f; }
            }
        }
    }

    // a mask on a layer mixer, as a Timeline override track uses it: layer 0 plays Work_A frame 13 (the stamp down) on
    // everything, layer 1 Work_B frame 40 (the letter in the left hand) through the mask. The masked side's hand and prop
    // must take layer 1's local values, the other hand and prop and the spine layer 0's.
    static string MaskTest(GameObject inst, string side)
    {
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath(side));
        var a = AssetDatabase.LoadAssetAtPath<AnimationClip>(A01Anim("Work_A"));
        var b = AssetDatabase.LoadAssetAtPath<AnimationClip>(A01Anim("Work_B"));
        float ta = 13f / 30f, tb = 40f / 30f;
        var names = new[] { "mixamorig:LeftHand", "HandLetter", "mixamorig:RightHand", "HandStamp", "mixamorig:Spine2" };
        var probes = names.Select(n => FindDeep(inst.transform, n)).ToArray();
        var fromB = names.Select(n => side == "Left" ? n.Contains("Left") || n == "HandLetter" : n.Contains("Right") || n == "HandStamp").ToArray();
        Func<Vector3[]> pos = () => probes.Select(p => p.localPosition).ToArray();
        Func<Quaternion[]> rot = () => probes.Select(p => p.localRotation).ToArray();
        a.SampleAnimation(inst, ta);
        Vector3[] pa = pos(); Quaternion[] ra = rot();
        b.SampleAnimation(inst, tb);
        Vector3[] pb = pos(); Quaternion[] rb = rot();
        a.SampleAnimation(inst, 70f / 30f);                                      // a third pose: nothing is left over from the samples
        var graph = PlayableGraph.Create("Anim01 mask check");
        try
        {
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "arms", inst.GetComponent<Animator>());
            var mixer = UnityEngine.Animations.AnimationLayerMixerPlayable.Create(graph, 2);
            var ca = UnityEngine.Animations.AnimationClipPlayable.Create(graph, a);
            var cb = UnityEngine.Animations.AnimationClipPlayable.Create(graph, b);
            ca.SetTime(ta); cb.SetTime(tb);
            graph.Connect(ca, 0, mixer, 0); graph.Connect(cb, 0, mixer, 1);
            mixer.SetInputWeight(0, 1f); mixer.SetInputWeight(1, 1f);
            mixer.SetLayerMaskFromAvatarMask(1, mask);
            output.SetSourcePlayable(mixer);
            graph.Evaluate(0f);
            Vector3[] pg = pos(); Quaternion[] rg = rot();
            int right = 0, telling = 0;
            float missP = 0f, missR = 0f;
            for (int i = 0; i < probes.Length; i++)
            {
                Vector3 wantP = fromB[i] ? pb[i] : pa[i], otherP = fromB[i] ? pa[i] : pb[i];
                Quaternion wantR = fromB[i] ? rb[i] : ra[i], otherR = fromB[i] ? ra[i] : rb[i];
                float dp = Vector3.Distance(pg[i], wantP), dr = Quaternion.Angle(rg[i], wantR);
                if (Vector3.Distance(wantP, otherP) > 1e-4f || Quaternion.Angle(wantR, otherR) > 0.05f) telling++;
                if (dp < 1e-4f && dr < 0.05f) right++;
                missP = Mathf.Max(missP, dp); missR = Mathf.Max(missR, dr);
            }
            return "mask " + Path.GetFileName(MaskPath(side)) + " on a layer mixer (layer 0 Work_A f13 on all, layer 1 Work_B f40 through the mask): " + right + " of " +
                   probes.Length + " probes from the right layer (" + string.Join(", ", names.Select((n, i) => n.Replace("mixamorig:", "") + " layer " + (fromB[i] ? 1 : 0))) +
                   "; " + telling + " of them differ between the layers), largest miss " + Num(missP * 1000f, "F3") + " mm " + Num(missR, "F3") + " deg";
        }
        finally { graph.Destroy(); }
    }

    // the arms hang from the spine, which sways and turns in the loops; an arm on an override track plays other frames
    // than the spine it hangs from (the base track's), so its prop lands away from Blender's place. Worst pair of frames
    // over both loops, then within one loop with the arm k frames off its spine: the stamp's foot (the right arm on the
    // override; also at the strike), the letter on the pile and in the basket (the left arm on the override)
    static string OutOfStep(GameObject inst)
    {
        var spine = FindDeep(inst.transform, "mixamorig:Spine2");
        var letter = FindDeep(inst.transform, "HandLetter");
        var stamp = FindDeep(inst.transform, "HandStamp");
        var S = new List<Matrix4x4>();
        var L = new List<Vector3>();
        var T = new List<Vector3>();
        var st = new List<string>();
        var loop = new List<int>();
        var strikes = new HashSet<int>();
        foreach (var c in new[] { "Work_A", "Work_B" })
        {
            var pr = ReadProps(c);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(A01Anim(c));
            int strike = 0;
            for (int f = 0; f < pr.stamp.Length; f++) if (pr.stamp[f].m23 < pr.stamp[strike].m23) strike = f;
            for (int f = 0; f < pr.stamp.Length; f++)
            {
                clip.SampleAnimation(inst, f / (float)pr.fps);
                if (f == strike) strikes.Add(S.Count);
                S.Add(spine.localToWorldMatrix); L.Add(letter.position); T.Add(stamp.position); st.Add(pr.state[f]); loop.Add(c == "Work_A" ? 0 : 1);
            }
        }
        var inv = S.Select(m => m.inverse).ToArray();
        Func<int, int, Vector3, float> moved = (i, j, p) => Vector3.Distance(S[i].MultiplyPoint3x4(inv[j].MultiplyPoint3x4(p)), p);
        float pile = 0f, basket = 0f, foot = 0f, turn = 0f;
        for (int j = 0; j < S.Count; j++)
            for (int i = 0; i < S.Count; i++)
            {
                float dl = moved(i, j, L[j]);
                if (st[j] == "pile") pile = Mathf.Max(pile, dl);
                else if (st[j] == "basket") basket = Mathf.Max(basket, dl);
                foot = Mathf.Max(foot, moved(i, j, T[j]));
                turn = Mathf.Max(turn, Quaternion.Angle(S[i].rotation, S[j].rotation));
            }
        var steps = new List<string>();
        foreach (int k in new[] { 1, 2, 3, 5, 10 })
        {
            float kf = 0f, ks = 0f, kp = 0f, kb = 0f;
            for (int j = 0; j < S.Count; j++)
                for (int i = Math.Max(0, j - k); i <= Math.Min(S.Count - 1, j + k); i++)
                {
                    if (loop[i] != loop[j]) continue;
                    float dt = moved(i, j, T[j]), dl = moved(i, j, L[j]);
                    kf = Mathf.Max(kf, dt);
                    if (strikes.Contains(j)) ks = Mathf.Max(ks, dt);
                    if (st[j] == "pile") kp = Mathf.Max(kp, dl);
                    else if (st[j] == "basket") kb = Mathf.Max(kb, dl);
                }
            steps.Add(k + " frames off: stamp foot " + Num(kf * 1000f, "F1") + " (at the strike " + Num(ks * 1000f, "F1") + "), letter on the pile " + Num(kp * 1000f, "F1") +
                      ", in the basket " + Num(kb * 1000f, "F1") + " mm");
        }
        return "out of step (an arm on other frames than the spine it hangs from): worst pair over both loops: the spine turns up to " + Num(turn, "F2") +
               " deg, the stamp's foot moves up to " + Num(foot * 1000f, "F1") + " mm, the letter on the pile " + Num(pile * 1000f, "F1") + " mm, in the basket " +
               Num(basket * 1000f, "F1") + " mm; within one loop: " + string.Join("; ", steps);
    }

    // where the props are in the room with the root on the props JSON's origin_unity, yaw 180 (the V01 chat's CharacterTest
    // room has the game's coordinates): the letter on the pile (centre, the stand-in's bottom and top), the stamp at the
    // strike (its foot, and the stand-ins' lowest point against the letter's top), where the letter lands in each basket
    static string InTheRoom(GameObject inst)
    {
        var letterBox = FindDeep(inst.transform, "HandLetter").Cast<Transform>().First(IsShape);
        var stampParts = FindDeep(inst.transform, "HandStamp").Cast<Transform>().Where(IsShape).ToArray();
        Func<Transform[], float[]> lowHigh = ts =>                                   // lowest and highest corner of the shapes' boxes
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var t in ts)
            {
                var b = t.GetComponent<MeshFilter>().sharedMesh.bounds;
                for (int k = 0; k < 8; k++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    float y = t.TransformPoint(corner).y;
                    lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                }
            }
            return new[] { lo, hi };
        };
        var parts = new List<string>();
        foreach (var c in new[] { "Work_A", "Work_B" })
        {
            var pr = ReadProps(c);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(A01Anim(c));
            var root = Matrix4x4.TRS(pr.origin, Quaternion.Euler(0f, pr.yaw, 0f), Vector3.one);
            Func<Matrix4x4, Vector3> at = m => root.MultiplyPoint3x4(Conv(m).GetColumn(3));
            int strike = 0;
            for (int i = 0; i < pr.stamp.Length; i++) if (pr.stamp[i].m23 < pr.stamp[strike].m23) strike = i;
            clip.SampleAnimation(inst, strike / (float)pr.fps);
            float letterTop = lowHigh(new[] { letterBox })[1], stampLow = lowHigh(stampParts)[0];
            if (c == "Work_A")
            {
                clip.SampleAnimation(inst, 0f);
                var lh = lowHigh(new[] { letterBox });
                parts.Add("root " + Vec(pr.origin, "F4") + " yaw " + Num(pr.yaw, "F0") + "; the letter on the pile: centre " + Vec(at(pr.letter[0]), "F4") + ", its box y " +
                          Num(pr.origin.y + lh[0], "F4") + " to " + Num(pr.origin.y + lh[1], "F4"));
            }
            parts.Add(c + ": strike f" + strike + ", stamp foot " + Vec(at(pr.stamp[strike]), "F4") + ", the stamp's lowest point " + Num((stampLow - letterTop) * 1000f, "F1") +
                      " mm above the letter's top; the letter picked up f" + Array.IndexOf(pr.state, "hand") + ", lands f" + pr.land + " " + Vec(at(pr.letter[pr.land]), "F4"));
        }
        return "in the room: " + string.Join("; ", parts);
    }

    // PickStamp (11-14): DeskStamp against Blender's home and, with PostOffice_animate3 (or 2) open, against the team's own
    // Return stamp in the scene (the root on origin_unity, yaw 180); the hand-over (DeskStamp's parts in the last frame
    // at home against HandStamp's in the first frame in the hand); DeskStamp's frames on in every Anim01 clip; the last
    // frame against Work_A's frame 0 (every bone, both wrists, the stamp)
    static string CheckPick(GameObject inst)
    {
        const string c = "PickStamp";
        var pr = ReadProps(c);
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(A01Anim(c));
        var workA = AssetDatabase.LoadAssetAtPath<AnimationClip>(A01Anim("Work_A"));
        var desk = inst.transform.Find(DeskStampName);
        var stamp = FindDeep(inst.transform, "HandStamp");
        if (clip == null || workA == null || desk == null) return "pick: missing " + (clip == null ? A01Anim(c) : workA == null ? A01Anim("Work_A") : DeskStampName);
        var dParts = desk.Cast<Transform>().ToArray();
        var sParts = dParts.Select(t => stamp.Find(t.name)).ToArray();
        if (sParts.Any(t => t == null)) return "pick: " + DeskStampName + " has a part HandStamp does not";
        var lines = new List<string>();
        int swap = Array.IndexOf(pr.stampHome, false);
        // DeskStamp on/off per clip, from the clips themselves
        var onFrames = new List<string>();
        foreach (var a in A01Clips)
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimationClip>(A01Anim(a));
            var ap = ReadProps(a);
            int on = 0, both = 0, none = 0;
            for (int f = 0; f < ap.stamp.Length; f++)
            {
                ac.SampleAnimation(inst, f / (float)ap.fps);
                bool d = desk.gameObject.activeSelf, h = stamp.gameObject.activeSelf;
                if (d) on++;
                if (d && h) both++;
                if (!d && !h) none++;
            }
            onFrames.Add(a + " " + on + "/" + ap.stamp.Length + (both > 0 ? " (both shown " + both + ")" : "") + (none > 0 ? " (neither " + none + ")" : ""));
        }
        lines.Add(DeskStampName + " on: " + string.Join(", ", onFrames));
        // against Blender's home, and the hand-over
        clip.SampleAnimation(inst, 0f);
        var home = Conv(pr.stamp[0]);
        lines.Add("at home against Blender " + Num(Vector3.Distance(desk.position, home.GetColumn(3)) * 1000f, "F3") + " mm " + Num(Quaternion.Angle(desk.rotation, Rot(home)), "F3") + " deg");
        clip.SampleAnimation(inst, (swap - 1) / (float)pr.fps);
        var before = dParts.Select(t => t.localToWorldMatrix).ToArray();
        clip.SampleAnimation(inst, swap / (float)pr.fps);
        float hp = 0f, ha = 0f;
        for (int k = 0; k < dParts.Length; k++)
        {
            hp = Mathf.Max(hp, Vector3.Distance(before[k].GetColumn(3), sParts[k].position));
            ha = Mathf.Max(ha, Quaternion.Angle(Rot(before[k]), sParts[k].rotation));
        }
        lines.Add("hand-over f" + (swap - 1) + " (" + DeskStampName + ") -> f" + swap + " (HandStamp): the parts move " + Num(hp * 1000f, "F3") + " mm " + Num(ha, "F3") + " deg");
        // the last frame against Work_A frame 0
        var bones = inst.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("mixamorig:")).ToArray();
        var hL = FindDeep(inst.transform, "mixamorig:LeftHand");
        var hR = FindDeep(inst.transform, "mixamorig:RightHand");
        clip.SampleAnimation(inst, (pr.stamp.Length - 1) / (float)pr.fps);
        var endRot = bones.Select(b => b.localRotation).ToArray();
        Vector3 eL = hL.position, eR = hR.position, eS = stamp.position;
        var eSR = stamp.rotation;
        workA.SampleAnimation(inst, 0f);
        float br = 0f;
        for (int k = 0; k < bones.Length; k++) br = Mathf.Max(br, Quaternion.Angle(endRot[k], bones[k].localRotation));
        lines.Add("last frame f" + (pr.stamp.Length - 1) + " against Work_A f0: bones up to " + Num(br, "F3") + " deg, wrists L " + Num(Vector3.Distance(eL, hL.position) * 1000f, "F3") +
                  " R " + Num(Vector3.Distance(eR, hR.position) * 1000f, "F3") + " mm, stamp " + Num(Vector3.Distance(eS, stamp.position) * 1000f, "F3") + " mm " +
                  Num(Quaternion.Angle(eSR, stamp.rotation), "F3") + " deg");
        // against the team's stamp in the open scene
        clip.SampleAnimation(inst, 0f);
        var root = Matrix4x4.TRS(pr.origin, Quaternion.Euler(0f, pr.yaw, 0f), Vector3.one);
        string labelName = StampLabel.Substring(StampLabel.LastIndexOf('/') + 1);
        var team = new List<string>();
        float tp = 0f, ta = 0f, ts = 0f;
        foreach (var t in dParts)
        {
            var src = StampParts.Contains(t.name) ? FindInScenes(StampRoot + t.name) : t.name == labelName ? FindInScenes(StampLabel) : null;
            if (src == null) { team.Add(t.name + " not found"); continue; }
            var w = root * t.localToWorldMatrix;
            tp = Mathf.Max(tp, Vector3.Distance(w.GetColumn(3), src.position));
            ta = Mathf.Max(ta, Quaternion.Angle(Rot(w), src.rotation));
            ts = Mathf.Max(ts, Vector3.Distance(new Vector3(w.GetColumn(0).magnitude, w.GetColumn(1).magnitude, w.GetColumn(2).magnitude), src.lossyScale));
        }
        lines.Add("against the team's Return stamp in " + SceneManager.GetActiveScene().name + " (" + dParts.Length + " parts" + (team.Count > 0 ? "; " + string.Join(", ", team) : "") +
                  "): up to " + Num(tp * 1000f, "F3") + " mm " + Num(ta, "F3") + " deg scale " + Num(ts, "F5"));
        return "pick: " + string.Join("; ", lines);
    }

    // the arms (model, outline, materials, textures as in PackV01), the Anim01 prefab, controller, masks, clips with their
    // props JSON, and the stand-ins' materials
    public static string PackAnim01()
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(A01PrefabPath);
        var holder = pf != null ? FindDeep(pf.transform, "HandStamp") : null;
        if (holder != null && !holder.Cast<Transform>().Any(t => t.name.StartsWith("StandIn_")))
            throw new InvalidOperationException(A01PrefabPath + " holds the team's props (user 11-13 15:29); the package carries the stand-ins only: " +
                                                "PrefabAnim01(false), PackAnim01(), then PrefabAnim01() again");
        var paths = new List<string> { ModelPath, OutlinePath, Dir + "/Materials/M_Bodhi_Outline.mat", A01PrefabPath, A01ControllerPath, MaskPath("Left"), MaskPath("Right") };
        paths.AddRange(Parts.Select(p => Dir + "/Materials/M_Bodhi_" + p + ".mat"));
        paths.AddRange(Parts.Select(p => Dir + "/Textures/T_Bodhi_" + p + ".png"));
        paths.AddRange(StandInMats.Select(m => CupDir + "/" + m[1] + ".mat"));
        foreach (var c in A01Clips) { paths.Add(A01Anim(c)); paths.Add(PropsJson(c)); }
        return Pack(paths, A01PackFile);
    }

    // V02 -----------------------------------------------------------------------------------------------------------
    // V02, the V01 chat's cutscene in PostOffice_animate3 (Emilia leaves an envelope with no address on Bodhi's desk and
    // takes it back; board V->H-07, direction ImPossible-Characters/docs/shots/v02_bodhi_hands.md, docs/24 §6 "V02",
    // 2026-11-14): Bodhi's resting hands, no team code and no controller (the V02 Timeline plays the clips); the team's
    // letter and Return stamp meshes copied from PF_Bodhi_FPArms, as PF_Bodhi_FPArms_Anim01 has them.
    //  - PF_Bodhi_FPArms_V02: the arms at 1.4 x on the props' origin (yaw 180, scale 1), for 07 (the desk from straight
    //    above) and every other V02 shot where the desk shows. A_Bodhi_FP_V02_Rest is the game's Rest (a loop),
    //    A_Bodhi_FP_V02_Twitch (0.6 s) the right fingers lifting off the stamp's knob once and coming down on it again;
    //    the twitch's first and last frame are Rest's frame 0, so the Timeline plays Rest, the twitch (from 30.0 s), Rest
    //    again from its frame 0. The letter hangs from the left shoulder (HandLetter, on the pile throughout), the stamp
    //    from the right hand (HandStamp), as in Anim01.
    //    A_Bodhi_FP_V02_Flinch (2.0 s, board V->H-08, 11-14 afternoon) is shot 01 through Bodhi's eyes: its frame 0 is
    //    Work_A's frame 0 (the work pose: the Return stamp in the right hand, the left hand on the top letter), a breath,
    //    then the stamp lifts 2.2 cm when the door opens (0.87-1.0 s) and eases to 1.4 cm; the left hand stays. The
    //    Timeline holds its last frame to the cut into 02 (the hands leave CM_01's picture at 1.37 s).
    //  - PF_Bodhi_FPArms_V02_Insert: 03 and 09 (the envelope insert, one camera; user 11-14 03:46 "추천안으로 확정"), a copy
    //    at 1.15 x placed for that camera (the props JSON's frame: root_unity, yaw 180, uniform scale root_scale) with
    //    both hands resting on the pile's top letter, A_Bodhi_FP_V02_InsertRest (a loop). The Return stamp stands where
    //    Stop set it down (DeskStamp) and the top letter lies where Rest has it (DeskLetter): still children of the root
    //    whose matrices carry 1 / root_scale, so both keep their size and place in the room. While it shows,
    //    PF_Bodhi_FPArms_V02 is off (its hands would come into that camera).
    // The team's own Letter 1 and Return stamp (BodhiFPArms.hideWhileShown) stay hidden all through V02: the V02 Timeline
    // does that, as these prefabs carry no team code. The props cast no shadows, as the game arms' own.
    //   RunV02()    copy-in, import, clips, prefabs, check. Needs Run()'s model, materials, outline, Rest clip and
    //               PF_Bodhi_FPArms (the props are copied from it); no open scene.
    //   CheckV02()  every frame against Blender: both wrists, the stamp, the letter; the twitch's ends against Rest's
    //               frame 0; in the room the insert's stamp and letter against the 1.4 x arms' at Rest's frame 0 (nothing
    //               may jump at the cuts into and out of 03 and 09)
    static readonly string[] V02Clips = { "V02_Twitch", "V02_InsertRest", "V02_Flinch" };                             // exported for V02 (fp_v02.py)
    static readonly string[][] V02DeskClips = { new[] { "Rest", "V02_Rest" }, new[] { "V02_Twitch", "V02_Twitch" }, new[] { "V02_Flinch", "V02_Flinch" } };   // source, clip; the first poses the prefab
    const string V02Insert = "V02_InsertRest";
    static readonly HashSet<string> V02Looping = new HashSet<string> { "V02_Rest", "V02_InsertRest" };
    const string V02PrefabPath = Dir + "/Prefabs/PF_Bodhi_FPArms_V02.prefab";
    const string V02InsertPrefabPath = Dir + "/Prefabs/PF_Bodhi_FPArms_V02_Insert.prefab";

    public static string RunV02()
    {
        var sb = new StringBuilder();
        sb.AppendLine(CopyInV02());
        sb.AppendLine(ImportV02());
        sb.AppendLine(BakeV02());
        sb.AppendLine(PrefabV02());
        sb.AppendLine(CheckV02());
        return sb.ToString();
    }

    public static string CopyInV02()
    {
        if (!Directory.Exists(Repo())) return "copy-in V02: skipped (no ImPossible-Characters beside this project)";
        var copied = new List<string>();
        int same = 0;
        foreach (var c in V02Clips)
            foreach (var to in new[] { ClipFbx(c), PropsJson(c) })
            {
                var data = File.ReadAllBytes(Need(Repo("Characters", "Bodhi", "export", "anim", Path.GetFileName(to))));
                string d = Disk(to);
                if (File.Exists(d) && File.ReadAllBytes(d).SequenceEqual(data)) { same++; continue; }
                File.WriteAllBytes(d, data);
                copied.Add(Path.GetFileName(to));
            }
        AssetDatabase.Refresh();
        // V02_Rest is baked from the game's Rest (Run's copy-in): it should be the repository's
        var rest = new[] { ClipFbx("Rest"), PropsJson("Rest") }.Select(p => File.Exists(Disk(p)) &&
                       File.ReadAllBytes(Disk(p)).SequenceEqual(File.ReadAllBytes(Need(Repo("Characters", "Bodhi", "export", "anim", Path.GetFileName(p)))))).ToArray();
        return "copy-in V02: " + (copied.Count > 0 ? string.Join(", ", copied) : "nothing new") + " (" + same + " unchanged); the game's Rest FBX " +
               (rest[0] ? "is" : "is NOT") + " the repository's, its props JSON " + (rest[1] ? "is" : "is NOT (run Run first)");
    }

    public static string ImportV02()
    {
        var emilia = AssetImporter.GetAtPath(EmiliaDir + "/Models/SK_Emilia.fbx") as ModelImporter;
        var avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
        if (emilia == null || avatar == null) throw new InvalidOperationException("run Run() first: SK_Emilia.fbx's settings and the arms' avatar are the templates");
        return "import V02: " + string.Join("; ", V02Clips.Select(c => ImportClip(c, emilia, avatar)));
    }

    public static string BakeV02()
    {
        var lines = new List<string>();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null) throw new FileNotFoundException(ModelPath + " (run Run first)");
        var modelRoot = model.transform;
        string handPath = AnimationUtility.CalculateTransformPath(FindDeep(modelRoot, "mixamorig:RightHand"), modelRoot);
        string letterPath = AnimationUtility.CalculateTransformPath(FindDeep(modelRoot, LetterBone), modelRoot) + "/HandLetter";
        var stage = EditorSceneManager.NewPreviewScene();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, stage);      // the shoulder in root space, frame by frame
        try
        {
            var shoulder = FindDeep(inst.transform, LetterBone);
            foreach (var dc in V02DeskClips)
            {
                var src = SourceClip(dc[0]);
                if (src == null) throw new FileNotFoundException(ClipFbx(dc[0]) + ": no clip A_Bodhi_FP_" + dc[0] + " (run Run and ImportV02 first)");
                var pr = ReadProps(dc[0]);
                var parent = new Matrix4x4[pr.letter.Length];
                for (int i = 0; i < parent.Length; i++)
                {
                    src.SampleAnimation(inst, i / (float)pr.fps);
                    parent[i] = inst.transform.worldToLocalMatrix * shoulder.localToWorldMatrix;
                }
                string path = ClipAnim(dc[1]);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                bool fresh = clip == null;
                if (fresh) clip = new AnimationClip { name = "A_Bodhi_FP_" + dc[1] }; else clip.ClearCurves();
                clip.frameRate = pr.fps;
                int bones;
                int rootCurves = CopyBoneCurves(clip, src, modelRoot, dc[0], out bones);
                AddLetter(clip, pr, letterPath, parent);
                int home = AddStampShown(clip, pr, handPath);
                V02Finish(clip, src, dc[1], fresh);
                lines.Add(dc[1] + " " + Num(clip.length, "F3") + " s (A_Bodhi_FP_" + dc[0] + ", " + pr.letter.Length + " frames" + (V02Looping.Contains(dc[1]) ? ", loop" : "") +
                          ", the letter " + string.Join("/", pr.state.Distinct().ToArray()) + ", the stamp in the hand " + (pr.stamp.Length - home) + " frames), bone curves " + bones +
                          " (root curves dropped " + rootCurves + ")");
            }
        }
        finally { Object.DestroyImmediate(inst); EditorSceneManager.ClosePreviewScene(stage); }
        {
            var src = SourceClip(V02Insert);
            if (src == null) throw new FileNotFoundException(ClipFbx(V02Insert) + ": no clip A_Bodhi_FP_" + V02Insert + " (run ImportV02)");
            var pr = ReadProps(V02Insert);
            if (!pr.hasFrame) throw new InvalidDataException(PropsJson(V02Insert) + ": no frame (the 1.15 x copy's root)");
            string path = ClipAnim(V02Insert);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool fresh = clip == null;
            if (fresh) clip = new AnimationClip { name = "A_Bodhi_FP_" + V02Insert }; else clip.ClearCurves();
            clip.frameRate = pr.fps;
            int bones;
            int rootCurves = CopyBoneCurves(clip, src, modelRoot, V02Insert, out bones);
            V02Finish(clip, src, V02Insert, fresh);
            lines.Add(V02Insert + " " + Num(clip.length, "F3") + " s (" + pr.stamp.Length + " frames, loop; DeskStamp and DeskLetter stand still in the prefab, not keyed), bone curves " +
                      bones + " (root curves dropped " + rootCurves + ")");
        }
        AssetDatabase.SaveAssets();
        return "clips V02 (letter under " + LetterBone + ", no events): " + string.Join("; ", lines);
    }

    static void V02Finish(AnimationClip clip, AnimationClip src, string c, bool fresh)
    {
        clip.EnsureQuaternionContinuity();
        var settings = AnimationUtility.GetAnimationClipSettings(src);
        settings.loopTime = V02Looping.Contains(c);
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
        if (fresh) AssetDatabase.CreateAsset(clip, ClipAnim(c)); else EditorUtility.SetDirty(clip);
    }

    public static string PrefabV02()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var game = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);               // the game's arms: their props
        var outlineMesh = AssetDatabase.LoadAssetAtPath<Mesh>(OutlinePath);
        var outlineMat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Materials/M_Bodhi_Outline.mat");
        var rest = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(V02DeskClips[0][1]));
        var ins = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(V02Insert));
        if (!model || !game || !outlineMesh || !outlineMat || !rest || !ins)
            throw new InvalidOperationException("run Run() and BakeV02 before PrefabV02 (model, PF_Bodhi_FPArms, outline, clips)");
        var prR = ReadProps(V02DeskClips[0][0]);
        var prI = ReadProps(V02Insert);
        var lines = new List<string>();
        var stage = EditorSceneManager.NewPreviewScene();
        var gi = (GameObject)PrefabUtility.InstantiatePrefab(game, stage);               // the team props are copied from a copy of the game's arms
        var a = (GameObject)PrefabUtility.InstantiatePrefab(model, stage);
        var b = (GameObject)PrefabUtility.InstantiatePrefab(model, stage);
        try
        {
            var srcLetter = gi.transform.Find("HandLetter");
            var srcStamp = FindDeep(gi.transform, "HandStamp");
            if (srcLetter == null || srcStamp == null) throw new InvalidDataException(PrefabPath + ": no HandLetter or HandStamp");
            // the 1.4 x arms: the letter under the left shoulder, the stamp on the right hand (as Anim01)
            a.name = "PF_Bodhi_FPArms_V02";
            var smrA = V02Arms(a, outlineMesh, outlineMat);
            var letter = new GameObject("HandLetter");
            letter.transform.SetParent(FindDeep(a.transform, LetterBone), false);
            lines.Add(CopyProps(srcLetter, letter.transform));
            var hand = FindDeep(a.transform, "mixamorig:RightHand");
            var stamp = new GameObject("HandStamp");
            stamp.transform.SetParent(hand, false);
            lines.Add(CopyProps(srcStamp, stamp.transform));
            rest.SampleAnimation(a, 0f);
            a.transform.localPosition = Vector3.zero; a.transform.localRotation = Quaternion.identity; a.transform.localScale = Vector3.one;
            float err = SetLocal(stamp.transform, hand.worldToLocalMatrix * Conv(prR.stamp[0]));
            bool ok;
            PrefabUtility.SaveAsPrefabAsset(a, V02PrefabPath, out ok);
            lines.Insert(0, (ok ? "saved " : "FAILED ") + V02PrefabPath + " (pose: " + rest.name + " frame 0, outline " + smrA.name + ", animator without a controller); the stamp on " +
                            hand.name + " at " + Vec(stamp.transform.localPosition * 1000f, "F1") + " mm, rot " + Vec(stamp.transform.localEulerAngles, "F1") + " (PF_Bodhi_FPArms " +
                            Vec(srcStamp.localPosition * 1000f, "F1") + " mm, " + Vec(srcStamp.localEulerAngles, "F1") + "), matrix error " + err.ToString("E1", CultureInfo.InvariantCulture));
            // the 1.15 x copy: the stamp and the top letter still under the root, in the copy's space (1 / root_scale)
            b.name = "PF_Bodhi_FPArms_V02_Insert";
            var smrB = V02Arms(b, outlineMesh, outlineMat);
            var ds = new GameObject("DeskStamp");
            ds.transform.SetParent(b.transform, false);
            lines.Add(CopyProps(srcStamp, ds.transform));
            var dl = new GameObject("DeskLetter");
            dl.transform.SetParent(b.transform, false);
            lines.Add(CopyProps(srcLetter, dl.transform));
            ins.SampleAnimation(b, 0f);
            b.transform.localPosition = Vector3.zero; b.transform.localRotation = Quaternion.identity; b.transform.localScale = Vector3.one;
            float es = SetLocal(ds.transform, Conv(prI.stamp[0]));
            float el = SetLocal(dl.transform, Conv(prI.letter[0]));
            PrefabUtility.SaveAsPrefabAsset(b, V02InsertPrefabPath, out ok);
            lines.Add((ok ? "saved " : "FAILED ") + V02InsertPrefabPath + " (pose: " + ins.name + " frame 0, outline " + smrB.name + ", animator without a controller; in the room: root " +
                      Vec(prI.root, "F4") + ", yaw " + Num(prI.rootYaw, "F0") + ", scale " + Num(prI.rootScale, "F5") + "); DeskStamp at " + Vec(ds.transform.localPosition, "F4") +
                      " size " + Num(ds.transform.localScale.x, "F5") + ", DeskLetter at " + Vec(dl.transform.localPosition, "F4") + " (matrix errors " +
                      es.ToString("E1", CultureInfo.InvariantCulture) + ", " + el.ToString("E1", CultureInfo.InvariantCulture) + ")");
        }
        finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(gi); EditorSceneManager.ClosePreviewScene(stage); }
        return "prefabs V02: " + string.Join("; ", lines);
    }

    // the arms' body, animator (no controller: the Timeline plays the clips) and outline, as the V01 prefabs
    static SkinnedMeshRenderer V02Arms(GameObject inst, Mesh outlineMesh, Material outlineMat)
    {
        var body = BodyOf(inst);
        body.shadowCastingMode = ShadowCastingMode.Off; body.receiveShadows = false; body.updateWhenOffscreen = true;
        var anim = inst.GetComponent<Animator>();
        if (anim == null) anim = inst.AddComponent<Animator>();
        anim.runtimeAnimatorController = null; anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; anim.updateMode = AnimatorUpdateMode.Normal;
        return AddOutline(body, outlineMesh, outlineMat);
    }

    public static string CheckV02()
    {
        var pfA = AssetDatabase.LoadAssetAtPath<GameObject>(V02PrefabPath);
        var pfB = AssetDatabase.LoadAssetAtPath<GameObject>(V02InsertPrefabPath);
        if (pfA == null || pfB == null) throw new FileNotFoundException(V02PrefabPath + " or " + V02InsertPrefabPath + " (run RunV02)");
        var restClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim("V02_Rest"));
        var twitch = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim("V02_Twitch"));
        var ins = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(V02Insert));
        if (!restClip || !twitch || !ins) throw new FileNotFoundException("the V02 clips (run BakeV02)");
        var stage = EditorSceneManager.NewPreviewScene();
        var a = (GameObject)PrefabUtility.InstantiatePrefab(pfA, stage);       // the roots at the origin: world = root space
        var b = (GameObject)PrefabUtility.InstantiatePrefab(pfB, stage);
        var lines = new List<string>();
        try
        {
            var hand = FindDeep(a.transform, "mixamorig:RightHand");
            var handL = FindDeep(a.transform, "mixamorig:LeftHand");
            var stamp = FindDeep(a.transform, "HandStamp");
            var letter = FindDeep(a.transform, "HandLetter");
            foreach (var dc in V02DeskClips)
            {
                var pr = ReadProps(dc[0]);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim(dc[1]));
                float sp = 0f, sa = 0f, lp = 0f, la = 0f, wp = 0f, wl = 0f;
                int off = 0;
                for (int f = 0; f < pr.stamp.Length; f++)
                {
                    clip.SampleAnimation(a, f / (float)pr.fps);
                    var S = Conv(pr.stamp[f]);
                    var L = Conv(pr.letter[f]);
                    if (!stamp.gameObject.activeSelf) off++;
                    sp = Mathf.Max(sp, Vector3.Distance(stamp.position, S.GetColumn(3)));
                    sa = Mathf.Max(sa, Quaternion.Angle(stamp.rotation, Rot(S)));
                    lp = Mathf.Max(lp, Vector3.Distance(letter.position, L.GetColumn(3)));
                    la = Mathf.Max(la, Quaternion.Angle(letter.rotation, Rot(L)));
                    if (pr.wristR != null) wp = Mathf.Max(wp, Vector3.Distance(hand.position, KM.MultiplyPoint3x4(pr.wristR[f])));
                    if (pr.wristL != null) wl = Mathf.Max(wl, Vector3.Distance(handL.position, KM.MultiplyPoint3x4(pr.wristL[f])));
                }
                lines.Add(dc[1] + " (" + pr.stamp.Length + " frames, " + Num(clip.length, "F3") + " s, loop " + AnimationUtility.GetAnimationClipSettings(clip).loopTime + ", events " +
                          AnimationUtility.GetAnimationEvents(clip).Length + "): stamp " + Num(sp * 1000f, "F2") + " mm " + Num(sa, "F2") + " deg (frames with it off " + off + "), letter " +
                          Num(lp * 1000f, "F2") + " mm " + Num(la, "F2") + " deg, right wrist " + Num(wp * 1000f, "F2") + " mm, left wrist " + Num(wl * 1000f, "F2") + " mm");
            }
            // the twitch's first and last frame against Rest's frame 0 (the Timeline cuts Rest -> the twitch -> Rest's frame 0)
            var bones = a.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("mixamorig:")).ToArray();
            restClip.SampleAnimation(a, 0f);
            var r0 = bones.Select(x => x.localRotation).ToArray();
            Vector3 h0 = hand.position, l0 = handL.position;
            var ends = new List<string>();
            foreach (float tt in new[] { 0f, twitch.length })
            {
                twitch.SampleAnimation(a, tt);
                float da = 0f;
                for (int i = 0; i < bones.Length; i++) da = Mathf.Max(da, Quaternion.Angle(bones[i].localRotation, r0[i]));
                ends.Add("at " + Num(tt, "F3") + " s the bones within " + Num(da, "F3") + " deg, the wrists " + Num(Vector3.Distance(hand.position, h0) * 1000f, "F2") + " / " +
                         Num(Vector3.Distance(handL.position, l0) * 1000f, "F2") + " mm");
            }
            lines.Add("V02_Twitch against V02_Rest frame 0 (" + bones.Length + " bones): " + string.Join("; ", ends));
            // shot 01's start: its frame 0 against the game's Work_A frame 0 (the pose the V01 chat stood in 01 before it,
            // on the same root), its last frame (held to the cut)
            var flinch = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipAnim("V02_Flinch"));
            var work = SourceClip("Work_A");
            if (flinch == null || work == null) throw new FileNotFoundException("V02_Flinch (run BakeV02) or the game's Work_A (run Run)");
            work.SampleAnimation(a, 0f);
            var flW0 = bones.Select(x => x.localRotation).ToArray();
            Vector3 flWh = hand.position, flWl = handL.position, flWs = stamp.position;
            flinch.SampleAnimation(a, 0f);
            float flDw = 0f;
            for (int i = 0; i < bones.Length; i++) flDw = Mathf.Max(flDw, Quaternion.Angle(bones[i].localRotation, flW0[i]));
            string flF0 = "frame 0 against Work_A frame 0: the bones within " + Num(flDw, "F3") + " deg, the wrists " + Num(Vector3.Distance(hand.position, flWh) * 1000f, "F2") + " / " +
                        Num(Vector3.Distance(handL.position, flWl) * 1000f, "F2") + " mm, the stamp " + Num(Vector3.Distance(stamp.position, flWs) * 1000f, "F2") + " mm, the letter " +
                        Vec(letter.position, "F4");
            flinch.SampleAnimation(a, flinch.length);
            lines.Add("V02_Flinch (" + Num(flinch.length, "F3") + " s, loop " + AnimationUtility.GetAnimationClipSettings(flinch).loopTime + ", events " +
                      AnimationUtility.GetAnimationEvents(flinch).Length + "): " + flF0 + "; at its last frame the stamp " + Vec(stamp.position, "F4") + ", the letter " +
                      Vec(letter.position, "F4") + " (root space)");
            // the 1.15 x copy: both wrists, DeskStamp and DeskLetter against Blender every frame
            var prI = ReadProps(V02Insert);
            var bh = FindDeep(b.transform, "mixamorig:RightHand");
            var bhl = FindDeep(b.transform, "mixamorig:LeftHand");
            var ds = b.transform.Find("DeskStamp");
            var dl = b.transform.Find("DeskLetter");
            float iwp = 0f, iwl = 0f, dsp = 0f, dsa = 0f, dlp = 0f, dla = 0f;
            for (int f = 0; f < prI.stamp.Length; f++)
            {
                ins.SampleAnimation(b, f / (float)prI.fps);
                var S = Conv(prI.stamp[f]);
                var L = Conv(prI.letter[f]);
                dsp = Mathf.Max(dsp, Vector3.Distance(ds.position, S.GetColumn(3)));
                dsa = Mathf.Max(dsa, Quaternion.Angle(ds.rotation, Rot(S)));
                dlp = Mathf.Max(dlp, Vector3.Distance(dl.position, L.GetColumn(3)));
                dla = Mathf.Max(dla, Quaternion.Angle(dl.rotation, Rot(L)));
                if (prI.wristR != null) iwp = Mathf.Max(iwp, Vector3.Distance(bh.position, KM.MultiplyPoint3x4(prI.wristR[f])));
                if (prI.wristL != null) iwl = Mathf.Max(iwl, Vector3.Distance(bhl.position, KM.MultiplyPoint3x4(prI.wristL[f])));
            }
            // in the room: the 1.4 x arms on the props' origin (yaw 180) at Rest's frame 0, the copy on its frame
            var prR = ReadProps("Rest");
            a.transform.SetPositionAndRotation(prR.origin, Quaternion.Euler(0f, prR.yaw, 0f));
            restClip.SampleAnimation(a, 0f);
            b.transform.SetPositionAndRotation(prI.root, Quaternion.Euler(0f, prI.rootYaw, 0f));
            b.transform.localScale = Vector3.one * prI.rootScale;
            ins.SampleAnimation(b, 0f);
            lines.Add(V02Insert + " (" + prI.stamp.Length + " frames, " + Num(ins.length, "F3") + " s, loop " + AnimationUtility.GetAnimationClipSettings(ins).loopTime + "): DeskStamp " +
                      Num(dsp * 1000f, "F2") + " mm " + Num(dsa, "F2") + " deg, DeskLetter " + Num(dlp * 1000f, "F2") + " mm " + Num(dla, "F2") + " deg, right wrist " + Num(iwp * 1000f, "F2") +
                      " mm, left wrist " + Num(iwl * 1000f, "F2") + " mm; in the room (the copy's root " + Vec(prI.root, "F4") + " yaw " + Num(prI.rootYaw, "F0") + " scale " +
                      Num(prI.rootScale, "F5") + ", the 1.4 x root " + Vec(prR.origin, "F4") + " yaw " + Num(prR.yaw, "F0") + "): the stamp " + Vec(ds.position, "F4") + " against the 1.4 x arms' " +
                      Vec(stamp.position, "F4") + " (" + Num(Vector3.Distance(ds.position, stamp.position) * 1000f, "F2") + " mm, " + Num(Quaternion.Angle(ds.rotation, stamp.rotation), "F2") +
                      " deg, size " + Num(ds.lossyScale.x, "F4") + " / " + Num(stamp.lossyScale.x, "F4") + "), the letter " + Vec(dl.position, "F4") + " against " + Vec(letter.position, "F4") +
                      " (" + Num(Vector3.Distance(dl.position, letter.position) * 1000f, "F2") + " mm, " + Num(Quaternion.Angle(dl.rotation, letter.rotation), "F2") + " deg, size " +
                      Num(dl.lossyScale.x, "F4") + " / " + Num(letter.lossyScale.x, "F4") + ")");
        }
        finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); EditorSceneManager.ClosePreviewScene(stage); }
        return "check V02 (largest gap to the Blender poses): " + string.Join("; ", lines);
    }

    // helpers -------------------------------------------------------------------------------------------------------
    sealed class Props
    {
        public int fps;
        public Vector3 origin;
        public float yaw;
        public Matrix4x4[] stamp, letter;
        public Matrix4x4 stampInHand;
        public bool[] stampHome;                    // per frame: the stamp at home, the hand empty (Halt)
        public Vector3[] wristL, wristR;            // per frame, armature space: the hand bones' heads (null in older files)
        public string[] state;
        public int land = -1;
        public Matrix4x4[] crane;                   // Halt only: crane space -> armature space, per frame
        public string[] craneState;                 // hidden, air, landed
        public Matrix4x4 meshToCrane;               // the crane FBX's coordinates as Blender imports them -> crane space
        public Vector3 craneSize;                   // crane space, metres
        public Vector3 craneCentroid;               // the paper's area-weighted centre, crane space
        public string craneKind = "team";           // team: the team's origami crane at letter size; new: the user's crane (SM_Bodhi_HandCrane, 11-13 night)
        public Vector3 craneBottom;                 // new: the middle of its bottom (the mesh's origin) in crane space
        public Matrix4x4[] cup;                   // V01 cup clips: cup space -> armature space, per frame
        public string[] cupState;                   // emilia (the V01 chat's cup shows), hand (ours)
        public int cupGrab = -1;
        public bool hasFrame;                       // a copy of the arms placed for one insert (V01): root, yaw, uniform scale
        public Vector3 root;
        public float rootYaw, rootScale = 1f;
        public Matrix4x4[] crane12;                 // V01 shot 12: the user's new crane, crane space -> armature space, per frame
        public string[] crane12State;               // pile, hand, desk
        public Matrix4x4 crane12MeshToCrane;        // its model's own mesh coordinates -> crane space (the middle of its bottom, head +y)
        public int crane12Pinch = -1, crane12Set = -1;
        public Matrix4x4[] cup12;                   // V01 shot 12: the cup, cup space -> armature space, per frame
        public string[] cup12State;                 // hand, desk
        public int cup12Release = -1;
        public Matrix4x4[] cup08;                   // V01 shot 08's end: the cup, cup space -> armature space, per frame
        public string[] cup08State;                 // hand
        public float cup08StartS = -1f;             // V01's time at the clip's frame 0 (s)
    }

    static Props ReadProps(string c)
    {
        var j = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(Disk(PropsJson(c))));
        var space = (Dictionary<string, object>)j["space"];
        var o = (List<object>)space["origin_unity"];
        var st = (Dictionary<string, object>)j["stamp"];
        var le = (Dictionary<string, object>)j["letter"];
        var p = new Props
        {
            fps = Convert.ToInt32(j["fps"], CultureInfo.InvariantCulture),
            origin = new Vector3(F(o[0]), F(o[1]), F(o[2])),
            yaw = F(space["prefab_yaw_deg"]),
            stamp = ((List<object>)st["matrices"]).Select(Mat).ToArray(),
            stampInHand = Mat(st["in_hand"]),
            letter = ((List<object>)le["matrices"]).Select(Mat).ToArray(),
            state = ((List<object>)le["state"]).Cast<string>().ToArray(),
        };
        var info = le["info"] as Dictionary<string, object>;
        if (info != null) p.land = Convert.ToInt32(info["land_frame"], CultureInfo.InvariantCulture);
        object ss, wr;  // older props files have no stamp state (the stamp is in the hand throughout) and no wrists
        p.stampHome = st.TryGetValue("state", out ss) && ss is List<object> ssl ? ssl.Select(x => (string)x == "home").ToArray() : new bool[p.stamp.Length];
        if (j.TryGetValue("wrists", out wr) && wr is Dictionary<string, object> wd)
        {
            Func<string, Vector3[]> pts = k => ((List<object>)wd[k]).Select(o => { var l = (List<object>)o; return new Vector3(F(l[0]), F(l[1]), F(l[2])); }).ToArray();
            p.wristL = pts("Left");
            p.wristR = pts("Right");
        }
        if (p.letter.Length != p.stamp.Length || p.state.Length != p.letter.Length || p.stampHome.Length != p.stamp.Length)
            throw new InvalidDataException(PropsJson(c) + ": frame counts differ");
        object cr;
        if (j.TryGetValue("crane", out cr))
        {
            var cd = (Dictionary<string, object>)cr;
            p.crane = ((List<object>)cd["matrices"]).Select(Mat).ToArray();
            p.craneState = ((List<object>)cd["state"]).Cast<string>().ToArray();
            p.meshToCrane = Mat(cd["mesh_to_crane"]);
            var sz = (List<object>)cd["size"];
            p.craneSize = new Vector3(F(sz[0]), F(sz[1]), F(sz[2]));
            var cc = (List<object>)cd["surface_centroid"];
            p.craneCentroid = new Vector3(F(cc[0]), F(cc[1]), F(cc[2]));
            object kd, bo;   // older files: the team crane, no kind
            if (cd.TryGetValue("kind", out kd) && kd is string ks) p.craneKind = ks;
            if (cd.TryGetValue("bottom", out bo) && bo is List<object> bl) p.craneBottom = new Vector3(F(bl[0]), F(bl[1]), F(bl[2]));
            if (p.craneKind == "new" && bo == null) throw new InvalidDataException(PropsJson(c) + ": the new crane without its bottom");
            if (p.crane.Length != p.stamp.Length || p.craneState.Length != p.crane.Length) throw new InvalidDataException(PropsJson(c) + ": crane frame counts differ");
        }
        object cu, fr;
        if (j.TryGetValue("cup", out cu))
        {
            var cd = (Dictionary<string, object>)cu;
            p.cup = ((List<object>)cd["matrices"]).Select(Mat).ToArray();
            p.cupState = ((List<object>)cd["state"]).Cast<string>().ToArray();
            p.cupGrab = Convert.ToInt32(cd["grab_frame"], CultureInfo.InvariantCulture);
            if (p.cup.Length != p.stamp.Length || p.cupState.Length != p.cup.Length) throw new InvalidDataException(PropsJson(c) + ": cup frame counts differ");
        }
        if (j.TryGetValue("frame", out fr) && fr is Dictionary<string, object> fd)
        {
            var ru = (List<object>)fd["root_unity"];
            p.hasFrame = true;
            p.root = new Vector3(F(ru[0]), F(ru[1]), F(ru[2]));
            p.rootYaw = F(fd["yaw_deg"]);
            p.rootScale = F(fd["root_scale"]);
        }
        object c12, u12;
        if (j.TryGetValue("crane12", out c12))
        {
            var cd = (Dictionary<string, object>)c12;
            p.crane12 = ((List<object>)cd["matrices"]).Select(Mat).ToArray();
            p.crane12State = ((List<object>)cd["state"]).Cast<string>().ToArray();
            p.crane12MeshToCrane = Mat(cd["mesh_to_crane"]);
            p.crane12Pinch = Convert.ToInt32(cd["pinch_frame"], CultureInfo.InvariantCulture);
            p.crane12Set = Convert.ToInt32(cd["set_frame"], CultureInfo.InvariantCulture);
            if (p.crane12.Length != p.stamp.Length || p.crane12State.Length != p.crane12.Length) throw new InvalidDataException(PropsJson(c) + ": crane12 frame counts differ");
        }
        if (j.TryGetValue("cup12", out u12))
        {
            var cd = (Dictionary<string, object>)u12;
            p.cup12 = ((List<object>)cd["matrices"]).Select(Mat).ToArray();
            p.cup12State = ((List<object>)cd["state"]).Cast<string>().ToArray();
            p.cup12Release = Convert.ToInt32(cd["release_frame"], CultureInfo.InvariantCulture);
            if (p.cup12.Length != p.stamp.Length || p.cup12State.Length != p.cup12.Length) throw new InvalidDataException(PropsJson(c) + ": cup12 frame counts differ");
        }
        object u08;
        if (j.TryGetValue("cup08", out u08))
        {
            var cd = (Dictionary<string, object>)u08;
            p.cup08 = ((List<object>)cd["matrices"]).Select(Mat).ToArray();
            p.cup08State = ((List<object>)cd["state"]).Cast<string>().ToArray();
            p.cup08StartS = F(cd["v01_start_s"]);
            if (p.cup08.Length != p.stamp.Length || p.cup08State.Length != p.cup08.Length) throw new InvalidDataException(PropsJson(c) + ": cup08 frame counts differ");
        }
        return p;
    }

    static float F(object o) => Convert.ToSingle(o, CultureInfo.InvariantCulture);

    static Matrix4x4 Mat(object o)
    {
        var rows = (List<object>)o;
        var m = Matrix4x4.identity;
        for (int r = 0; r < 4; r++)
        {
            var row = (List<object>)rows[r];
            for (int k = 0; k < 4; k++) m[r, k] = F(row[k]);
        }
        return m;
    }

    // Blender armature space -> the prefab root's space: (x, y, z) -> (-x, z, -y) (columns of K)
    static readonly Matrix4x4 KM = new Matrix4x4(new Vector4(-1f, 0f, 0f, 0f), new Vector4(0f, 0f, -1f, 0f), new Vector4(0f, 1f, 0f, 0f), new Vector4(0f, 0f, 0f, 1f));
    static Matrix4x4 Conv(Matrix4x4 m) => KM * m * KM.transpose;
    static Quaternion Rot(Matrix4x4 m) => Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1));

    // a matrix into a local transform; returns the largest element error of the result
    static float SetLocal(Transform t, Matrix4x4 m)
    {
        Vector3 c0 = m.GetColumn(0), c1 = m.GetColumn(1), c2 = m.GetColumn(2);
        var s = new Vector3(c0.magnitude, c1.magnitude, c2.magnitude);
        if (m.determinant < 0f) s.x = -s.x;
        t.localPosition = m.GetColumn(3);
        t.localRotation = Quaternion.LookRotation(c2, c1);
        t.localScale = s;
        var back = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
        float err = 0f;
        for (int i = 0; i < 16; i++) err = Mathf.Max(err, Mathf.Abs(back[i] - m[i]));
        return err;
    }

    static SkinnedMeshRenderer BodyOf(GameObject root) => root.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == BodyName);

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = FindDeep(c, name); if (f) return f; }
        return null;
    }

    static Transform FindInScenes(string path)
    {
        int cut = path.IndexOf('/');
        string first = cut < 0 ? path : path.Substring(0, cut), rest = cut < 0 ? null : path.Substring(cut + 1);
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != first) continue;
                var t = rest == null ? root.transform : root.transform.Find(rest);
                if (t) return t;
            }
        }
        return null;
    }

    static string Num(float v, string f) => v.ToString(f, CultureInfo.InvariantCulture);
    static string Vec(Vector3 v, string f) => "(" + Num(v.x, f) + ", " + Num(v.y, f) + ", " + Num(v.z, f) + ")";

    // a small JSON reader for the props files (objects, arrays, numbers, strings, true/false/null)
    static class MiniJson
    {
        public static object Parse(string s) { int i = 0; return Value(s, ref i); }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>();
                i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i);
                    string k = Str(s, ref i);
                    Ws(s, ref i); Expect(s, ref i, ':');
                    d[k] = Value(s, ref i);
                    Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    Expect(s, ref i, '}');
                    return d;
                }
            }
            if (c == '[')
            {
                var l = new List<object>();
                i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i));
                    Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    Expect(s, ref i, ']');
                    return l;
                }
            }
            if (c == '"') return Str(s, ref i);
            if (Word(s, ref i, "true")) return true;
            if (Word(s, ref i, "false")) return false;
            if (Word(s, ref i, "null")) return null;
            int b = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i == b) throw new FormatException("JSON: unexpected '" + c + "' at " + b);
            return double.Parse(s.Substring(b, i - b), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        static bool Word(string s, ref int i, string w)
        {
            if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) return false;
            i += w.Length;
            return true;
        }

        static void Expect(string s, ref int i, char c)
        {
            if (s[i] != c) throw new FormatException("JSON: expected '" + c + "' at " + i);
            i++;
        }

        static string Str(string s, ref int i)
        {
            Expect(s, ref i, '"');
            var sb = new StringBuilder();
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            i++;
            return sb.ToString();
        }
    }
}
