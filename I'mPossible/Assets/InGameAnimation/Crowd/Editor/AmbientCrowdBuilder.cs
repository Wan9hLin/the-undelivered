using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ImPossible.Crowd.EditorTools
{
    [CustomEditor(typeof(AmbientCrowd))]
    public sealed class AmbientCrowdEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var crowd = (AmbientCrowd)target;
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Build (docs/29)", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("1. Build Crowd Animator")) Debug.Log(AmbientCrowdBuilder.BuildAnimator());
                if (GUILayout.Button("2. Bake Crowd NavMesh")) Debug.Log(AmbientCrowdBuilder.BakeNavMesh(crowd));
                if (GUILayout.Button("3. Place People (replaces every child)")) Debug.Log(AmbientCrowdBuilder.PlacePeople(crowd));
            }
            if (Application.isPlaying)
            {
                EditorGUILayout.Space(4f);
                EditorGUILayout.HelpBox(AmbientCrowdBuilder.LiveReport(crowd), MessageType.None);
            }
        }
    }

    /// <summary>
    /// Builds the ambient crowd of Ch2 (docs/29): the shared Animator controller (feminine Synty clips, a masculine override),
    /// the crowd NavMesh (sidewalks, bridge and stairs, without the tram road) and the 36 colour variants in their zones.
    /// Every step can be run again; Place People replaces every child of the crowd object.
    /// </summary>
    public static class AmbientCrowdBuilder
    {
        public const string CrowdRoot = "Assets/InGameAnimation/Crowd";
        public const string AnimFolder = CrowdRoot + "/Animations";
        public const string NavFolder = CrowdRoot + "/NavMesh";
        public const string ControllerPath = AnimFolder + "/AC_AmbientCrowd.controller";
        public const string MascPath = AnimFolder + "/AOC_AmbientCrowd_Masc.overrideController";
        public const string ClipRoot = "Assets/InGameAnimation/Characters/NPCs/_Shared/Animations/Synty";
        public const string NpcRoot = "Assets/InGameAnimation/Characters/NPCs";

        // Speed (agent speed over the walk clip's ground speed) at which the run clip takes over. Only kids run, and
        // Noa's run clip covers 1.45 times the ground of its walk clip.
        const float RunThreshold = 1.45f;
        const float KidRunPlayback = 1.45f;
        const float MinOriginalDistance = 20f;

        // Animator state, clip (folder/file without _Femn or _Masc), then: "" back to Locomotion, "-" stays (a held
        // pose, left by the script), or the next state.
        static readonly (string state, string clip, string next)[] Actions =
        {
            ("Solo_LookL", "Idles/A_POLY_IDL_Look_L", ""),
            ("Solo_LookR", "Idles/A_POLY_IDL_Look_R", ""),
            ("Solo_CheckWatch", "Idles/A_POLY_IDL_CheckWatch", ""),
            ("Solo_WeightShift", "Idles/A_POLY_IDL_WeightShift_L", ""),
            ("Solo_Yawn", "Idles/A_POLY_IDL_Yawn", ""),
            ("Solo_Stretch", "Idles/A_POLY_IDL_Stretch_Arms", ""),
            ("Solo_FootTap", "Idles/A_POLY_IDL_Bored_FootTap", ""),
            ("Solo_SwingArms", "Idles/A_POLY_IDL_Bored_SwingArms", ""),
            ("Talk_Point", "Idles/A_POLY_IDL_PointHand_Index_R", ""),
            ("Talk_Chin", "Idles/A_POLY_IDL_Thoughtful_R_ChinScratch", ""),
            ("Talk_Shrug", "Emotes/A_POLY_EMOT_Sad_Shrug", ""),
            ("Talk_Nodding", "Emotes/A_POLY_EMOT_Happy_Nodding_Confident", ""),
            ("Talk_CalmDown", "Emotes/A_POLY_EMOT_Reproach_CalmDown", ""),
            ("Talk_HeadShake", "Idles/A_POLY_IDL_HeadShake_Small", ""),
            ("Listen_NodSmall", "Idles/A_POLY_IDL_HeadNod_Small", ""),
            ("Listen_NodLarge", "Idles/A_POLY_IDL_HeadNod_Large", ""),
            ("Listen_ArmsEnter", "Idles/A_POLY_IDL_ArmsFolded_Casual_Enter", "Listen_ArmsLoop"),
            ("Listen_ArmsLoop", "Idles/A_POLY_IDL_ArmsFolded_Casual_Loop", "-"),
            ("Listen_ArmsExit", "Idles/A_POLY_IDL_ArmsFolded_Casual_Exit", ""),
            ("Listen_HandsOnHips", "Idles/A_POLY_IDL_HandsOnHips_Base_Loop", "-"),
            ("Greet_Wave", "Emotes/A_POLY_EMOT_Greet_Wave", ""),
            ("Greet_Nod", "Idles/A_POLY_IDL_HeadNod_Greet", ""),
        };
        static readonly string[] LocomotionClips = { "Idles/A_POLY_IDL_Base", "Locomotion/A_Walk_F", "Locomotion/A_Run_F" };

        sealed class BaseInfo
        {
            public bool masc, kid;
            public float walk, run;
            public Vector2 tempo;
        }

        static BaseInfo B(bool masc, bool kid, float walk, float run, float tempoMin = 0.94f, float tempoMax = 1.06f) =>
            new BaseInfo { masc = masc, kid = kid, walk = walk, run = run, tempo = new Vector2(tempoMin, tempoMax) };

        // Clip set by body (the masculine set for the men), and the ground speed (m/s) of that set's walk and run clips
        // measured on each body. The old man walks a little slower.
        static readonly Dictionary<string, BaseInfo> Bases = new Dictionary<string, BaseInfo>
        {
            ["BlueHouseResident"] = B(false, false, 1.33f, 2.09f),
            ["HotelOwner"] = B(false, false, 1.33f, 2.09f),
            ["LaundryOwner"] = B(false, false, 1.33f, 2.09f),
            ["Noa"] = B(false, true, 0.87f, 1.26f, 0.95f, 1.05f),
            ["OfficeWorker_1"] = B(true, false, 1.37f, 2.22f),
            ["OfficeWorker_2"] = B(true, false, 1.31f, 2.14f),
            ["OldMan"] = B(true, false, 1.34f, 2.17f, 0.86f, 0.94f),
            ["StoreOwner"] = B(true, false, 1.35f, 2.21f),
            ["TicketSeller"] = B(true, false, 1.37f, 2.22f), // a man, built on OfficeWorker_1's body
        };

        sealed class ZoneDef
        {
            public string name;
            public bool busy;
            public float floor;
            public Rect[] rects;
            public string[] people;
        }

        static ZoneDef Z(string name, bool busy, float floor, float[][] rects, params string[] people) => new ZoneDef
        {
            name = name, busy = busy, floor = floor, people = people,
            rects = rects.Select(r => Rect.MinMaxRect(r[0], r[2], r[1], r[3])).ToArray()
        };

        static float[] R(float x0, float x1, float z0, float z1) => new[] { x0, x1, z0, z1 };

        // The zones the user marked on the map (2026-11-19): yellow busy, white a few people. Each variant is kept away
        // from its original NPC (laundry, convenience store, hotel, apartment).
        static readonly ZoneDef[] Zones =
        {
            Z("Y1", true, 0.1f, new[] { R(-57.98f, -15.08f, 2.11f, 7.26f) },
                "OldMan_V1", "Noa_V1", "OfficeWorker_1_V1", "OfficeWorker_2_V1", "BlueHouseResident_V1"),
            Z("Y2", true, 0.1f, new[] { R(-15.08f, 14.13f, 2.11f, 11.74f) },
                "HotelOwner_V1", "OldMan_V2", "Noa_V2", "OfficeWorker_1_V2", "OfficeWorker_2_V2", "BlueHouseResident_V2", "TicketSeller_V1"),
            Z("Y3", true, 0.1f, new[] { R(-72.89f, -69.49f, -27.18f, 2.71f) },
                "LaundryOwner_V1", "StoreOwner_V1", "Noa_V3"),
            Z("Y4", true, 0.1f, new[] { R(-63.57f, -53.51f, -22.69f, -3.03f) },
                "LaundryOwner_V2", "StoreOwner_V2", "OldMan_V3", "TicketSeller_V2"),
            Z("Y5", true, 0.1f, new[] { R(-32.27f, 2.06f, -8.45f, -2.47f) },
                "HotelOwner_V2", "Noa_V4", "OfficeWorker_1_V3", "OfficeWorker_2_V3", "BlueHouseResident_V3", "TicketSeller_V3"),
            Z("W1", false, 4.1f, new[] { R(-72.98f, -21.65f, 7.66f, 17.75f) },
                "LaundryOwner_V3", "OldMan_V4", "OfficeWorker_2_V4"),
            Z("W2", false, 0.1f, new[] { R(8.72f, 14.59f, -20.55f, 1.12f) },
                "HotelOwner_V3", "StoreOwner_V3"),
            Z("W3", false, 0.1f, new[] { R(-53.18f, -45.31f, -6.35f, -2.42f), R(-45.78f, -39.63f, -21.67f, -2.42f) },
                "LaundryOwner_V4", "StoreOwner_V4", "BlueHouseResident_V4"),
            Z("W4", false, 0.1f, new[] { R(-22.22f, -14.05f, -38.01f, -9.15f) },
                "HotelOwner_V4", "OfficeWorker_1_V4", "TicketSeller_V4"),
        };

        // ---------------------------------------------------------------- animator

        static AnimationClip LoadClip(string rel, string gender)
        {
            string path = ClipRoot + "/" + rel + "_" + gender + ".fbx";
            string file = System.IO.Path.GetFileNameWithoutExtension(path);
            AnimationClip best = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                    if (best == null || c.name == file) best = c;
            if (best == null) throw new InvalidOperationException("No animation clip in " + path);
            return best;
        }

        public static string BuildAnimator()
        {
            EnsureFolder(AnimFolder);
            var report = new StringBuilder("Crowd animator\n");
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            else ClearController(ctrl);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = ctrl.layers[0].stateMachine;

            var femnToMasc = new Dictionary<AnimationClip, AnimationClip>();
            var loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.name = "Locomotion";
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            float[] thresholds = { 0f, 1f, RunThreshold };
            for (int i = 0; i < LocomotionClips.Length; i++)
            {
                var clip = LoadClip(LocomotionClips[i], "Femn");
                femnToMasc[clip] = LoadClip(LocomotionClips[i], "Masc");
                tree.AddChild(clip, thresholds[i]);
                report.AppendLine($"  Locomotion {thresholds[i]:F2}: {clip.name} {clip.length:F2}s loop={clip.isLooping}");
            }
            loco.writeDefaultValues = true;
            sm.defaultState = loco;

            var states = new Dictionary<string, AnimatorState>();
            int row = 0;
            foreach (var a in Actions)
            {
                var clip = LoadClip(a.clip, "Femn");
                femnToMasc[clip] = LoadClip(a.clip, "Masc");
                var st = sm.AddState(a.state, new Vector3(320f + row / 11 * 260f, row % 11 * 55f, 0f));
                st.motion = clip;
                st.writeDefaultValues = true;
                states[a.state] = st;
                row++;
                report.AppendLine($"  {a.state}: {clip.name} {clip.length:F2}s loop={clip.isLooping}");
            }
            foreach (var a in Actions)
            {
                if (a.next == "-") continue;
                var from = states[a.state];
                var to = a.next == "" ? loco : states[a.next];
                float blend = a.next == "" ? 0.25f : 0.15f;
                float length = ((AnimationClip)from.motion).length;
                var t = from.AddTransition(to);
                t.hasExitTime = true;
                t.exitTime = Mathf.Clamp(1f - blend / Mathf.Max(0.1f, length), 0.5f, 0.98f);
                t.hasFixedDuration = true;
                t.duration = blend;
                t.offset = 0f;
                t.interruptionSource = TransitionInterruptionSource.None;
            }
            var layers = ctrl.layers;
            layers[0].iKPass = true; // head look at the player (AmbientCrowdMember.OnAnimatorIK)
            ctrl.layers = layers;
            EditorUtility.SetDirty(ctrl);

            var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(MascPath);
            bool created = aoc == null;
            if (created) aoc = new AnimatorOverrideController(ctrl);
            else aoc.runtimeAnimatorController = ctrl;
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(aoc.overridesCount);
            aoc.GetOverrides(overrides);
            int mapped = 0;
            for (int i = 0; i < overrides.Count; i++)
                if (overrides[i].Key != null && femnToMasc.TryGetValue(overrides[i].Key, out var masc))
                {
                    overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, masc);
                    mapped++;
                }
            aoc.ApplyOverrides(overrides);
            if (created) AssetDatabase.CreateAsset(aoc, MascPath);
            EditorUtility.SetDirty(aoc);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  masculine overrides {mapped}/{overrides.Count}");
            return report.ToString();
        }

        static void ClearController(AnimatorController ctrl)
        {
            foreach (var p in ctrl.parameters) ctrl.RemoveParameter(p);
            while (ctrl.layers.Length > 1) ctrl.RemoveLayer(ctrl.layers.Length - 1);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            foreach (var t in sm.entryTransitions) sm.RemoveEntryTransition(t);
            foreach (var child in sm.states)
            {
                if (child.state.motion is BlendTree bt && AssetDatabase.IsSubAsset(bt)) UnityEngine.Object.DestroyImmediate(bt, true);
                sm.RemoveState(child.state);
            }
            foreach (var sub in sm.stateMachines) sm.RemoveStateMachine(sub.stateMachine);
        }

        // ---------------------------------------------------------------- navmesh

        public static string BakeNavMesh(AmbientCrowd crowd)
        {
            if (crowd == null) return "No crowd.";
            var rules = crowd.bake;
            var scene = crowd.gameObject.scene;
            Transform env = FindInScene(scene, rules.environmentPath);
            if (env == null) return "Bake failed: no " + rules.environmentPath + " in the scene.";
            var walkRoots = rules.walkableRoots.Select(n => env.Find(n)).Where(t => t != null).ToArray();
            var walkMeshes = new HashSet<string>(rules.walkableMeshes);
            var ignored = new HashSet<string>(rules.ignoredNames);

            var all = new List<NavMeshBuildSource>();
            UnityEngine.AI.NavMeshBuilder.CollectSources(rules.buildBounds, ~0, NavMeshCollectGeometry.RenderMeshes, 1,
                new List<NavMeshBuildMarkup>(), all);
            var sources = new List<NavMeshBuildSource>(all.Count + rules.closedBoxes.Length);
            int walkable = 0, skipped = 0;
            foreach (var original in all)
            {
                var s = original;
                Transform t = s.component != null ? s.component.transform : null;
                if (t != null)
                {
                    if (t.gameObject.scene != scene || Ignored(t, ignored, rules.ignoredNameContains)) { skipped++; continue; }
                    bool walk = s.sourceObject is Mesh mesh && walkMeshes.Contains(mesh.name) && walkRoots.Any(r => t.IsChildOf(r));
                    s.area = walk ? 0 : 1; // everything else is an obstacle
                    if (walk) walkable++;
                }
                sources.Add(s);
            }
            foreach (var box in rules.closedBoxes)
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox,
                    area = 1,
                    transform = Matrix4x4.TRS(box.center, Quaternion.identity, Vector3.one),
                    size = box.size
                });

            // the project's Humanoid agent type, with the crowd's own size (the Project Settings are not changed)
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = rules.agentRadius;
            settings.agentHeight = rules.agentHeight;
            settings.agentClimb = rules.agentClimb;
            settings.agentSlope = rules.agentSlope;
            settings.overrideVoxelSize = true;
            settings.voxelSize = rules.voxelSize;
            settings.buildHeightMesh = true; // feet follow the real sidewalk and stair height
            var data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings, sources, rules.buildBounds, Vector3.zero, Quaternion.identity);
            if (data == null) return "Bake failed: NavMeshBuilder returned nothing.";

            EnsureFolder(NavFolder);
            string name = "NM_" + scene.name + "_AmbientCrowd";
            string path = NavFolder + "/" + name + ".asset";
            data.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (existing != null)
            {
                // keep the asset (and its GUID): copy the new bake into it
                EditorUtility.CopySerialized(data, existing);
                existing.name = name;
                UnityEngine.Object.DestroyImmediate(data);
                data = existing;
                EditorUtility.SetDirty(data);
            }
            else AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();

            Undo.RecordObject(crowd, "Bake Crowd NavMesh");
            crowd.navMesh = data;
            EditorUtility.SetDirty(crowd);
            EditorSceneManager.MarkSceneDirty(scene);

            var instance = NavMesh.AddNavMeshData(data);
            var tri = NavMesh.CalculateTriangulation();
            instance.Remove();
            return $"Crowd NavMesh baked to {path}: walkable meshes {walkable}, left out {skipped}, closed boxes {rules.closedBoxes.Length}, " +
                   $"triangles {tri.indices.Length / 3}";
        }

        static bool Ignored(Transform t, HashSet<string> names, string contains)
        {
            for (var a = t; a != null; a = a.parent)
                if (names.Contains(a.name) || (!string.IsNullOrEmpty(contains) && a.name.Contains(contains))) return true;
            return false;
        }

        // ---------------------------------------------------------------- people

        public static string PlacePeople(AmbientCrowd crowd)
        {
            if (crowd == null) return "No crowd.";
            if (Application.isPlaying) return "Place People works outside Play mode.";
            var femn = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            var masc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(MascPath);
            if (femn == null || masc == null) return "Build the crowd animator first.";
            if (crowd.navMesh == null) return "Bake the crowd NavMesh first.";

            var report = new StringBuilder("Place people\n");
            var scene = crowd.gameObject.scene;
            var root = crowd.transform;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Place People");

            // the old Synty placeholders and their manager
            var old = root.GetComponent("AmbientNpcManager");
            if (old != null)
            {
                Undo.DestroyObjectImmediate(old);
                report.AppendLine("  removed AmbientNpcManager");
            }
            int removed = 0;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(root.GetChild(i).gameObject);
                removed++;
            }
            report.AppendLine($"  removed {removed} old children");

            Undo.RecordObject(crowd, "Place People");
            crowd.keepClear = FindKeepClear(scene).ToArray();
            report.AppendLine($"  keep clear ({crowd.keepClearRadius:F1} m): " + string.Join(", ", crowd.keepClear.Select(t => t.name)));
            crowd.dialogueNpcs = FindDialogueNpcs(scene).ToArray();
            report.AppendLine($"  dialogue clear area ({crowd.clearRadius:F1} m) next to: " + string.Join(", ", crowd.dialogueNpcs.Select(t => t.name)));
            if (crowd.playerView == null)
            {
                var view = FindInScene(scene, "Player/FirstPersonCamera");
                if (view != null) crowd.playerView = view;
            }
            report.AppendLine("  player view: " + (crowd.playerView != null ? crowd.playerView.name : "Camera.main at run time"));

            var zonesRoot = NewChild(root, "Zones");
            var peopleRoot = NewChild(root, "People");
            var originals = FindOriginals(scene);
            var rng = new System.Random(crowd.placementSeed);
            var path = new NavMeshPath();
            var navInstance = NavMesh.AddNavMeshData(crowd.navMesh);
            int placed = 0;
            try
            {
                foreach (var def in Zones)
                {
                    var zoneGo = NewChild(zonesRoot, def.name).gameObject;
                    var zone = zoneGo.AddComponent<AmbientCrowdZone>();
                    zone.busy = def.busy;
                    zone.areas = def.rects;
                    zone.maxTalks = def.people.Length >= 5 ? 2 : 1;

                    var candidates = Candidates(zone, def.floor, crowd);
                    if (candidates.Count == 0)
                    {
                        report.AppendLine($"  !! {def.name}: no NavMesh in the zone");
                        continue;
                    }
                    Vector3 anchor = PickAnchor(zone, candidates, rng, path);
                    var reachable = candidates.Where(c => Reach(zone, anchor, c, path)).ToList();
                    zone.anchor = anchor;
                    var ys = reachable.Select(c => c.y).OrderBy(y => y).ToList();
                    Vector2 mid = def.rects[0].center;
                    zoneGo.transform.position = new Vector3(mid.x, ys[ys.Count / 2], mid.y);

                    var spots = new List<Vector3>();
                    foreach (var id in def.people)
                    {
                        if (!TryPickSpot(reachable, spots, rng, out var spot))
                        {
                            report.AppendLine($"  !! {def.name}: no spot for {id}");
                            continue;
                        }
                        spots.Add(spot);
                        float yaw = (float)rng.NextDouble() * 360f;
                        var person = CreatePerson(id, spot, yaw, zone, peopleRoot, femn, masc, rng, report);
                        if (person != null) placed++;
                    }
                    string near = OriginalCheck(def, originals);
                    report.AppendLine($"  {def.name}: {def.people.Length} people, NavMesh points {candidates.Count} (reachable {reachable.Count}), " +
                                      $"talks {zone.maxTalks}, anchor {anchor.ToString("F1")}{near}");
                }
            }
            finally
            {
                navInstance.Remove();
            }
            EditorUtility.SetDirty(crowd);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            report.AppendLine($"  placed {placed} people (scene marked dirty, not saved)");
            return report.ToString();
        }

        static Transform NewChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Place People");
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static List<Vector3> Candidates(AmbientCrowdZone zone, float floor, AmbientCrowd crowd)
        {
            var list = new List<Vector3>();
            const float step = 0.75f, inset = 0.4f;
            foreach (var r in zone.areas)
                for (float x = r.xMin + inset; x <= r.xMax - inset; x += step)
                    for (float z = r.yMin + inset; z <= r.yMax - inset; z += step)
                    {
                        if (!NavMesh.SamplePosition(new Vector3(x, floor, z), out var hit, 0.6f, NavMesh.AllAreas)) continue;
                        Vector3 p = hit.position;
                        if (!zone.Contains(p, -0.3f) || crowd.IsKeptClear(p)) continue;
                        list.Add(p);
                    }
            return list;
        }

        // the point most of the zone can be walked to from (the zone's main island)
        static Vector3 PickAnchor(AmbientCrowdZone zone, List<Vector3> candidates, System.Random rng, NavMeshPath path)
        {
            var probe = candidates.OrderBy(_ => rng.Next()).Take(36).ToList();
            Vector3 best = probe[0];
            int bestCount = -1;
            foreach (var a in probe)
            {
                int n = 0;
                foreach (var b in probe)
                    if (a != b && Reach(zone, a, b, path)) n++;
                if (n > bestCount) { bestCount = n; best = a; }
            }
            return best;
        }

        // the same rule the crowd uses at run time: a complete path whose corners stay in the zone
        static bool Reach(AmbientCrowdZone zone, Vector3 from, Vector3 to, NavMeshPath path)
        {
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            foreach (var c in path.corners)
                if (!zone.Contains(c, 1f)) return false;
            return true;
        }

        static bool TryPickSpot(List<Vector3> reachable, List<Vector3> taken, System.Random rng, out Vector3 spot)
        {
            spot = Vector3.zero;
            if (reachable.Count == 0) return false;
            foreach (float gap in new[] { 2.5f, 1.5f, 0.9f })
                for (int tries = 0; tries < 80; tries++)
                {
                    var c = reachable[rng.Next(reachable.Count)];
                    if (taken.Any(p => AmbientCrowd.FlatSqr(p - c) < gap * gap)) continue;
                    spot = c;
                    return true;
                }
            return false;
        }

        static GameObject CreatePerson(string id, Vector3 position, float yaw, AmbientCrowdZone zone, Transform parent,
            RuntimeAnimatorController femn, RuntimeAnimatorController masc, System.Random rng, StringBuilder report)
        {
            int cut = id.LastIndexOf("_V", StringComparison.Ordinal);
            string baseId = id.Substring(0, cut), variant = id.Substring(cut + 1);
            if (!Bases.TryGetValue(baseId, out var info))
            {
                report.AppendLine("  !! unknown body " + baseId);
                return null;
            }
            string prefabPath = $"{NpcRoot}/{baseId}/Variants/{variant}/PF_{baseId}_{variant}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                report.AppendLine("  !! missing " + prefabPath);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(go, "Place People");
            go.name = zone.name + "_" + id;
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            var anim = go.GetComponent<Animator>();
            anim.runtimeAnimatorController = info.masc ? masc : femn;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullCompletely;
            // drives the dialogue NPCs' own controller; the crowd has its own
            foreach (var mb in go.GetComponents<MonoBehaviour>())
                if (mb != null && mb.GetType().Name == "NpcClipMotion") mb.enabled = false;

            var agent = go.AddComponent<NavMeshAgent>();
            agent.agentTypeID = NavMesh.GetSettingsByID(0).agentTypeID;
            agent.radius = info.kid ? 0.22f : 0.3f;
            agent.height = info.kid ? 1.3f : 1.8f;
            agent.baseOffset = 0f;
            agent.speed = info.walk;
            agent.acceleration = 4f;
            agent.angularSpeed = 260f;
            agent.stoppingDistance = 0.15f;
            agent.autoBraking = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            agent.avoidancePriority = 40 + rng.Next(21);
            agent.enabled = false; // switched on in Start, once the crowd has loaded its NavMesh

            // the player bumps into people instead of walking through them; Ignore Raycast keeps them out of most
            // interaction rays
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var blocker = new GameObject("CrowdBlocker") { layer = 2 };
            blocker.transform.SetParent(go.transform, false);
            var capsule = blocker.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = info.kid ? 0.2f : 0.25f;
            capsule.height = info.kid ? 1.3f : 1.75f;
            capsule.center = new Vector3(0f, capsule.height * 0.5f, 0f);

            var member = go.AddComponent<AmbientCrowdMember>();
            member.zone = zone;
            member.baseId = baseId;
            member.isKid = info.kid;
            member.walkClipSpeed = info.walk;
            member.runClipSpeed = info.run;
            member.runPlayback = info.kid ? KidRunPlayback : 1f;
            member.runChance = info.kid ? 0.65f : 0f;
            member.tempo = Mathf.Lerp(info.tempo.x, info.tempo.y, (float)rng.NextDouble());
            return go;
        }

        static IEnumerable<Transform> FindKeepClear(UnityEngine.SceneManagement.Scene scene)
        {
            var seen = new HashSet<Transform>();
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == "NPCs")
                    foreach (Transform c in go.transform)
                        if (c.gameObject.activeSelf && seen.Add(c)) yield return c;
                if (go.name == "TargetBuildings")
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                        if ((t.name.EndsWith("StandingPoint", StringComparison.Ordinal) && !t.name.StartsWith("NPC", StringComparison.Ordinal)
                             || t.name == "MailBox") && seen.Add(t)) yield return t;
                if (go.name == "StreetWorldInteractionTags")
                {
                    var anchors = go.transform.Find("PromptAnchors");
                    if (anchors != null)
                        foreach (Transform c in anchors)
                            if (seen.Add(c)) yield return c;
                }
            }
        }

        // the NPCs the player talks to: the active children of the NPCs root
        static IEnumerable<Transform> FindDialogueNpcs(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "NPCs")
                    foreach (Transform c in go.transform)
                        if (c.gameObject.activeSelf) yield return c;
        }

        // the dialogue NPCs of this scene, by body
        static Dictionary<string, Transform> FindOriginals(UnityEngine.SceneManagement.Scene scene)
        {
            var map = new Dictionary<string, Transform>();
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name != "NPCs") continue;
                foreach (Transform c in go.transform)
                {
                    if (!c.gameObject.activeSelf) continue;
                    string asset = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c.gameObject) ?? "";
                    foreach (var id in Bases.Keys)
                        if (asset.Contains("/NPCs/" + id + "/")) map[id] = c;
                }
            }
            return map;
        }

        static string OriginalCheck(ZoneDef def, Dictionary<string, Transform> originals)
        {
            var parts = new List<string>();
            foreach (var id in def.people)
            {
                string baseId = id.Substring(0, id.LastIndexOf("_V", StringComparison.Ordinal));
                if (!originals.TryGetValue(baseId, out var o)) continue;
                float d = float.MaxValue;
                foreach (var r in def.rects)
                {
                    float dx = Mathf.Max(r.xMin - o.position.x, 0f, o.position.x - r.xMax);
                    float dz = Mathf.Max(r.yMin - o.position.z, 0f, o.position.z - r.yMax);
                    d = Mathf.Min(d, Mathf.Sqrt(dx * dx + dz * dz));
                }
                parts.Add((d < MinOriginalDistance ? "!! " : "") + baseId + " original " + d.ToString("F0") + " m");
            }
            return parts.Count > 0 ? "; " + string.Join(", ", parts) : "";
        }

        // ---------------------------------------------------------------- helpers

        public static string LiveReport(AmbientCrowd crowd)
        {
            var counts = new SortedDictionary<string, int>();
            int looking = 0, detail = 0, shadows = 0;
            foreach (var m in crowd.Members)
            {
                if (m == null) continue;
                counts.TryGetValue(m.State, out int n);
                counts[m.State] = n + 1;
                if (m.Looking) looking++;
                if (m.DetailOn) detail++;
                if (m.ShadowsOn) shadows++;
            }
            return $"people {crowd.Members.Count}: " + string.Join("  ", counts.Select(kv => kv.Key + " " + kv.Value)) +
                   $"\nlooking at the player {looking}, detail scripts on {detail}, casting shadows {shadows}" +
                   $"\nstarted so far: walks {crowd.movesStarted}, talks {crowd.talksStarted}, greetings {crowd.greetsStarted}";
        }

        static Transform FindInScene(UnityEngine.SceneManagement.Scene scene, string path)
        {
            int slash = path.IndexOf('/');
            string head = slash < 0 ? path : path.Substring(0, slash);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == head) return slash < 0 ? go.transform : go.transform.Find(path.Substring(slash + 1));
            return null;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            int slash = folder.LastIndexOf('/');
            string parent = folder.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }
    }
}
