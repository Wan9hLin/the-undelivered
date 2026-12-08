#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Reuses the authored coworkers; only adds weekly presentation and editable routes.</summary>
    public static class H3WeekExperienceSetup
    {
        private const string Folder = "Assets/PostOffice/Animations/WeekCoworkers";

        [MenuItem("ImPossible/PostOffice/H3/Configure S04 coworkers and day transitions")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var week = chapter.GetComponent<PostOfficeWeekController>();
            var workers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeAmbientWorkers>(true)).Single();
            if (week.coworkers != null || week.dayTransition != null)
                throw new InvalidOperationException("S04 experience already configured; inspect existing presentation.");
            if (workers.workers.Length != 2 || workers.workers.Any(w => w.character == null || w.workLoop == null))
                throw new InvalidOperationException("Two authored seated coworkers are required.");
            EnsureFolder(Folder);
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure S04 coworker and day presentation");
            Undo.RecordObject(week, "Bind weekly presentation");
            var cast = Undo.AddComponent<PostOfficeWeekCoworkers>(chapter.gameObject);
            cast.week = week; cast.seatedWorkers = workers;
            cast.door = chapter.GetComponent<PostOfficeS02Controller>().door;
            cast.actors = new PostOfficeWeekCoworkers.Actor[2];
            var routes = New("Colleague Routes", week.staffA.parent);
            float ground = chapter.transform.Find("Walk Collisions/Floor").GetComponent<Collider>().bounds.max.y;
            var routePoints = new[]
            {
                new[] { new Vector3(-4.35f, ground, -3f), new Vector3(-4.7f, ground, -3.8f),
                    new Vector3(-5.02f, ground, -4.45f), new Vector3(-5.02f, ground, -5.7f), new Vector3(-4f, ground, -5.7f) },
                new[] { new Vector3(-5.55f, ground, -3f), new Vector3(-5.3f, ground, -3.8f),
                    new Vector3(-5.12f, ground, -4.45f), new Vector3(-5.12f, ground, -5.7f), new Vector3(-4f, ground, -5.7f) }
            };
            for (int i = 0; i < 2; i++)
            {
                var root = i == 0 ? week.staffA : week.staffB;
                Undo.RecordObject(root, "Position weekly coworker in clear aisle");
                root.position = routePoints[i][0];
                root.rotation = Quaternion.LookRotation(routePoints[1 - i][0] - root.position, Vector3.up);
                foreach (Transform child in root)
                { Undo.RecordObject(child.gameObject, "Retire capsule placeholder"); child.gameObject.SetActive(false); }
                var source = workers.workers[i].character;
                var visual = UnityEngine.Object.Instantiate(source, root, false);
                Undo.RegisterCreatedObjectUndo(visual, "Reuse authored coworker appearance");
                visual.name = "Visual - Coworker";
                visual.transform.localPosition = Vector3.zero; visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = source.transform.localScale;
                visual.SetActive(true);
                foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) Undo.DestroyObjectImmediate(collider);
                foreach (var body in visual.GetComponentsInChildren<Rigidbody>(true)) Undo.DestroyObjectImmediate(body);
                foreach (var animator in visual.GetComponentsInChildren<Animator>(true))
                { animator.applyRootMotion = false; animator.enabled = false; }
                var animation = root.GetComponent<Animation>();
                if (animation == null) animation = Undo.AddComponent<Animation>(root.gameObject);
                animation.playAutomatically = false; animation.cullingType = AnimationCullingType.AlwaysAnimate;
                var talk = SaveClip(Bake(source, i, false), Folder + "/PostOffice_Clerk" + (i == 0 ? "A" : "B") + "_Conversation.anim");
                var walk = SaveClip(Bake(source, i, true), Folder + "/PostOffice_Clerk" + (i == 0 ? "A" : "B") + "_Walk.anim");
                animation.AddClip(talk, "Conversation"); animation.AddClip(walk, "Walk");
                talk.SampleAnimation(root.gameObject, i * .73f);
                var routeRoot = New("Clerk " + (i == 0 ? "A" : "B"), routes.transform);
                var points = new Transform[routePoints[i].Length];
                for (int p = 0; p < points.Length; p++)
                { points[p] = New("Waypoint " + p, routeRoot.transform).transform; points[p].position = routePoints[i][p]; }
                cast.actors[i] = new PostOfficeWeekCoworkers.Actor
                { root = root, animation = animation, conversation = talk, walk = walk, exitRoute = points,
                    strideMetres = .9f * source.transform.localScale.x };
                Undo.RecordObject(root.gameObject, "Start weekly standing coworker hidden"); root.gameObject.SetActive(false);
            }
            Undo.RecordObject(week.staffAim, "Align weekly conversation observation");
            week.staffAim.position = (routePoints[0][0] + routePoints[1][0]) * .5f + Vector3.up * 1.4f;
            Undo.RecordObject(week.fridayAim, "Align weekly departure observation");
            week.fridayAim.position = week.staffAim.position;

            var transition = Undo.AddComponent<PostOfficeWeekDayTransition>(chapter.gameObject);
            transition.week = week; transition.controlGate = chapter.controlGate;
            var canvas = week.weekdayText.GetComponentInParent<Canvas>(true);
            var panel = NewUI("S04 Day Transition", canvas.transform);
            Stretch((RectTransform)panel.transform);
            var layer = Undo.AddComponent<Canvas>(panel); layer.overrideSorting = true; layer.sortingOrder = 90;
            Undo.AddComponent<UnityEngine.UI.GraphicRaycaster>(panel);
            var coverObject = NewUI("Day Cover", panel.transform); Stretch((RectTransform)coverObject.transform);
            var cover = Undo.AddComponent<UnityEngine.UI.Image>(coverObject); cover.color = Color.black; cover.raycastTarget = true;
            var labelObject = NewUI("Next Day", panel.transform); Stretch((RectTransform)labelObject.transform);
            var label = Undo.AddComponent<TextMeshProUGUI>(labelObject);
            label.font = week.weekdayText.font; label.fontSize = 52f;
            label.alignment = TextAlignmentOptions.Center; label.color = new Color(1f, .88f, .65f);
            label.raycastTarget = false; label.text = "";
            transition.panel = panel; transition.cover = cover; transition.dayLabel = label;
            panel.SetActive(false);
            week.coworkers = cast; week.dayTransition = transition;
            NormalizeRainVelocity(week);
            foreach (var value in new UnityEngine.Object[] {cast, transition, week}) EditorUtility.SetDirty(value);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save S04 experience configuration.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured S04 seated Monday, standing conversation/departure, and four day transitions.", week);
        }

        public static void NormalizeRainVelocity(PostOfficeWeekController week)
        {
            foreach (var particle in week.windowRain.GetComponentsInChildren<ParticleSystem>(true))
            {
                var velocity = particle.velocityOverLifetime;
                if (!velocity.enabled || velocity.x.mode != ParticleSystemCurveMode.TwoConstants ||
                    velocity.z.mode != ParticleSystemCurveMode.TwoConstants || velocity.y.mode != ParticleSystemCurveMode.Constant) continue;
                Undo.RecordObject(particle, "Keep rain velocity modes compatible without changing values");
                float constant = velocity.y.constant;
                velocity.y = new ParticleSystem.MinMaxCurve(constant, constant);
                EditorUtility.SetDirty(particle);
            }
        }

        public static void RebuildClips()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Rebuild clips outside Play Mode.");
            var scene = SceneManager.GetActiveScene();
            var workers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeAmbientWorkers>(true)).Single();
            for (int i = 0; i < workers.workers.Length; i++)
                foreach (bool walking in new[] {false, true})
                    SaveClip(Bake(workers.workers[i].character, i, walking), Folder + "/PostOffice_Clerk" +
                        (i == 0 ? "A" : "B") + (walking ? "_Walk.anim" : "_Conversation.anim"));
        }

        private static AnimationClip Bake(GameObject character, int variant, bool walking)
        {
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var actor = new GameObject("Actor"); SceneManager.MoveGameObjectToScene(actor, preview);
                var original = PrefabUtility.GetCorrespondingObjectFromOriginalSource(character);
                if (original == null) throw new InvalidOperationException("Coworker needs its existing source prefab.");
                var visual = UnityEngine.Object.Instantiate(original, actor.transform);
                visual.name = "Visual - Coworker"; visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity; visual.transform.localScale = character.transform.localScale;
                var animator = visual.GetComponent<Animator>();
                var bones = new Dictionary<HumanBodyBones, Transform>();
                for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                { var bone = animator.GetBoneTransform((HumanBodyBones)i); if (bone != null) bones[(HumanBodyBones)i] = bone; }
                animator.enabled = false;
                var transforms = bones.Values.Distinct().ToArray();
                var positions = transforms.Select(t => t.localPosition).ToArray();
                var rotations = transforms.Select(t => t.localRotation).ToArray();
                var samples = transforms.Select(t => new List<Quaternion>()).ToArray();
                var hips = bones[HumanBodyBones.Hips]; var hipsSamples = new List<Vector3>();
                float duration = walking ? .8f : variant == 0 ? 2.4f : 3.2f;
                int frames = Mathf.RoundToInt(duration * 30f);
                for (int f = 0; f <= frames; f++)
                {
                    for (int b = 0; b < transforms.Length; b++)
                    { transforms[b].localPosition = positions[b]; transforms[b].localRotation = rotations[b]; }
                    Pose(visual.transform, bones, (float)f / frames, variant, walking);
                    for (int b = 0; b < transforms.Length; b++) samples[b].Add(transforms[b].localRotation);
                    hipsSamples.Add(hips.localPosition);
                }
                var clip = new AnimationClip {name = "Clerk " + variant + (walking ? " Walk" : " Conversation"),
                    legacy = true, frameRate = 30f, wrapMode = WrapMode.Loop};
                string[] axes = {"x", "y", "z", "w"};
                for (int b = 0; b < transforms.Length; b++)
                {
                    string path = AnimationUtility.CalculateTransformPath(transforms[b], actor.transform);
                    for (int f = 1; f < samples[b].Count; f++)
                        if (Quaternion.Dot(samples[b][f - 1], samples[b][f]) < 0f)
                        { var q = samples[b][f]; samples[b][f] = new Quaternion(-q.x, -q.y, -q.z, -q.w); }
                    for (int axis = 0; axis < 4; axis++)
                    { int c = axis; Curve(clip, path, "m_LocalRotation." + axes[c], samples[b].Select(q => q[c]).ToArray(), duration); }
                    if (transforms[b] == hips)
                        for (int axis = 0; axis < 3; axis++)
                        { int c = axis; Curve(clip, path, "m_LocalPosition." + axes[c], hipsSamples.Select(p => p[c]).ToArray(), duration); }
                }
                clip.EnsureQuaternionContinuity(); return clip;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        private static void Pose(Transform root, Dictionary<HumanBodyBones, Transform> b, float cycle, int variant, bool walking)
        {
            float phase = cycle * Mathf.PI * 2f;
            var hips = b[HumanBodyBones.Hips];
            var feet = new[] {b[HumanBodyBones.LeftFoot].position, b[HumanBodyBones.RightFoot].position};
            var footRotations = new[] {b[HumanBodyBones.LeftFoot].rotation, b[HumanBodyBones.RightFoot].rotation};
            // Keep a small knee bend so the planted foot can reach the floor throughout the cycle.
            hips.position += root.up * (walking ? -.015f - .012f * (1f - Mathf.Cos(phase * 2f)) : .004f * Mathf.Sin(phase));
            b[HumanBodyBones.Spine].rotation = Quaternion.AngleAxis((walking ? 1.5f : 2f) * Mathf.Sin(phase), root.up) * b[HumanBodyBones.Spine].rotation;
            b[HumanBodyBones.Head].rotation = Quaternion.AngleAxis((walking ? 1f : 5f) * Mathf.Sin(phase), root.right) * b[HumanBodyBones.Head].rotation;
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0; float side = left ? -1f : 1f;
                var upper = b[left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg];
                var lower = b[left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg];
                var foot = b[left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot];
                var ankle = feet[i];
                float legPhase = Mathf.Repeat(cycle + i * .5f, 1f);
                if (walking)
                {
                    float stride = .9f * root.lossyScale.x;
                    float u = legPhase < .5f ? legPhase * 2f : (legPhase - .5f) * 2f;
                    ankle += root.forward * (legPhase < .5f ? Mathf.Lerp(-stride * .25f, stride * .25f, u) : Mathf.Lerp(stride * .25f, -stride * .25f, u));
                    if (legPhase < .5f) ankle += root.up * (.085f * Mathf.Sin(u * Mathf.PI));
                }
                Solve(upper, lower, foot, ankle, upper.position + root.forward);
                foot.rotation = footRotations[i];
                var arm = b[left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm];
                var forearm = b[left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm];
                var hand = b[left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand];
                var target = hips.position + root.right * (side * .23f) - root.up * .20f;
                if (walking) target += root.forward * (.04f + Mathf.Sin(phase + i * Mathf.PI) * .19f);
                else
                {
                    bool speakingHand = i == variant;
                    target += root.forward * (speakingHand ? .32f + .05f * Mathf.Sin(phase) : .17f);
                    target += root.up * (speakingHand ? .18f + .10f * Mathf.Sin(phase) : .02f);
                }
                Solve(arm, forearm, hand, target, arm.position + root.right * side * .5f - root.up * .4f);
            }
        }

        private static void Solve(Transform upper, Transform lower, Transform tip, Vector3 target, Vector3 hint)
        {
            float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, tip.position);
            Vector3 direction = target - upper.position;
            float distance = Mathf.Clamp(direction.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
            direction.Normalize();
            Vector3 bend = Vector3.ProjectOnPlane(hint - upper.position, direction).normalized;
            float cosine = Mathf.Clamp((a * a + distance * distance - b * b) / (2f * a * distance), -1f, 1f);
            Vector3 elbow = upper.position + direction * a * cosine + bend * a * Mathf.Sqrt(1f - cosine * cosine);
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(tip.position - lower.position, target - lower.position) * lower.rotation;
        }

        private static void Curve(AnimationClip clip, string path, string property, float[] values, float duration)
        {
            bool constant = values.All(v => Mathf.Abs(v - values[0]) < .000001f);
            var keys = constant ? new[] {new Keyframe(0f, values[0]), new Keyframe(duration, values[0])} :
                values.Select((v, i) => new Keyframe(duration * i / (values.Length - 1), v)).ToArray();
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++)
            { AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear); }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
        }
        private static AnimationClip SaveClip(AnimationClip clip, string path)
        {
            clip.name = Path.GetFileNameWithoutExtension(path);
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null) AssetDatabase.CreateAsset(clip, path);
            else
            {
                if ((File.GetAttributes(path) & FileAttributes.ReadOnly) != 0) throw new InvalidOperationException("Confirm checkout for " + path);
                EditorUtility.CopySerialized(clip, existing); UnityEngine.Object.DestroyImmediate(clip); clip = existing;
            }
            AssetDatabase.SaveAssetIfDirty(clip); return clip;
        }
        private static GameObject New(string name, Transform parent)
        { var go = new GameObject(name); Undo.RegisterCreatedObjectUndo(go, name); go.transform.SetParent(parent, false); return go; }
        private static GameObject NewUI(string name, Transform parent)
        { var go = new GameObject(name, typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(go, name); go.transform.SetParent(parent, false); return go; }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string part in path.Split('/').Skip(1))
            { if (!AssetDatabase.IsValidFolder(current + "/" + part)) AssetDatabase.CreateFolder(current, part); current += "/" + part; }
        }
    }
}
#endif
