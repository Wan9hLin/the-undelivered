// Puts InGameFlowBridge into the open scene and fills its references by name (PostOffice_animate4: the copy of
// PostOffice_animate3 that joins V01, Anim01 and V02 into the team's Chapter 1 flow, user 2026-11-14).
// The scene must already hold the three sequences as V01GameBuild / Anim01GameBuild / V02GameBuild leave them:
// roots "V01", "Anim01", "V02" (off), directors "Timeline_V01", "Timeline_Anim01", "Timeline_V02", canvases "V01_Text",
// "V02_Text" (Anim01's is under its root). Nothing of the team's is changed; the scene is left unsaved for the caller.
using System.Text;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public static class InGameFlowSetup
{
    const string RootName = "InGameFlow";

    public const string SOURCE = "Assets/Scenes/PostOffice_animate3.unity", FLOW = "Assets/Scenes/PostOffice_animate4.unity";

    [MenuItem("Tools/InGameAnimation/Flow: add the bridge to the open scene")]
    public static void RunMenu() { Debug.Log(Run()); }

    /// <summary>animate4 again = animate3 as it is on disk + the bridge. Run this after V01GameBuild, Anim01GameBuild or
    /// V02GameBuild rebuilt a sequence in animate3: both scenes play the same three Timeline assets, a rebuild makes new
    /// tracks, and animate4's own directors would keep bindings to tracks that are gone. animate4 holds nothing else of
    /// its own (11-14), so the file is copied over it (its .meta, so its GUID, stays) and the bridge is put back.</summary>
    public static string FromAnimate3()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "busy: playing " + EditorApplication.isPlaying + ", compiling " + EditorApplication.isCompiling;
        if (SceneManager.GetActiveScene().isDirty) return "the open scene has unsaved changes: tell the user first";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SOURCE) == null) return "missing " + SOURCE;
        EditorSceneManager.OpenScene(SOURCE, OpenSceneMode.Single);     // animate4 is not the open scene while its file changes
        string root = System.IO.Path.GetDirectoryName(Application.dataPath);
        System.IO.File.Copy(System.IO.Path.Combine(root, SOURCE), System.IO.Path.Combine(root, FLOW), true);
        AssetDatabase.ImportAsset(FLOW, ImportAssetOptions.ForceUpdate);
        var scene = EditorSceneManager.OpenScene(FLOW, OpenSceneMode.Single);
        string log = Run();
        bool saved = EditorSceneManager.SaveScene(scene);
        return "copied " + SOURCE + " over " + FLOW + " (GUID " + AssetDatabase.AssetPathToGUID(FLOW) + ")\n" + log + "saved " + saved + ", dirty " + scene.isDirty;
    }

    public const string FULL = "Assets/Scenes/PostOffice_FULL.unity";

    [MenuItem("Tools/InGameAnimation/Flow: make PostOffice_FULL (animate4 + the week)")]
    public static void FullMenu() { Debug.Log(Full()); }

    /// <summary>PostOffice_FULL (user 2026-11-17: one scene that plays the whole thing from the start) = animate4 as it is
    /// on disk + the Week chat's "Review Week" game (root WeekGame), with the team's Editor Play start left at the
    /// beginning. Run it after FromAnimate3() or after the Week chat changed WeekGameSetup. The file is copied over FULL
    /// (its .meta, so its GUID, stays). The week is built by calling WeekGameSetup's own steps in the order its Build()
    /// uses (Build() itself only works on PostOffice_gameOnly and sets Play to start at the week); no Week file is
    /// changed, so if WeekGameSetup.Build() gains or renames a step this list must follow it.</summary>
    public static string Full()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "busy: playing " + EditorApplication.isPlaying + ", compiling " + EditorApplication.isCompiling;
        if (SceneManager.GetActiveScene().isDirty) return "the open scene has unsaved changes: tell the user first";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(FLOW) == null) return "missing " + FLOW;
        EditorSceneManager.OpenScene(FLOW, OpenSceneMode.Single);       // FULL is not the open scene while its file changes
        string root = System.IO.Path.GetDirectoryName(Application.dataPath);
        System.IO.File.Copy(System.IO.Path.Combine(root, FLOW), System.IO.Path.Combine(root, FULL), true);
        AssetDatabase.ImportAsset(FULL, ImportAssetOptions.ForceUpdate);
        var scene = EditorSceneManager.OpenScene(FULL, OpenSceneMode.Single);
        var sb = new StringBuilder("copied " + FLOW + " over " + FULL + " (GUID " + AssetDatabase.AssetPathToGUID(FULL) + ")\n");

        var chapter = Object.FindFirstObjectByType<PostOfficeChapterOneController>(FindObjectsInactive.Include);
        if (chapter == null || chapter.opening == null) return sb + "the team's chapter controller or opening is missing";
        var opening = chapter.opening;
        var teamWeek = chapter.GetComponent<PostOfficeWeekController>();
        if (teamWeek == null) return sb + "the team's week controller is missing";
        chapter.editorPlayStart = PostOfficeChapterOneController.EditorPlayStartPoint.FromBeginning;
        EditorUtility.SetDirty(chapter);

        var T = typeof(WeekGameSetup);
        const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var report = new StringBuilder();
        try
        {
            T.GetField("report", BF).SetValue(null, report);
            Step(T, "ImportPictures");
            var old = Root(scene, "WeekGame");
            if (old != null) Object.DestroyImmediate(old);
            var weekRoot = new GameObject("WeekGame");
            var game = weekRoot.AddComponent<WeekGame>();
            game.chapter = chapter; game.opening = opening; game.teamWeek = teamWeek;
            game.environment = chapter.GetComponent<PostOfficeWeekEnvironment>();
            game.teamAudio = Object.FindFirstObjectByType<PostOfficeChapterOneAudio>(FindObjectsInactive.Include);
            game.clock = Object.FindFirstObjectByType<S1TimePassage>(FindObjectsInactive.Include);
            game.viewCamera = opening.deskCamera != null ? opening.deskCamera : Camera.main;
            T.GetField("seat", BF).SetValue(null, chapter.seatPose != null ? chapter.seatPose.position : game.viewCamera.transform.position);
            game.teamPhone = teamWeek.phone; game.windowRain = teamWeek.windowRain;
            game.coffeeCup = opening.coffeeCup; game.paperCrane = opening.craneOnTable;
            foreach (var target in Object.FindObjectsByType<S1WorldTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (target.kind == S1TargetKind.Stamp) game.stamps[(int)target.category] = target.transform;
                else if (target.kind == S1TargetKind.Basket) game.baskets[(int)target.category] = target.GetComponent<Collider>();
            }
            var arms = (GameObject)Step(T, "FindInScene", scene, "InGameAnimation/BodhiArms");
            game.hideDuringWeek = arms != null ? new[] { arms } : new GameObject[0];
            var props = new GameObject("Props");
            props.transform.SetParent(weekRoot.transform, false);
            game.propsRoot = props;
            Step(T, "BuildLetterAndPile", game, opening, props.transform);
            Step(T, "BuildCounter", game, opening, props.transform);
            Step(T, "BuildPaper", game, opening, props.transform);
            Step(T, "BuildBasket", game, scene, props.transform);
            Step(T, "BuildDayThings", game, props.transform);
            Step(T, "BuildEncouragement", game, props.transform);
            Step(T, "BuildHitBoxes", game, scene, props.transform);
            Step(T, "BuildLamp", game, props.transform);
            Step(T, "BuildSound", game, weekRoot.transform);
            Step(T, "AssignPictures", game);
            Step(T, "AssignSound", game);
            Step(T, "CheckReferences", game);
            EditorUtility.SetDirty(game);
        }
        catch (System.Exception e)
        {
            var inner = e is System.Reflection.TargetInvocationException && e.InnerException != null ? e.InnerException : e;
            return sb + "week NOT built, scene left unsaved: " + inner.GetType().Name + ": " + inner.Message + "\n" + report;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        return sb + "Play starts " + chapter.editorPlayStart + "\nweek:\n" + report + "saved " + saved + ", dirty " + scene.isDirty;
    }

    static object Step(System.Type type, string name, params object[] args)
    {
        var m = type.GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        if (m == null) throw new System.MissingMethodException("WeekGameSetup." + name + " is gone: follow WeekGameSetup.Build()");
        return m.Invoke(null, args);
    }

    public static string Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine("scene " + scene.path);
        var go = Root(scene, RootName);
        if (go == null) { go = new GameObject(RootName); SceneManager.MoveGameObjectToScene(go, scene); }
        var bridge = go.GetComponent<InGameFlowBridge>();
        if (bridge == null) bridge = go.AddComponent<InGameFlowBridge>();

        bridge.opening = Object.FindFirstObjectByType<S1OpeningController>(FindObjectsInactive.Include);
        bridge.chapter = Object.FindFirstObjectByType<PostOfficeChapterOneController>(FindObjectsInactive.Include);
        bridge.evening = Object.FindFirstObjectByType<PostOfficeS02Controller>(FindObjectsInactive.Include);
        sb.AppendLine("opening " + Name(bridge.opening) + ", chapter " + Name(bridge.chapter) + ", evening " + Name(bridge.evening));

        var passage = Object.FindFirstObjectByType<S1TimePassage>(FindObjectsInactive.Include);
        var tick = Object.FindFirstObjectByType<V02ClockTick>(FindObjectsInactive.Include);
        bridge.clockHands = new[] { passage != null ? passage.hourHand : null, passage != null ? passage.minuteHand : null, tick != null ? tick.hand : null };
        sb.AppendLine("clock hands " + Name(bridge.clockHands[0]) + ", " + Name(bridge.clockHands[1]) + ", " + Name(bridge.clockHands[2]));

        bridge.v01 = Make(scene, "V01", "V01_Text", new[] { "V01_Text/Step", "V01_Text/Note" }, sb);
        bridge.anim01 = Make(scene, "Anim01", null, new[] { "Anim01/Anim01_Text/ShotLabel" }, sb);
        bridge.v02 = Make(scene, "V02", "V02_Text", new[] { "V02_Text/Step", "V02_Text/Note" }, sb);
        bridge.keepCanvases = new[] { "Development Video Skip" };
        if (scene.path == FLOW) sb.Append(UseOurCup(scene, bridge));
        bridge.deskProps = new[] { bridge.opening != null ? bridge.opening.coffeeCup : null, bridge.opening != null ? bridge.opening.craneOnTable : null };
        sb.AppendLine("desk props not drawn while ours plays: " + Name(bridge.deskProps[0]) + ", " + Name(bridge.deskProps[1]));

        EditorUtility.SetDirty(bridge);
        EditorSceneManager.MarkSceneDirty(scene);
        return sb.ToString();
    }

    public const string TEAM_CUP = "Emilia Coffee Cup", OUR_CUP = "Bodhi Coffee To-Go Cup";

    /// <summary>The flow scene only (user 11-14 13:36: "we use our new to-go cup; delete the Emilia Coffee Cup object in the
    /// scene"). The team's cup object is removed and a still copy of our takeaway cup (Anim01's PR_Cup_Bodhi, where Anim01
    /// leaves it) takes its place under the same parent, switched off as the team's was, and becomes the opening
    /// controller's coffeeCup: the team's flow switches it on after V01 and hides it in the evening as it did its own.
    /// V02's list of things to hide gets it in place of the team's cup.</summary>
    static string UseOurCup(Scene scene, InGameFlowBridge bridge)
    {
        var op = bridge.opening; if (op == null) return "cup: no opening controller\n";
        var src = bridge.anim01 != null && bridge.anim01.root != null ? bridge.anim01.root.transform.Find("Props/PR_Cup_Bodhi") : null;
        if (src == null) return "cup: Anim01/Props/PR_Cup_Bodhi not found, the team's cup stays\n";
        var team = op.coffeeCup; if (team != null && team.name == OUR_CUP) return "cup: already ours\n";
        Transform parent = team != null ? team.transform.parent : op.transform; bool wasOn = team != null && team.activeSelf;
        var cup = Object.Instantiate(src.gameObject); cup.name = OUR_CUP;
        cup.transform.SetParent(parent, false);
        cup.transform.position = Anim01GameBuild.CupPos(Anim01GameBuild.END); cup.transform.rotation = Quaternion.Euler(0f, Anim01GameBuild.CupYaw(Anim01GameBuild.END), 0f);
        var ls = parent != null ? parent.lossyScale : Vector3.one; var want = src.lossyScale;
        cup.transform.localScale = new Vector3(want.x / ls.x, want.y / ls.y, want.z / ls.z);
        if (team != null) cup.transform.SetSiblingIndex(team.transform.GetSiblingIndex());
        cup.SetActive(wasOn);
        int relinked = 0;
        foreach (var look in Object.FindObjectsByType<V01Look>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (look.hide == null) continue;
            for (int i = 0; i < look.hide.Length; i++) if (team != null && look.hide[i] == team) { look.hide[i] = cup; relinked++; EditorUtility.SetDirty(look); }
        }
        op.coffeeCup = cup; EditorUtility.SetDirty(op);
        string removed = "none to remove";
        if (team != null) { removed = "removed " + team.name; Object.DestroyImmediate(team); }
        return "cup: " + removed + "; " + OUR_CUP + " under " + Name(parent) + " at " + cup.transform.position.ToString("F3") + " yaw " + cup.transform.eulerAngles.y.ToString("F1") + ", active " + cup.activeSelf + ", hide lists relinked " + relinked + "\n";
    }

    static InGameFlowBridge.Sequence Make(Scene scene, string id, string text, string[] review, StringBuilder sb)
    {
        var s = new InGameFlowBridge.Sequence { id = id };
        s.root = Root(scene, id);
        var timeline = Root(scene, "Timeline_" + id);
        s.director = timeline != null ? timeline.GetComponent<PlayableDirector>() : null;
        s.text = text != null ? Root(scene, text) : null;
        var cam = s.root != null ? s.root.transform.Find(id + "_Camera") : null;
        s.camera = cam != null ? cam.GetComponent<Camera>() : null;
        s.reviewOnly = new GameObject[review.Length];
        for (int i = 0; i < review.Length; i++)
        {
            int cut = review[i].IndexOf('/');
            var r = Root(scene, review[i].Substring(0, cut));
            var t = r != null ? r.transform.Find(review[i].Substring(cut + 1)) : null;
            s.reviewOnly[i] = t != null ? t.gameObject : null;
            if (t == null) sb.AppendLine("  MISSING " + review[i]);
        }
        sb.AppendLine(id + ": root " + Name(s.root) + (s.root != null && s.root.activeSelf ? " (ON: should be off)" : "") + ", director " + Name(s.director)
            + (s.director != null ? " " + s.director.duration.ToString("F2") + " s, playOnAwake " + s.director.playOnAwake : "")
            + ", text " + Name(s.text) + ", camera " + Name(s.camera) + ", review labels " + review.Length);
        return s;
    }

    static GameObject Root(Scene scene, string name)
    {
        foreach (var r in scene.GetRootGameObjects()) if (r.name == name) return r;
        return null;
    }

    static string Name(Object o) { return o != null ? o.name : "MISSING"; }
}
