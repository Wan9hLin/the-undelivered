using System;
using System.Collections.Generic;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Bakes ordinary editable bone curves from the source rigs; no runtime IK required.</summary>
    public static class PostOfficeAmbientWorkersSetup
    {
        private const string Folder = "Assets/PostOffice/Animations/AmbientWorkers";
        private static readonly string[] Names = { "Character_BusinessMan_Shirt_01", "Character_BusinessWoman_01" };
        private static readonly string[] Chairs = { "PostalOffice_MODELS/Desk (2)/Office_Chair.001 (1)", "PostalOffice_MODELS/deskCorner/Office_Chair.001 (1)" };
        private static readonly float[] Durations = { 4.8f, 6f };
        private static readonly float[] DeskTops = { .906f, .96002f };

        [MenuItem("Tools/PostOffice/Configure seated working NPCs")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            var parent = GameObject.Find("S1 Opening/NPCs");
            if (parent == null) throw new InvalidOperationException("S1 Opening/NPCs is missing.");
            EnsureFolder(Folder);
            var animation = parent.GetComponent<Animation>();
            if (animation == null) animation = Undo.AddComponent<Animation>(parent);
            var manager = parent.GetComponent<PostOfficeAmbientWorkers>();
            if (manager == null) manager = Undo.AddComponent<PostOfficeAmbientWorkers>(parent);
            Undo.RecordObjects(new UnityEngine.Object[] { animation, manager }, "Configure ambient workers");
            animation.playAutomatically = false;
            animation.cullingType = AnimationCullingType.AlwaysAnimate;
            manager.chapter = UnityEngine.Object.FindFirstObjectByType<PostOfficeChapterOneController>();
            manager.workers = new PostOfficeAmbientWorkers.Worker[2];
            for (int i = 0; i < 2; i++)
            {
                var character = parent.transform.Find(Names[i]);
                var chair = GameObject.Find(Chairs[i]).transform;
                var seat = chair.GetComponentsInChildren<Renderer>().Single(r => r.name == "Seat").bounds;
                Undo.RecordObject(character, "Seat office worker");
                character.position = new Vector3(seat.center.x, character.position.y, seat.center.z);
                character.rotation = Quaternion.Euler(0f, chair.eulerAngles.y, 0f);
                var clip = Bake(i, parent.transform, character, seat);
                string path = Folder + "/PostOffice_Clerk" + (i == 0 ? "A" : "B") + "_SeatedWork.anim";
                var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (existing == null) AssetDatabase.CreateAsset(clip, path);
                else { EditorUtility.CopySerialized(clip, existing); UnityEngine.Object.DestroyImmediate(clip); clip = existing; }
                var animator = character.GetComponent<Animator>();
                Undo.RecordObject(animator, "Use authored seated work clip");
                animator.applyRootMotion = false;
                animator.enabled = false;
                animation.AddClip(clip, "SeatedWork_" + i);
                manager.workers[i] = new PostOfficeAmbientWorkers.Worker
                { character = character.gameObject, workLoop = clip, startOffset = i == 0 ? .08f : .53f };
                Undo.RecordObjects(character.GetComponentsInChildren<Transform>(true), "Preview seated pose");
                clip.SampleAnimation(parent, clip.length * manager.workers[i].startOffset);
                foreach (var component in character.GetComponentsInChildren<Component>(true))
                    if (component is Transform || component is Animator) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                EditorUtility.SetDirty(clip);
            }
            EditorUtility.SetDirty(animation);
            EditorUtility.SetDirty(manager);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Configured two seated working NPCs for S01 / S02.");
        }

        private static AnimationClip Bake(int index, Transform sceneParent, Transform character, Bounds seat)
        {
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var wrapper = new GameObject("NPCs");
                SceneManager.MoveGameObjectToScene(wrapper, preview);
                wrapper.transform.SetPositionAndRotation(sceneParent.position, sceneParent.rotation);
                wrapper.transform.localScale = sceneParent.lossyScale;
                // Source prefab guarantees a neutral rig even when reconfiguring an already seated scene.
                string source = "Assets/POLYGONS/PolygonCity/Prefabs/Characters/" + Names[index] + ".prefab";
                var clone = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(source), wrapper.transform);
                clone.name = character.name;
                clone.transform.SetPositionAndRotation(character.position, character.rotation);
                clone.transform.localScale = character.localScale;
                var animator = clone.GetComponent<Animator>();
                var bones = new Dictionary<HumanBodyBones, Transform>();
                for (int b = 0; b < (int)HumanBodyBones.LastBone; b++)
                {
                    var bone = animator.GetBoneTransform((HumanBodyBones)b);
                    if (bone != null) bones[(HumanBodyBones)b] = bone;
                }
                animator.enabled = false;
                var transforms = bones.Values.Distinct().ToArray();
                var restPositions = transforms.Select(t => t.localPosition).ToArray();
                var restRotations = transforms.Select(t => t.localRotation).ToArray();
                var rotations = transforms.Select(t => new List<Quaternion>()).ToArray();
                var hipPositions = new List<Vector3>();
                float length = Durations[index];
                int frames = Mathf.RoundToInt(length * 30f);
                for (int f = 0; f <= frames; f++)
                {
                    for (int b = 0; b < transforms.Length; b++)
                    { transforms[b].localPosition = restPositions[b]; transforms[b].localRotation = restRotations[b]; }
                    Pose(clone.transform, bones, seat, DeskTops[index], (float)f / frames, index);
                    for (int b = 0; b < transforms.Length; b++) rotations[b].Add(transforms[b].localRotation);
                    hipPositions.Add(bones[HumanBodyBones.Hips].localPosition);
                }
                var clip = new AnimationClip { name = "Clerk" + index + " Seated Work", legacy = true, frameRate = 30f, wrapMode = WrapMode.Loop };
                string[] axes = { "x", "y", "z", "w" };
                for (int b = 0; b < transforms.Length; b++)
                {
                    string path = AnimationUtility.CalculateTransformPath(transforms[b], wrapper.transform);
                    // Keep quaternion signs continuous before writing component curves.
                    for (int f = 1; f < rotations[b].Count; f++)
                        if (Quaternion.Dot(rotations[b][f - 1], rotations[b][f]) < 0f)
                        { var q = rotations[b][f]; rotations[b][f] = new Quaternion(-q.x, -q.y, -q.z, -q.w); }
                    for (int c = 0; c < 4; c++)
                    {
                        int channel = c;
                        SetCurve(clip, path, "m_LocalRotation." + axes[c], rotations[b].Select(q => q[channel]).ToArray(), length);
                    }
                    if (transforms[b] == bones[HumanBodyBones.Hips])
                        for (int c = 0; c < 3; c++)
                        {
                            int channel = c;
                            SetCurve(clip, path, "m_LocalPosition." + axes[c], hipPositions.Select(p => p[channel]).ToArray(), length);
                        }
                }
                clip.EnsureQuaternionContinuity();
                return clip;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        private static void Pose(Transform root, Dictionary<HumanBodyBones, Transform> b, Bounds seat, float deskTop, float cycle, int variant)
        {
            float phase = cycle * Mathf.PI * 2f;
            var forward = root.forward;
            var right = root.right;
            var hips = b[HumanBodyBones.Hips];
            hips.position = new Vector3(seat.center.x, seat.max.y + .085f, seat.center.z) + forward * .12f;
            // A small forward lean, with a slower head nod and breathing rather than a whole-body sway.
            b[HumanBodyBones.Spine].rotation = Quaternion.AngleAxis(12f + Mathf.Sin(phase) * 1.2f, right) * b[HumanBodyBones.Spine].rotation;
            b[HumanBodyBones.Chest].rotation = Quaternion.AngleAxis(6f + Mathf.Sin(phase + .4f) * .8f, right) * b[HumanBodyBones.Chest].rotation;
            b[HumanBodyBones.Head].rotation = Quaternion.AngleAxis(13f + Mathf.Sin(phase * 2f) * 2f, right) * b[HumanBodyBones.Head].rotation;
            for (int side = -1; side <= 1; side += 2)
            {
                bool left = side < 0;
                var upperLeg = b[left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg];
                var lowerLeg = b[left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg];
                var foot = b[left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot];
                var footRotation = foot.rotation;
                var ankle = new Vector3(hips.position.x, root.position.y + .075f, hips.position.z) + right * (side * .13f) + forward * .32f;
                Solve(upperLeg, lowerLeg, foot, ankle, upperLeg.position + forward + right * (side * .08f));
                foot.rotation = footRotation;
                var upperArm = b[left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm];
                var lowerArm = b[left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm];
                var hand = b[left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand];
                var finger = b[left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal];
                float motion = Mathf.Sin(phase * (left ? 1f : 3f) + (left ? 0f : .7f));
                var target = new Vector3(hips.position.x, deskTop + .022f, hips.position.z) +
                    forward * ((variant == 0 ? .63f : .70f) + motion * (left ? .012f : .023f)) +
                    right * (side * .145f + Mathf.Cos(phase * 2f) * (left ? .012f : .022f));
                Solve(upperArm, lowerArm, hand, target, upperArm.position + right * (side * .6f) - Vector3.up * .4f);
                var fingersForward = (finger.position - hand.position).normalized;
                hand.rotation = Quaternion.FromToRotation(fingersForward, forward) * hand.rotation;
            }
        }

        private static void Solve(Transform upper, Transform lower, Transform tip, Vector3 target, Vector3 hint)
        {
            float a = Vector3.Distance(upper.position, lower.position);
            float b = Vector3.Distance(lower.position, tip.position);
            Vector3 direction = target - upper.position;
            float distance = Mathf.Clamp(direction.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
            direction.Normalize();
            Vector3 bend = Vector3.ProjectOnPlane(hint - upper.position, direction).normalized;
            float cosine = Mathf.Clamp((a * a + distance * distance - b * b) / (2f * a * distance), -1f, 1f);
            Vector3 elbow = upper.position + direction * (a * cosine) + bend * (a * Mathf.Sqrt(1f - cosine * cosine));
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(tip.position - lower.position, target - lower.position) * lower.rotation;
        }

        private static void SetCurve(AnimationClip clip, string path, string property, float[] values, float length)
        {
            bool constant = values.All(v => Mathf.Abs(v - values[0]) < .000001f);
            var keys = constant ? new[] { new Keyframe(0f, values[0]), new Keyframe(length, values[0]) } :
                values.Select((v, i) => new Keyframe(length * i / (values.Length - 1), v)).ToArray();
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++)
            { AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear); }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
        }

        private static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string part in path.Split('/').Skip(1))
            { if (!AssetDatabase.IsValidFolder(current + "/" + part)) AssetDatabase.CreateFolder(current, part); current += "/" + part; }
        }
    }
}
