// SCENE 4 "Review Week": builds everything of ours in the game-only scene (ImPossible-Characters/docs/27_week_gameplay.md).
// Scenes are outside git, so this script is the record: run WeekGameSetup.Build() again to get the same scene content.
//
//   Tools > In-Game Animation > Week > Build in PostOffice_gameOnly
//
// What it does, all inside Assets/Scenes/PostOffice_gameOnly.unity (the user's copy of PostOffice_animate4):
// - sets the team's chapter controller to start Play at the week (its own Editor option "S04"), so Play skips the videos;
// - deletes and rebuilds the root object "WeekGame" (component WeekGame + our desk things, sounds, lights);
// - sets the import options our pictures need (readable, uncompressed where marks are printed on them at run time).
// No team script, prefab, material or texture is changed. Team scene objects are only referenced.
using System.Collections.Generic;
using System.IO;
using System.Text;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WeekGameSetup
{
    public const string ScenePath = "Assets/Scenes/PostOffice_gameOnly.unity";
    public const string Folder = "Assets/InGameAnimation/Week";
    public const string AudioFolder = Folder + "/Audio";
    private const string RootName = "WeekGame";
    private const float DeskTop = 0.8125f; // the green blotter's top, world y

    // Where our things stand (world x and z; the seat looks along -Z, so a smaller x is further right on the screen).
    // User 2026-11-16: tidy, at the sides of the blotter, nothing in front of a stamp, every thing turned to the player.
    // Measured from above on 2026-11-16: the desk top runs x +0.22 .. -3.14, z 2.11 .. 3.31 (front edge); the blotter
    // x -0.98 .. -1.87, z 2.58 .. 3.22; stamps Deliver (-0.85, 2.86), Hold (-1.05, 2.70), Return (-1.79, 2.83),
    // Close (-2.06, 2.77); the team's crane (-0.68, 3.00, 0.38 m wide); the clock on its books (-0.18, 2.93).
    // Left of the blotter is Emilia's side (crane, her notes under the clock), right of it the office's and the day's.
    private static readonly Vector3 MemoPlace = new Vector3(-0.78f, 0f, 3.22f);        // flat, front left, right of the pile of read notes
    private static readonly Vector3 CounterPlace = new Vector3(-2.3f, 0f, 2.64f);      // a thing in the room now, not the score
    private static readonly Vector3 DayThingPlace = new Vector3(-2.12f, 0f, 3.04f);    // Monday's coffee, then one thing a day: clear of the Close stamp as seen from the seat
    // Friday's phone lies a little to the right of the day's thing (the noodles), between it and the basket
    // (user 2026-11-16; it lay left of the blotter). The phone is 0.115 x 0.272 m; the noodles end at x -2.25.
    private static readonly Vector3 PhonePlace = new Vector3(-2.34f, 0f, 3.15f);
    private static readonly Vector3 BasketPlace = new Vector3(-2.56f, 0f, 2.93f);
    private const float BasketScale = 0.75f;                                            // the epilogue's basket is 0.47 x 0.34 m
    // The pile of read post-its (user 2026-11-16): the front left corner of the desk, in front of the clock's books and
    // the pen. This is the first note's place; the pile grows to the right on the screen in two loose rows
    // (WeekGame.PilePose). Seen from the seat the desk's left end is cut off at about x -0.1, the desk's front edge is
    // z 3.31 and the near end of the team's pen lies at (-0.37, 3.14).
    private static readonly Vector3 ReadPilePlace = new Vector3(-0.24f, 0f, 3.21f);
    private static readonly Vector3 ReadPileStep = new Vector3(0.046f, 0.0012f, 0.05f);
    private const float NoteSize = 0.095f;

    private static StringBuilder report;
    private static Vector3 seat;

    /// <summary>Turned to the player: the thing's own +Z points at the seat.</summary>
    private static Quaternion Facing(Vector3 position)
    {
        var to = seat - position;
        to.y = 0f;
        return to.sqrMagnitude < 0.0001f ? Quaternion.identity : Quaternion.LookRotation(to.normalized);
    }

    private static Vector3 OnDesk(Vector3 place, float above = 0f)
    {
        return new Vector3(place.x, DeskTop + above, place.z);
    }

    [MenuItem("Tools/In-Game Animation/Week/Build in PostOffice_gameOnly")]
    public static void BuildMenu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        report = new StringBuilder();
        if (EditorApplication.isPlaying) return "WeekGameSetup: leave Play first.";
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (scene.isDirty) return "WeekGameSetup: the open scene has unsaved changes (" + scene.path + "). Save or discard them first.";
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        foreach (var folder in new[] { "Textures", "Materials", "Meshes", "Scripts", "Editor" }) EnsureFolder(Folder + "/" + folder);
        EnsureFolder(AudioFolder);
        ImportPictures();

        var chapter = Object.FindFirstObjectByType<PostOfficeChapterOneController>(FindObjectsInactive.Include);
        if (chapter == null || chapter.opening == null) return "WeekGameSetup: the team's chapter controller or opening is missing in this scene.";
        var opening = chapter.opening;
        var teamWeek = chapter.GetComponent<PostOfficeWeekController>();
        if (teamWeek == null) return "WeekGameSetup: the team's week controller is missing.";

        // Play starts at the week: the team's own Editor option.
        if (chapter.editorPlayStart != PostOfficeChapterOneController.EditorPlayStartPoint.S04)
        {
            Undo.RecordObject(chapter, "Week start");
            chapter.editorPlayStart = PostOfficeChapterOneController.EditorPlayStartPoint.S04;
            EditorUtility.SetDirty(chapter);
            report.AppendLine("chapter.editorPlayStart = S04");
        }

        var old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject(RootName);
        var game = root.AddComponent<WeekGame>();
        game.chapter = chapter;
        game.opening = opening;
        game.teamWeek = teamWeek;
        game.environment = chapter.GetComponent<PostOfficeWeekEnvironment>();
        game.teamAudio = Object.FindFirstObjectByType<PostOfficeChapterOneAudio>(FindObjectsInactive.Include);
        game.clock = Object.FindFirstObjectByType<S1TimePassage>(FindObjectsInactive.Include);
        game.viewCamera = opening.deskCamera != null ? opening.deskCamera : Camera.main;
        seat = chapter.seatPose != null ? chapter.seatPose.position : game.viewCamera.transform.position;
        report.AppendLine("seat " + seat.ToString("F3"));
        game.teamPhone = teamWeek.phone;
        game.windowRain = teamWeek.windowRain;
        game.coffeeCup = opening.coffeeCup;
        game.paperCrane = opening.craneOnTable;
        foreach (var target in Object.FindObjectsByType<S1WorldTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (target.kind == S1TargetKind.Stamp) game.stamps[(int)target.category] = target.transform;
            else if (target.kind == S1TargetKind.Basket) game.baskets[(int)target.category] = target.GetComponent<Collider>();
        }
        var hide = new List<GameObject>();
        var arms = FindInScene(scene, "InGameAnimation/BodhiArms");
        if (arms != null) hide.Add(arms);
        game.hideDuringWeek = hide.ToArray();

        var props = new GameObject("Props");
        props.transform.SetParent(root.transform, false);
        game.propsRoot = props;

        BuildLetterAndPile(game, opening, props.transform);
        BuildCounter(game, opening, props.transform);
        BuildPaper(game, opening, props.transform);
        BuildBasket(game, scene, props.transform);
        BuildDayThings(game, props.transform);
        BuildEncouragement(game, props.transform);
        BuildHitBoxes(game, scene, props.transform);
        BuildLamp(game, props.transform);
        BuildSound(game, root.transform);
        AssignPictures(game);
        AssignSound(game);
        CheckReferences(game);

        EditorUtility.SetDirty(game);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        report.AppendLine("saved " + scene.path);
        return "WeekGameSetup.Build\n" + report;
    }

    /// <summary>A scene object by its path from a root object, also when it or a parent is switched off (GameObject.Find misses those).</summary>
    private static GameObject FindInScene(UnityEngine.SceneManagement.Scene scene, string path)
    {
        int slash = path.IndexOf('/');
        string rootName = slash < 0 ? path : path.Substring(0, slash);
        foreach (var rootObject in scene.GetRootGameObjects())
        {
            if (rootObject.name != rootName) continue;
            if (slash < 0) return rootObject;
            var child = rootObject.transform.Find(path.Substring(slash + 1));
            if (child != null) return child.gameObject;
        }
        return null;
    }

    private static void CheckReferences(WeekGame game)
    {
        var names = new[] { "Deliver", "Hold", "Return", "Close" };
        for (int i = 0; i < 4; i++)
        {
            if (game.stamps[i] == null) report.AppendLine("  MISSING stamp " + names[i]);
            if (game.baskets[i] == null) report.AppendLine("  MISSING basket collider " + names[i]);
        }
        if (game.environment == null) report.AppendLine("  MISSING PostOfficeWeekEnvironment");
        if (game.teamAudio == null) report.AppendLine("  MISSING PostOfficeChapterOneAudio");
        if (game.clock == null) report.AppendLine("  MISSING S1TimePassage (desk clock)");
        if (game.viewCamera == null) report.AppendLine("  MISSING desk camera");
        if (game.teamPhone == null) report.AppendLine("  MISSING desk phone");
        if (game.windowRain == null) report.AppendLine("  MISSING window rain");
        if (game.coffeeCup == null) report.AppendLine("  MISSING coffee cup");
        if (game.paperCrane == null) report.AppendLine("  MISSING paper crane");
        if (game.clockThing == null) report.AppendLine("  MISSING the clock's body (it cannot be looked at)");
        if (game.penThing == null) report.AppendLine("  MISSING the pen (it cannot be looked at)");
        if (game.lampBulb == null) report.AppendLine("  MISSING the lamp's bulb");
        report.AppendLine("hidden during the week: " + game.hideDuringWeek.Length + " team object(s)");
    }

    // ---------------------------------------------------------------- pictures and sound files

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static void ImportPictures()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder + "/Textures" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            string name = Path.GetFileNameWithoutExtension(path);
            // Marks are printed at run time on the letters, the memo and the planner, so those must be readable and exact.
            bool printed = name.StartsWith("T_WK_Letter") || name.StartsWith("T_WK_Mark") || name == "T_WK_Memo_Review" ||
                name == "T_WK_Calendar_Week";
            bool changed = false;
            if (importer.isReadable != printed) { importer.isReadable = printed; changed = true; }
            var compression = printed ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            if (importer.textureCompression != compression) { importer.textureCompression = compression; changed = true; }
            if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
            bool alpha = name.StartsWith("T_WK_Mark");
            if (importer.alphaIsTransparency != alpha) { importer.alphaIsTransparency = alpha; changed = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; changed = true; }
            if (changed) importer.SaveAndReimport();
        }
    }

    private static Texture2D Picture(string name)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/" + name + ".png");
        if (texture == null) report.AppendLine("  missing picture: " + name);
        return texture;
    }

    private static AudioClip Sound(string name)
    {
        foreach (string extension in new[] { ".wav", ".mp3", ".ogg" })
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "/" + name + extension);
            if (clip != null) return clip;
        }
        report.AppendLine("  missing sound: " + name);
        return null;
    }

    private static void AssignPictures(WeekGame game)
    {
        game.letterTextures = new[]
        {
            Picture("T_WK_Letter_L1"), Picture("T_WK_Letter_L2"), Picture("T_WK_Letter_L3"), Picture("T_WK_Letter_Thu"),
            Picture("T_WK_Letter_L4")
        };
        game.pileTexture = Picture("T_WK_Letter_Blank");
        game.markTextures = new[]
        {
            Picture("T_WK_Mark_Deliver"), Picture("T_WK_Mark_Hold"), Picture("T_WK_Mark_Return"), Picture("T_WK_Mark_Close_Undeliverable")
        };
        game.voidMark = Picture("T_WK_Mark_Void");
        game.tickMark = Picture("T_WK_Mark_Tick");
        game.crossMark = Picture("T_WK_Mark_X");
        game.happyMark = Picture("T_WK_Mark_Happy");
        game.sadMark = Picture("T_WK_Mark_Sad");
        game.memoTexture = Picture("T_WK_Memo_Review");
        game.calendarTexture = Picture("T_WK_Calendar_Week");
    }

    private static void AssignSound(WeekGame game)
    {
        game.sfxEnvelopeOpen = Sound("WK_SFX_EnvelopeOpen");
        game.sfxPaperSlide = Sound("WK_SFX_PaperSlide");
        game.sfxStampVoid = Sound("WK_SFX_StampVoid");
        game.sfxCounterRoll = Sound("WK_SFX_CounterRoll");
        game.sfxCounterTicks = new[] { Sound("WK_SFX_CounterTick"), Sound("WK_SFX_CounterTick_b"), Sound("WK_SFX_CounterTick_c") };
        game.sfxLetterRiffle = Sound("WK_SFX_LetterRiffle");
        game.sfxPenCross = Sound("WK_SFX_PenCross");
        game.sfxPenTick = Sound("WK_SFX_PenTick");
        game.sfxNoteFall = Sound("WK_SFX_NoteFall");
        game.sfxLampSwitch = Sound("WK_SFX_LampSwitch");
        game.sfxNapkin = Sound("WK_SFX_NapkinRustle");
        game.sfxBasketMetal = Sound("WK_SFX_BasketMetal");
        game.sfxBasketDropLight = Sound("WK_SFX_BasketDropLight");
        game.sfxCupSip = Sound("WK_SFX_CupSip");
        game.ambOfficeLeaving = Sound("WK_AMB_OfficeLeaving");
        // Two coworkers overheard across the room (docs/27 section 3.8). speaker 0 = A, 1 = B.
        game.overheard = new[]
        {
            Line(0, 0, "Was going to drive out to my mom's. Next weekend.", "WK_VO_NPC_A_Mon_01", 3.0f),
            Line(1, 0, "After the review cycle, I'm putting in for the transfer.", "WK_VO_NPC_A_Tue_01", 3.0f),
            Line(1, 1, "You said that last cycle.", "WK_VO_NPC_B_Tue_02", 0.4f),
            Line(2, 0, "It's her birthday Friday.", "WK_VO_NPC_A_Wed_01", 3.5f),
            Line(2, 1, "You going?", "WK_VO_NPC_B_Wed_02", 0.5f),
            Line(2, 0, "Depends on the pile.", "WK_VO_NPC_A_Wed_03", 0.6f),
            Line(3, 1, "Emilia, you didn't!", "WK_VO_NPC_B_Thu_01", 1.6f),
            Line(4, 0, "I'm going. To my mom's. Tonight.", "WK_VO_NPC_A_Fri_01", 2.6f),
            Line(4, 1, "What about the pile?", "WK_VO_NPC_B_Fri_02", 0.5f),
            Line(4, 0, "It'll be here Monday.", "WK_VO_NPC_A_Fri_03", 0.5f),
        };
    }

    private static WeekGame.OverheardLine Line(int day, int speaker, string text, string clip, float delay)
    {
        return new WeekGame.OverheardLine { day = day, speaker = speaker, text = text, clip = Sound(clip), delay = delay };
    }

    // ---------------------------------------------------------------- materials

    private static Material PaperMaterial(string name, Texture2D texture)
    {
        string path = Folder + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = Shader.Find("Universal Render Pipeline/Lit");
        if (texture != null) material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", 0.05f);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Cull", 0f); // paper is seen from both sides
        material.doubleSidedGI = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material ColourMaterial(string name, Color colour, float smoothness, float metallic)
    {
        string path = Folder + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", colour);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(material);
        return material;
    }

    // ---------------------------------------------------------------- the letter and the pile

    private static void BuildLetterAndPile(WeekGame game, S1OpeningController opening, Transform parent)
    {
        // The team's own envelope model (the second authored letter), so ours reads as the same kind of thing.
        var source = opening.letterPile.GetChild(1).gameObject;
        var sourceRenderer = FirstActiveRenderer(source);
        var letterMaterial = new Material(sourceRenderer.sharedMaterial);
        string materialPath = Folder + "/Materials/M_WK_Letter.mat";
        AssetDatabase.DeleteAsset(materialPath);
        AssetDatabase.CreateAsset(letterMaterial, materialPath);
        letterMaterial.color = Color.white;
        var first = Picture("T_WK_Letter_L1");
        if (first != null) letterMaterial.SetTexture("_BaseMap", first);

        var pile = new GameObject("Pile");
        pile.transform.SetParent(parent, false);
        // The lowest team letter's place: its origin is 3.5 mm above the blotter.
        var lowest = opening.letterPile.GetChild(opening.letterPile.childCount - 1);
        pile.transform.SetPositionAndRotation(lowest.position, Quaternion.identity);
        game.pileRoot = pile.transform;

        var letter = CloneEnvelope(source, "Letter", parent, letterMaterial);
        letter.transform.SetPositionAndRotation(lowest.position + Vector3.up * 0.2f, Quaternion.identity);
        letter.AddComponent<WeekGameTarget>().kind = WeekTargetKind.Letter;
        game.letter = letter.transform;

        var pileMaterial = new Material(letterMaterial);
        string pilePath = Folder + "/Materials/M_WK_PileLetter.mat";
        AssetDatabase.DeleteAsset(pilePath);
        AssetDatabase.CreateAsset(pileMaterial, pilePath);
        var blank = Picture("T_WK_Letter_Blank");
        if (blank != null) pileMaterial.SetTexture("_BaseMap", blank);
        var layer = CloneEnvelope(source, "Pile Layer Template", pile.transform, pileMaterial);
        foreach (var collider in layer.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        layer.transform.localPosition = Vector3.zero;
        layer.transform.localRotation = Quaternion.identity;
        layer.SetActive(false);
        game.pileLayerTemplate = layer;
        report.AppendLine("letter from " + source.name + ", pile at " + lowest.position.ToString("F3"));
    }

    private static Renderer FirstActiveRenderer(GameObject thing)
    {
        foreach (var renderer in thing.GetComponentsInChildren<Renderer>(true))
            if (renderer.gameObject.activeSelf) return renderer;
        return thing.GetComponentInChildren<Renderer>(true);
    }

    private static GameObject CloneEnvelope(GameObject source, string name, Transform parent, Material material)
    {
        var clone = Object.Instantiate(source, parent);
        clone.name = name;
        clone.SetActive(true);
        foreach (var target in clone.GetComponentsInChildren<S1WorldTarget>(true)) Object.DestroyImmediate(target);
        var remove = new List<GameObject>();
        foreach (Transform child in clone.transform) if (!child.gameObject.activeSelf) remove.Add(child.gameObject);
        foreach (var child in remove) Object.DestroyImmediate(child);
        foreach (var renderer in clone.GetComponentsInChildren<Renderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.sharedMaterials = materials;
        }
        return clone;
    }

    // ---------------------------------------------------------------- the counter

    private static void BuildCounter(WeekGame game, S1OpeningController opening, Transform parent)
    {
        // A blocky desk counter until the Blender model replaces it (docs/27 section 5.2).
        var counter = new GameObject("Counter");
        counter.transform.SetParent(parent, false);
        counter.transform.SetPositionAndRotation(OnDesk(CounterPlace), Facing(CounterPlace));
        var body = Box("Body", counter.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.19f, 0.08f, 0.075f),
            ColourMaterial("M_WK_CounterBody", new Color(0.16f, 0.19f, 0.2f), 0.35f, 0.4f));
        body.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
        Box("Plate", body.transform, new Vector3(0f, 0.05f, 0.505f), new Vector3(0.9f, 0.66f, 0.02f),
            ColourMaterial("M_WK_CounterPlate", new Color(0.06f, 0.07f, 0.07f), 0.1f, 0f));
        var font = opening.timeCardFont != null ? opening.timeCardFont : TMP_Settings.defaultFontAsset;
        game.counterText = Label("Number", body.transform, new Vector3(0f, 0.06f, 0.53f), "120", 0.6f, new Color(0.96f, 0.9f, 0.74f), font);
        Label("Caption", body.transform, new Vector3(0f, -0.36f, 0.53f), "LETTERS LEFT", 0.11f, new Color(0.75f, 0.72f, 0.62f), font);
        // It can be picked up and looked at (user 2026-11-16).
        var box = counter.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.045f, 0f);
        box.size = new Vector3(0.2f, 0.1f, 0.1f);
        counter.AddComponent<WeekGameTarget>().kind = WeekTargetKind.Counter;
        game.counterThing = counter.transform;
    }

    private static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        Object.DestroyImmediate(box.GetComponent<Collider>());
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localPosition;
        box.transform.localScale = localScale;
        box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    /// <summary>World text on a face that looks at +Z of its parent. size = letter height in parent units, roughly.</summary>
    private static TextMeshPro Label(string name, Transform parent, Vector3 localPosition, string text, float size, Color colour, TMP_FontAsset font)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // TextMeshPro reads from -Z
        var parentScale = parent.lossyScale;
        go.transform.localScale = new Vector3(0.1f / Mathf.Max(0.0001f, parentScale.x) * 0.1f, 0.1f / Mathf.Max(0.0001f, parentScale.y) * 0.1f, 1f);
        var label = go.AddComponent<TextMeshPro>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size * 100f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = colour;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.rectTransform.sizeDelta = new Vector2(40f, 12f);
        return label;
    }

    // ---------------------------------------------------------------- paper things

    /// <summary>A flat paper thing. Its own +Y is the face, its -Z the top of the text (the team letter's axes), so the
    /// same "hold it up" rotation works for all of them.</summary>
    private static Transform Flat(string name, Transform parent, Texture2D texture, float width, float height, WeekTargetKind kind,
        Vector3 position, Quaternion rotation)
    {
        var thing = new GameObject(name);
        thing.transform.SetParent(parent, false);
        thing.transform.SetPositionAndRotation(position, rotation);
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Face";
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(thing.transform, false);
        quad.transform.localRotation = Quaternion.Euler(90f, 180f, 0f);
        quad.transform.localScale = new Vector3(width, height, 1f);
        var renderer = quad.GetComponent<Renderer>();
        renderer.sharedMaterial = PaperMaterial("M_WK_" + name, texture);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (kind != WeekTargetKind.None)
        {
            var box = thing.AddComponent<BoxCollider>();
            box.size = new Vector3(width, 0.006f, height);
            thing.AddComponent<WeekGameTarget>().kind = kind;
        }
        return thing.transform;
    }

    private static void BuildPaper(WeekGame game, S1OpeningController opening, Transform parent)
    {
        game.memo = Flat("Memo", parent, Picture("T_WK_Memo_Review"), 0.12f, 0.16f, WeekTargetKind.Memo,
            OnDesk(MemoPlace, 0.0015f), Facing(MemoPlace));

        // The weekly planner no longer stands on the desk (user 2026-11-16): the week card on the screen took its place.

        game.napkin = Flat("Napkin", parent, Picture("T_WK_Napkin_Map"), 0.17f, 0.17f, WeekTargetKind.Napkin,
            game.pileRoot.position + Vector3.up * 0.25f, Quaternion.Euler(0f, 11f, 0f));

        // On the handle of the Undeliverable stamp, facing the seat.
        var close = game.stamps[(int)MailCategory.Close];
        var closeCentre = close != null ? StampCentre(close) : new Vector3(-2.055f, 0.9f, 2.775f);
        var lunchPlace = new Vector3(closeCentre.x, closeCentre.y + 0.035f, closeCentre.z);
        var lunchFacing = Facing(lunchPlace);
        game.lunchNote = Flat("LunchNote", parent, Picture("T_WK_Sticky_Lunch"), 0.085f, 0.085f, WeekTargetKind.LunchNote,
            lunchPlace + lunchFacing * new Vector3(0f, 0f, 0.045f), lunchFacing * Quaternion.Euler(62f, 0f, 0f));

        var cup = opening.coffeeCup;
        var cupPosition = cup != null ? cup.transform.position : new Vector3(-1.948f, 0.81f, 2.982f);
        game.cupNote = Flat("CupNote", parent, Picture("T_WK_Sticky_Cup_Mon"), 0.075f, 0.075f, WeekTargetKind.CupNote,
            // Only where it lies before the week starts: the game hangs it on the cup each Monday (WeekGame.SetDeskThings).
            cupPosition + new Vector3(0f, game.cupNoteOffset.y, game.cupNoteOffset.z), Quaternion.Euler(game.cupNoteTilt, 0f, 0f));
        // Tuesday's note is a note of its own: Monday's may already lie in the pile of read notes.
        game.coldNote = Flat("ColdNote", parent, Picture("T_WK_Sticky_Cup_Tue"), 0.075f, 0.075f, WeekTargetKind.ColdNote,
            // The game puts it in front of the day's thing each Tuesday (WeekGame.SetDeskThings); this is about that place.
            OnDesk(DayThingPlace, 0.002f) + new Vector3(0.096f, 0f, 0.189f), Quaternion.Euler(0f, 7f, 0f));
        game.coldNote.gameObject.SetActive(false);

        game.sheet = Flat("Sheet", parent, Picture("T_WK_Sheet_L1"), 0.165f, 0.2475f, WeekTargetKind.None,
            game.pileRoot.position + Vector3.up * 0.3f, Quaternion.identity);
        game.sheet.gameObject.SetActive(false);
    }

    private static Vector3 StampCentre(Transform stamp)
    {
        var collider = stamp.GetComponentInChildren<Collider>(true);
        if (collider != null) return collider.bounds.center;
        var renderer = stamp.GetComponentInChildren<Renderer>(true);
        return renderer != null ? renderer.bounds.center : stamp.position;
    }

    // ---------------------------------------------------------------- Emilia's basket

    private static void BuildBasket(WeekGame game, UnityEngine.SceneManagement.Scene scene, Transform parent)
    {
        // The same model and the same place as the epilogue's fifth basket (team scene object S10Basket/S10_FifthBasket,
        // hidden outside the epilogue), without its letters and notes: docs/27 section 3.7 B.
        var source = FindInScene(scene, "S10Basket/S10_FifthBasket");
        GameObject basket;
        if (source != null)
        {
            // A smaller copy at the side, square to the desk: at full size (0.58 m) it lay over the books and the pens.
            basket = Object.Instantiate(source, parent);
            basket.transform.SetPositionAndRotation(new Vector3(BasketPlace.x, source.transform.position.y, BasketPlace.z), source.transform.rotation);
            basket.transform.localScale = source.transform.lossyScale * BasketScale;
            game.basketContentScale = BasketScale;
            // The team's letters and pens lie where the basket goes (their epilogue has the same overlap): not drawn
            // while the basket is on the desk, put back afterwards. Nothing of the team's is changed.
            var under = new List<GameObject>();
            foreach (string path in new[] { "S10Basket/Mail_Stack_2.001", "S10Basket/Pens_518/Tube003", "S10Basket/Pens_518/ChamferCyl002" })
            {
                var thing = FindInScene(scene, path);
                if (thing != null) under.Add(thing); else report.AppendLine("  not found (under the basket): " + path);
            }
            game.hideWithBasket = under.ToArray();
            var remove = new List<GameObject>();
            foreach (Transform child in basket.transform)
            {
                string lower = child.name.ToLowerInvariant();
                // Empty on Tuesday: it fills up with what Bodhi puts in it during the week.
                if (lower.Contains("letter") || lower.Contains("note") || lower.Contains("mail") || lower.Contains("label") ||
                    lower.Contains("landing") || lower.Contains("entry") || lower.Contains("text") || lower.Contains("pen"))
                    remove.Add(child.gameObject);
            }
            foreach (var child in remove) { report.AppendLine("  basket: left out " + child.name); Object.DestroyImmediate(child); }
            foreach (var behaviour in basket.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(behaviour);
            basket.SetActive(true);
        }
        else
        {
            report.AppendLine("  S10Basket/S10_FifthBasket not found: a plain tray stands in");
            basket = Box("Tray", parent, Vector3.zero, new Vector3(0.36f, 0.05f, 0.3f), ColourMaterial("M_WK_Tray", new Color(0.3f, 0.36f, 0.34f), 0.4f, 0.6f));
            basket.transform.position = new Vector3(-2.474f, DeskTop + 0.025f, 2.963f);
        }
        basket.name = "EmiliaBasket";
        game.emiliaBasket = basket.transform;
        var bounds = new Bounds(basket.transform.position, Vector3.zero);
        bool any = false;
        foreach (var renderer in basket.GetComponentsInChildren<Renderer>())
        {
            if (!any) { bounds = renderer.bounds; any = true; } else bounds.Encapsulate(renderer.bounds);
        }
        var drop = new GameObject("DropPoint");
        drop.transform.SetParent(basket.transform, true);
        drop.transform.position = new Vector3(bounds.center.x, bounds.min.y + 0.02f, bounds.center.z);
        game.basketDropPoint = drop.transform;
        // Emilia's note on the rim nearest the seat.
        // Not a child of the basket: the basket is scaled down, the note is not.
        var notePlace = new Vector3(bounds.center.x + 0.03f, bounds.max.y + 0.012f, bounds.max.z + 0.004f);
        var note = Flat("BasketNote", parent, Picture("T_WK_Sticky_Basket"), 0.085f, 0.085f, WeekTargetKind.BasketNote,
            notePlace, Facing(notePlace) * Quaternion.Euler(74f, 0f, 0f));
        note.SetParent(basket.transform, true);
        game.basketNote = note;
        report.AppendLine("basket bounds " + bounds.center.ToString("F3") + " size " + bounds.size.ToString("F3"));
    }

    // ---------------------------------------------------------------- one thing a day (user 2026-11-16)

    /// <summary>Monday is the coffee Emilia brought (the team's cup, moved to the side). It is gone on Tuesday, and every
    /// day after has one small thing of its own in the same place, so the desk shows that the days go by:
    /// Tuesday a bagel, Wednesday a book, Thursday an apple, Friday instant noodles (the late evening).
    /// Simple shapes made here, flat shaded like the room: no outside models.</summary>
    private static void BuildDayThings(WeekGame game, Transform parent)
    {
        var place = OnDesk(DayThingPlace);
        var facing = Facing(place);
        var spot = new GameObject("CupSpot");
        spot.transform.SetParent(parent, false);
        spot.transform.SetPositionAndRotation(place, facing);
        game.cupSpot = spot.transform;

        game.dayProps = new GameObject[5];
        game.dayProps[1] = Bagel(parent, place, facing);
        game.dayProps[2] = Book(parent, place, facing);
        game.dayProps[3] = Apple(parent, place, facing);
        game.dayProps[4] = Noodles(parent, place, facing);
        // Read at a glance from the seat (the cutscenes' props are 1.5 times life size for the same reason).
        float[] size = { 1f, 1.3f, 1.12f, 1.4f, 1.25f };
        for (int i = 1; i < game.dayProps.Length; i++)
        {
            var thing = game.dayProps[i];
            thing.transform.localScale = Vector3.one * size[i];
            var bounds = new Bounds(thing.transform.position, Vector3.zero);
            bool any = false;
            foreach (var renderer in thing.GetComponentsInChildren<Renderer>())
            {
                if (!any) { bounds = renderer.bounds; any = true; } else bounds.Encapsulate(renderer.bounds);
            }
            var hit = new GameObject("Hit");
            hit.transform.SetParent(thing.transform, false);
            hit.transform.position = bounds.center;
            hit.transform.rotation = Quaternion.identity;
            hit.AddComponent<BoxCollider>().size = bounds.size + new Vector3(0.01f, 0.01f, 0.01f);
            hit.AddComponent<WeekGameTarget>().kind = WeekTargetKind.DayProp;
            thing.SetActive(false);
        }
        report.AppendLine("day things at " + place.ToString("F3"));
    }

    private static GameObject Group(string name, Transform parent, Vector3 position, Quaternion rotation)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        group.transform.SetPositionAndRotation(position, rotation);
        return group;
    }

    private static GameObject Part(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
        return part;
    }

    private static Material Solid(string name, Color colour, float smoothness = 0.15f)
    {
        var material = ColourMaterial(name, colour, smoothness, 0f);
        material.SetFloat("_Cull", 0f); // made by hand here: drawn from both sides
        return material;
    }

    private static GameObject Bagel(Transform parent, Vector3 place, Quaternion facing)
    {
        var bagel = Group("DayThing_Tue_Bagel", parent, place, facing * Quaternion.Euler(0f, 18f, 0f));
        // deli paper under it
        var paper = Box("Paper", bagel.transform, new Vector3(0f, 0.001f, 0f), new Vector3(0.15f, 0.002f, 0.15f),
            Solid("M_WK_Day_Paper", new Color(0.95f, 0.94f, 0.9f), 0.05f));
        paper.transform.localRotation = Quaternion.Euler(0f, 27f, 0f);
        var ring = Ring(0.037f, 0.021f, 1f, 8);
        var filling = Ring(0.037f, 0.0235f, 0.2f, 8);
        var crust = Solid("M_WK_Day_BagelCrust", new Color(0.78f, 0.53f, 0.27f));
        Part("Bottom", bagel.transform, SaveMesh("SM_WK_BagelHalf", Lathe(ring, 10, true)), crust, new Vector3(0f, 0.018f, 0f));
        Part("Cheese", bagel.transform, SaveMesh("SM_WK_BagelCheese", Lathe(filling, 10, true)),
            Solid("M_WK_Day_BagelCheese", new Color(0.97f, 0.95f, 0.88f)), new Vector3(0f, 0.036f, 0f));
        var top = Part("Top", bagel.transform, SaveMesh("SM_WK_BagelHalf", null), crust, new Vector3(0.004f, 0.052f, 0.003f));
        top.transform.localRotation = Quaternion.Euler(0f, 23f, 0f);
        return bagel;
    }

    private static GameObject Book(Transform parent, Vector3 place, Quaternion facing)
    {
        // A closed book lying flat, spine to the left of the reader, a ribbon out of the bottom.
        var book = Group("DayThing_Wed_Book", parent, place, facing * Quaternion.Euler(0f, -14f, 0f));
        var cover = Solid("M_WK_Day_BookCover", new Color(0.15f, 0.27f, 0.45f), 0.25f);
        Box("Back", book.transform, new Vector3(0f, 0.002f, 0f), new Vector3(0.15f, 0.004f, 0.21f), cover);
        Box("Pages", book.transform, new Vector3(-0.004f, 0.014f, 0f), new Vector3(0.138f, 0.02f, 0.2f),
            Solid("M_WK_Day_BookPages", new Color(0.93f, 0.9f, 0.8f), 0.05f));
        Box("Front", book.transform, new Vector3(0f, 0.026f, 0f), new Vector3(0.15f, 0.004f, 0.21f), cover);
        Box("Spine", book.transform, new Vector3(0.0735f, 0.014f, 0f), new Vector3(0.004f, 0.028f, 0.21f), cover);
        var title = Solid("M_WK_Day_BookTitle", new Color(0.9f, 0.78f, 0.45f), 0.3f);
        Box("Title", book.transform, new Vector3(-0.004f, 0.0283f, -0.045f), new Vector3(0.09f, 0.0006f, 0.03f), title);
        Box("Rule", book.transform, new Vector3(-0.004f, 0.0283f, 0.07f), new Vector3(0.09f, 0.0006f, 0.004f), title);
        Box("Ribbon", book.transform, new Vector3(-0.03f, 0.0245f, 0.118f), new Vector3(0.008f, 0.001f, 0.035f),
            Solid("M_WK_Day_BookRibbon", new Color(0.75f, 0.16f, 0.16f)));
        return book;
    }

    private static GameObject Apple(Transform parent, Vector3 place, Quaternion facing)
    {
        var apple = Group("DayThing_Thu_Apple", parent, place, facing * Quaternion.Euler(0f, 30f, 0f));
        var profile = new[]
        {
            new Vector2(0f, 0.005f), new Vector2(0.02f, 0f), new Vector2(0.036f, 0.012f), new Vector2(0.041f, 0.034f),
            new Vector2(0.035f, 0.056f), new Vector2(0.02f, 0.066f), new Vector2(0.006f, 0.06f), new Vector2(0f, 0.057f)
        };
        Part("Body", apple.transform, SaveMesh("SM_WK_Apple", Lathe(profile, 8, false)),
            Solid("M_WK_Day_Apple", new Color(0.76f, 0.17f, 0.14f), 0.45f), Vector3.zero);
        var stem = Box("Stem", apple.transform, new Vector3(0.002f, 0.068f, 0f), new Vector3(0.004f, 0.02f, 0.004f),
            Solid("M_WK_Day_AppleStem", new Color(0.36f, 0.24f, 0.13f)));
        stem.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
        var leaf = Box("Leaf", apple.transform, new Vector3(0.016f, 0.073f, 0.002f), new Vector3(0.024f, 0.002f, 0.012f),
            Solid("M_WK_Day_AppleLeaf", new Color(0.33f, 0.55f, 0.22f)));
        leaf.transform.localRotation = Quaternion.Euler(0f, 20f, 24f);
        return apple;
    }

    private static GameObject Noodles(Transform parent, Vector3 place, Quaternion facing)
    {
        var cup = Group("DayThing_Fri_Noodles", parent, place, facing);
        var body = new[]
        {
            new Vector2(0f, 0f), new Vector2(0.034f, 0f), new Vector2(0.046f, 0.088f), new Vector2(0.049f, 0.09f),
            new Vector2(0.049f, 0.094f), new Vector2(0.044f, 0.094f), new Vector2(0.043f, 0.086f), new Vector2(0f, 0.086f)
        };
        Part("Cup", cup.transform, SaveMesh("SM_WK_NoodleCup", Lathe(body, 10, false)),
            Solid("M_WK_Day_NoodleCup", new Color(0.95f, 0.94f, 0.9f), 0.3f), Vector3.zero);
        var band = new[] { new Vector2(0.0385f, 0.03f), new Vector2(0.0425f, 0.058f) };
        Part("Band", cup.transform, SaveMesh("SM_WK_NoodleBand", Lathe(band, 10, false)),
            Solid("M_WK_Day_NoodleBand", new Color(0.82f, 0.2f, 0.15f), 0.3f), Vector3.zero);
        var broth = new[] { new Vector2(0f, 0.0865f), new Vector2(0.0425f, 0.0865f) };
        Part("Broth", cup.transform, SaveMesh("SM_WK_NoodleBroth", Lathe(broth, 10, false)),
            Solid("M_WK_Day_NoodleBroth", new Color(0.93f, 0.78f, 0.42f), 0.4f), Vector3.zero);
        var wood = Solid("M_WK_Day_Chopstick", new Color(0.72f, 0.56f, 0.36f));
        var first = Box("Chopstick A", cup.transform, new Vector3(0.006f, 0.097f, 0.01f), new Vector3(0.0045f, 0.0045f, 0.2f), wood);
        first.transform.localRotation = Quaternion.Euler(0f, 62f, 0f);
        var second = Box("Chopstick B", cup.transform, new Vector3(-0.004f, 0.097f, -0.008f), new Vector3(0.0045f, 0.0045f, 0.2f), wood);
        second.transform.localRotation = Quaternion.Euler(0f, 68f, 0f);
        return cup;
    }

    /// <summary>The outline of a ring (a bagel half when turned round the axis): a circle of the given tube radius at the
    /// given distance from the axis, flattened by squash.</summary>
    private static Vector2[] Ring(float distance, float tube, float squash, int points)
    {
        var profile = new Vector2[points];
        for (int i = 0; i < points; i++)
        {
            float angle = Mathf.PI * 2f * i / points;
            profile[i] = new Vector2(distance + tube * Mathf.Cos(angle), tube * squash * Mathf.Sin(angle));
        }
        return profile;
    }

    /// <summary>Turns an outline (x = distance from the axis, y = height) round the Y axis. The outline runs upward on the
    /// outside (a closed one runs counter-clockwise). Every face has its own corners, so the shading is flat.</summary>
    private static Mesh Lathe(Vector2[] profile, int segments, bool closed)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        int spans = closed ? profile.Length : profile.Length - 1;
        for (int s = 0; s < segments; s++)
        {
            float a0 = Mathf.PI * 2f * s / segments, a1 = Mathf.PI * 2f * (s + 1) / segments;
            for (int i = 0; i < spans; i++)
            {
                var low = profile[i];
                var high = profile[(i + 1) % profile.Length];
                Vector3 v00 = Around(low, a0), v01 = Around(low, a1), v10 = Around(high, a0), v11 = Around(high, a1);
                Triangle(vertices, triangles, v00, v10, v11);
                Triangle(vertices, triangles, v00, v11, v01);
            }
        }
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Vector3 Around(Vector2 point, float angle)
    {
        return new Vector3(point.x * Mathf.Cos(angle), point.y, point.x * Mathf.Sin(angle));
    }

    private static void Triangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
    {
        if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-16f) return; // a point on the axis: no face
        triangles.Add(vertices.Count); vertices.Add(a);
        triangles.Add(vertices.Count); vertices.Add(b);
        triangles.Add(vertices.Count); vertices.Add(c);
    }

    private static readonly Dictionary<string, Mesh> savedMeshes = new Dictionary<string, Mesh>();

    /// <summary>Stores a mesh made here as an asset, so the saved scene keeps it. mesh == null: the one stored under that name in this build.</summary>
    private static Mesh SaveMesh(string name, Mesh mesh)
    {
        if (mesh == null) return savedMeshes.ContainsKey(name) ? savedMeshes[name] : null;
        string path = Folder + "/Meshes/" + name + ".asset";
        var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (stored == null)
        {
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            stored = mesh;
        }
        else
        {
            // Same file, new shape: scene references to it stay valid.
            stored.Clear();
            stored.SetVertices(mesh.vertices);
            stored.SetTriangles(mesh.triangles, 0);
            stored.RecalculateNormals();
            stored.RecalculateBounds();
            EditorUtility.SetDirty(stored);
            Object.DestroyImmediate(mesh);
        }
        savedMeshes[name] = stored;
        return stored;
    }

    // ---------------------------------------------------------------- Emilia's encouragement notes (user 2026-11-16)

    /// <summary>Five pink notes, hidden until a stamp is wrong, and the place where every post-it that has been read
    /// piles up (theirs too): the front left corner of the desk. The words get more worried from the first to the fifth
    /// (Characters/prop/week/images/images.json).</summary>
    private static void BuildEncouragement(WeekGame game, Transform parent)
    {
        var origin = OnDesk(ReadPilePlace, 0.0015f);
        var pile = new GameObject("ReadPile");
        pile.transform.SetParent(parent, false);
        pile.transform.SetPositionAndRotation(origin, Quaternion.identity);
        game.readPile = pile.transform;
        game.readPileStep = ReadPileStep;
        // The rows run along the desk's front edge (level on the screen); each note is turned a little towards the
        // seat. Facing the seat squarely, a row ran away from the player and read as one strip.
        float towardSeat = Facing(origin + new Vector3(-ReadPileStep.x * 4f, 0f, 0f)).eulerAngles.y;
        if (towardSeat > 180f) towardSeat -= 360f;
        game.noteTurn = towardSeat * 0.2f;
        game.encourageNotes = new Transform[5];
        for (int i = 0; i < game.encourageNotes.Length; i++)
        {
            var note = Flat("Encourage" + (i + 1), parent, Picture("T_WK_Sticky_Enc" + (i + 1)), NoteSize, NoteSize, WeekTargetKind.EncourageNote,
                origin + new Vector3(-ReadPileStep.x * i, ReadPileStep.y * i, 0f), Quaternion.Euler(0f, game.noteTurn, 0f));
            note.GetComponent<WeekGameTarget>().index = i;
            note.gameObject.SetActive(false);
            game.encourageNotes[i] = note;
        }
        report.AppendLine("read pile from " + origin.ToString("F3") + ", note turn " + game.noteTurn.ToString("F1"));
    }

    // ---------------------------------------------------------------- click boxes on team things, phone place, lamp

    private static void BuildHitBoxes(WeekGame game, UnityEngine.SceneManagement.Scene scene, Transform parent)
    {
        // The cup is 15 cm across at its lid (it was made bigger after this box was 11 cm: clicks on its rim missed).
        // The note that hangs on it is clicked first where both are under the pointer (WeekGame.ClickDesk).
        game.hitCup = HitBox("HitCup", parent, WeekTargetKind.Cup, game.coffeeCup, new Vector3(0.15f, 0.2f, 0.15f), new Vector3(0f, 0.1f, 0f));
        game.hitCrane = HitBox("HitCrane", parent, WeekTargetKind.Crane, game.paperCrane, new Vector3(0.22f, 0.16f, 0.2f), new Vector3(0f, 0.06f, 0f));
        // Team things that can be held up and looked at (user 2026-11-16): the red clock and the pen beside it. Only a
        // click box of ours is added; the things themselves are moved while they are looked at and put back.
        game.clockThing = game.clock != null && game.clock.hourHand != null ? game.clock.hourHand.parent : null;
        ThingBox("HitClock", parent, WeekTargetKind.Clock, game.clockThing);
        var pen = FindInScene(scene, "S10Basket/Pens_518/Tube002");
        game.penThing = pen != null ? pen.transform : null;
        ThingBox("HitPen", parent, WeekTargetKind.Pen, game.penThing);
        var spot = new GameObject("PhoneSpot");
        spot.transform.SetParent(parent, false);
        var phone = game.teamPhone;
        // At the right, beside the day's thing: in the middle of the blotter it stood in front of the pile.
        spot.transform.SetPositionAndRotation(new Vector3(PhonePlace.x, phone != null ? phone.position.y : 0.808f, PhonePlace.z),
            phone != null ? phone.rotation : Quaternion.identity);
        game.phoneSpot = spot.transform;
        var hit = new GameObject("HitPhone");
        hit.transform.SetParent(parent, false);
        hit.transform.position = spot.transform.position + Vector3.up * 0.03f;
        hit.AddComponent<BoxCollider>().size = new Vector3(0.135f, 0.08f, 0.29f); // the phone and a centimetre around it
        hit.AddComponent<WeekGameTarget>().kind = WeekTargetKind.Phone;
        game.cupMouthLocal = CupMouth(game.coffeeCup);
    }

    /// <summary>Which side of the cup its lid's drinking hole is on (the part of the mesh with the "Hole" material), as
    /// a direction in the cup's own axes: the sip turns that side to the mouth. The mesh is only read.</summary>
    private static Vector3 CupMouth(GameObject cup)
    {
        if (cup == null) return Vector3.forward;
        foreach (var renderer in cup.GetComponentsInChildren<MeshRenderer>(true))
        {
            var filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;
            var mesh = filter.sharedMesh;
            var materials = renderer.sharedMaterials;
            var vertices = mesh.vertices;
            for (int s = 0; s < mesh.subMeshCount && s < materials.Length; s++)
            {
                if (materials[s] == null || !materials[s].name.Contains("Hole")) continue;
                var triangles = mesh.GetTriangles(s);
                if (triangles.Length == 0) continue;
                var sum = Vector3.zero;
                foreach (int index in triangles) sum += vertices[index];
                // From the cup's own axes: the hole's middle, seen from the cup's axis.
                var local = cup.transform.InverseTransformPoint(renderer.transform.TransformPoint(sum / triangles.Length));
                local.y = 0f;
                if (local.sqrMagnitude < 1e-8f) continue;
                report.AppendLine("cup: the lid's drinking hole is on the cup's own " + local.normalized.ToString("F2") + " side");
                return local.normalized;
            }
        }
        report.AppendLine("  the cup's drinking hole was not found (no material named ...Hole): the sip turns the cup's +Z to the mouth");
        return Vector3.forward;
    }

    /// <summary>A click box of ours around a team thing: along the thing's own axes when it is one mesh (a pen lying
    /// askew), around everything drawn in it otherwise. A little generous, these things are small.</summary>
    private static void ThingBox(string name, Transform parent, WeekTargetKind kind, Transform target)
    {
        if (target == null) { report.AppendLine("  no target for " + name); return; }
        var renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { report.AppendLine("  nothing drawn in " + name); return; }
        var hit = new GameObject(name);
        hit.transform.SetParent(parent, false);
        var box = hit.AddComponent<BoxCollider>();
        var filters = target.GetComponentsInChildren<MeshFilter>();
        if (filters.Length == 1 && filters[0].sharedMesh != null)
        {
            var own = filters[0].transform;
            var local = filters[0].sharedMesh.bounds;
            var scale = own.lossyScale;
            hit.transform.SetPositionAndRotation(own.TransformPoint(local.center), own.rotation);
            box.size = new Vector3(Mathf.Abs(local.size.x * scale.x), Mathf.Abs(local.size.y * scale.y), Mathf.Abs(local.size.z * scale.z)) +
                new Vector3(0.02f, 0.02f, 0.02f);
        }
        else
        {
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            hit.transform.position = bounds.center;
            box.size = bounds.size + new Vector3(0.012f, 0.012f, 0.012f);
        }
        hit.AddComponent<WeekGameTarget>().kind = kind;
        report.AppendLine(name + " at " + hit.transform.position.ToString("F3") + " size " + box.size.ToString("F3"));
    }

    private static Transform HitBox(string name, Transform parent, WeekTargetKind kind, GameObject target, Vector3 size, Vector3 offset)
    {
        if (target == null) { report.AppendLine("  no target for " + name); return null; }
        var hit = new GameObject(name);
        hit.transform.SetParent(parent, false);
        hit.transform.position = target.transform.position + offset;
        hit.AddComponent<BoxCollider>().size = size;
        hit.AddComponent<WeekGameTarget>().kind = kind;
        return hit.transform;
    }

    private static void BuildLamp(WeekGame game, Transform parent)
    {
        // The desk already has a lamp (team art). Ours is only the light it gives and a box to click.
        Renderer lamp = null;
        float best = float.MaxValue;
        var near = new Vector3(-2.75f, 1.05f, 2.75f);
        foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            string lower = renderer.name.ToLowerInvariant();
            Transform t = renderer.transform;
            bool named = lower.Contains("lamp");
            while (!named && t.parent != null) { t = t.parent; named = t.name.ToLowerInvariant().Contains("lamp"); }
            if (!named) continue;
            float distance = (renderer.bounds.center - near).sqrMagnitude;
            if (distance < best) { best = distance; lamp = renderer; }
        }
        var head = lamp != null ? new Vector3(lamp.bounds.center.x, lamp.bounds.max.y - 0.06f, lamp.bounds.center.z) : near;
        if (lamp != null) report.AppendLine("lamp: " + lamp.name + " bounds " + lamp.bounds.center.ToString("F3") + " size " + lamp.bounds.size.ToString("F3"));
        else report.AppendLine("  no lamp found near the desk: light placed at a default spot");

        // The bulb (user 2026-11-16): the team's lamp has a yellow ball in its shade that is only a colour, so nothing
        // on the lamp changed when it was switched on. A sphere of ours (made in Blender,
        // ImPossible-Characters/tools/week/wk_lamp_bulb.py) sits over that ball and is what lights up. The team's
        // lamp itself is not changed.
        Vector3 bulbAt, bulbAxis;
        float bulbDiameter;
        bool ball = BulbPlace(lamp, out bulbAt, out bulbAxis, out bulbDiameter);
        if (!ball) { bulbAt = head; bulbAxis = Vector3.down; bulbDiameter = 0.124f; report.AppendLine("  the lamp's yellow ball was not found: the bulb goes to a default spot"); }
        var bulbMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/Meshes/SM_WK_LampBulb.fbx");
        if (bulbMesh == null) report.AppendLine("  missing mesh: SM_WK_LampBulb.fbx (run tools/week/wk_lamp_bulb.py and copy it to Week/Meshes)");
        else
        {
            var bulb = new GameObject("LampBulb");
            bulb.transform.SetParent(parent, false);
            bulb.transform.position = bulbAt;
            // An Ico sphere (user 2026-11-16): its corners lie on the sphere, so it is sized by them, and one corner
            // points out of the shade.
            float corner = 0.0001f;
            foreach (var vertex in bulbMesh.vertices) corner = Mathf.Max(corner, (vertex - bulbMesh.bounds.center).magnitude);
            bulb.transform.localScale = Vector3.one * (bulbDiameter * 0.5f / corner);
            bulb.transform.rotation = Quaternion.FromToRotation(Vector3.up, bulbAxis);
            bulb.AddComponent<MeshFilter>().sharedMesh = bulbMesh;
            var bulbRenderer = bulb.AddComponent<MeshRenderer>();
            // Off: dull grey glass (a lighter one read as lit in the afternoon sun, Play test 2026-11-16).
            // 0.56 grey still looked like a small amber light in the room's warm light, so it is darker than real glass.
            game.lampBulbOff = ColourMaterial("M_WK_LampBulb_Off", new Color(0.40f, 0.39f, 0.36f), 0.35f, 0f);
            // On: seen only by its own glow. A dark base with no highlights, so the small light in front of it does not
            // paint a hot spot on it and the whole ball is one even warm colour.
            game.lampBulbOn = ColourMaterial("M_WK_LampBulb_On", new Color(0.02f, 0.02f, 0.02f), 0f, 0f);
            game.lampBulbOn.SetFloat("_SpecularHighlights", 0f);
            game.lampBulbOn.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            game.lampBulbOn.SetFloat("_EnvironmentReflections", 0f);
            game.lampBulbOn.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            game.lampBulbOn.EnableKeyword("_EMISSION");
            game.lampBulbOn.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.3f) * 3.2f);
            game.lampBulbOn.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(game.lampBulbOn);
            bulbRenderer.sharedMaterial = game.lampBulbOff;
            bulbRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // the lamp's own light starts inside it
            game.lampBulb = bulbRenderer;
            var glow = new GameObject("LampBulbLight");
            glow.transform.SetParent(parent, false);
            glow.transform.position = bulbAt + bulbAxis * (bulbDiameter * 0.5f + 0.01f);
            var glowLight = glow.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = new Color(1f, 0.7f, 0.38f);
            glowLight.intensity = 0.4f; // 1.2 burned the inside of the shade white (Play test 2026-11-16)
            glowLight.range = 0.5f;
            glowLight.shadows = LightShadows.None;
            glowLight.enabled = false;
            game.lampBulbLight = glowLight;
            report.AppendLine("lamp bulb at " + bulbAt.ToString("F3") + " diameter " + bulbDiameter.ToString("F3") + " axis " + bulbAxis.ToString("F2"));
        }

        var lightObject = new GameObject("LampLight");
        lightObject.transform.SetParent(parent, false);
        // The lamp's light starts at the bulb, in the shade's opening. From the top of the lamp it lit the outside of
        // the shade white, which is part of why the lamp looked wrong when on (user 2026-11-16).
        var lightFrom = ball ? bulbAt + bulbAxis * (bulbDiameter * 0.5f + 0.02f) : head;
        lightObject.transform.position = lightFrom;
        lightObject.transform.rotation = Quaternion.LookRotation((game.pileRoot.position + new Vector3(0f, 0.05f, 0.05f)) - lightFrom);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = new Color(1f, 0.82f, 0.56f);
        light.intensity = 14f; // 60 burned out the letter held up on Friday (Play test 2026-11-15)
        light.range = 3.2f;
        light.spotAngle = 86f;
        light.innerSpotAngle = 40f;
        light.shadows = LightShadows.Soft;
        light.enabled = false;
        game.lampLight = light;

        var readingObject = new GameObject("ReadingLight");
        readingObject.transform.SetParent(parent, false);
        readingObject.transform.position = game.viewCamera.transform.position + new Vector3(-0.35f, 0.05f, -0.1f);
        var reading = readingObject.AddComponent<Light>();
        reading.type = LightType.Point;
        reading.color = new Color(1f, 0.84f, 0.62f);
        reading.intensity = 0.9f;
        reading.range = 1.6f;
        reading.shadows = LightShadows.None;
        reading.enabled = false;
        game.readingLight = reading;

        var hit = new GameObject("HitLamp");
        hit.transform.SetParent(parent, false);
        if (lamp != null)
        {
            hit.transform.position = lamp.bounds.center;
            hit.AddComponent<BoxCollider>().size = lamp.bounds.size;
        }
        else
        {
            hit.transform.position = near;
            hit.AddComponent<BoxCollider>().size = new Vector3(0.3f, 0.5f, 0.3f);
        }
        hit.AddComponent<WeekGameTarget>().kind = WeekTargetKind.Lamp;
    }

    /// <summary>The yellow ball in the team's lamp (the part of its mesh with the yellow material): where it is, which
    /// way the shade opens (the ball is open at the back, so its faces add up to that direction) and how large a
    /// sphere must be to go just over it. The mesh is only read.</summary>
    private static bool BulbPlace(Renderer lamp, out Vector3 centre, out Vector3 axis, out float diameter)
    {
        centre = Vector3.zero;
        axis = Vector3.down;
        diameter = 0.124f;
        var filter = lamp != null ? lamp.GetComponent<MeshFilter>() : null;
        if (filter == null || filter.sharedMesh == null) return false;
        var mesh = filter.sharedMesh;
        var materials = lamp.sharedMaterials;
        var vertices = mesh.vertices;
        for (int s = 0; s < mesh.subMeshCount && s < materials.Length; s++)
        {
            if (materials[s] == null || !materials[s].name.Contains("FFEB3B")) continue;
            var triangles = mesh.GetTriangles(s);
            if (triangles.Length < 3) continue;
            var own = lamp.transform;
            var bounds = new Bounds(own.TransformPoint(vertices[triangles[0]]), Vector3.zero);
            var sum = Vector3.zero;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = own.TransformPoint(vertices[triangles[i]]);
                var b = own.TransformPoint(vertices[triangles[i + 1]]);
                var c = own.TransformPoint(vertices[triangles[i + 2]]);
                bounds.Encapsulate(a); bounds.Encapsulate(b); bounds.Encapsulate(c);
                sum += Vector3.Cross(b - a, c - a);
            }
            centre = bounds.center;
            axis = sum.sqrMagnitude > 1e-10f ? sum.normalized : Vector3.down;
            // Across its corners. The Ico sphere's flat faces lie 6.6 % inside them (docs/checks/ingame/week_lamp_bulb.json,
            // face_to_corner_ratio 0.9342), so it is that much larger than the ball it has to cover, and a little more.
            diameter = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)) / 0.9342f + 0.006f;
            return true;
        }
        return false;
    }

    private static void BuildSound(WeekGame game, Transform parent)
    {
        game.sfxSource = Source("Sfx", parent, 1f);
        game.voiceSource = Source("Voices", parent, 0.35f);
        var filter = game.voiceSource.gameObject.AddComponent<AudioLowPassFilter>();
        filter.cutoffFrequency = 3400f; // across the room
        game.loopSource = Source("Loop", parent, 0.6f);
        game.buzzSource = Source("Buzz", parent, 0.7f);
    }

    private static AudioSource Source(string name, Transform parent, float volume)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = volume;
        return source;
    }
}
