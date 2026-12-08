using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H5;
using ImPossible.PostOffice.S1;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class H5S10SceneSetup
    {
        private const string ClipPath = "Assets/PostOffice/Animations/H5/PostOffice_YoungClerk_SeatedWork.anim";

        [MenuItem("ImPossible/PostOffice/H5/Configure S10 Scene and Props")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != PostOfficeS10Entry.ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before configuring S10.");
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var owner = all.Select(t => t.GetComponent<PostOfficeS10Controller>()).Single(c => c != null);
            var basketRoot = all.Single(t => t.name == "S10Basket");
            var basket = basketRoot.Find("S10_FifthBasket");
            var actor = all.Single(t => t.name == "Character_Male_Jacket_01");
            var chair = all.Single(t => Path(t) == "PostalOffice_MODELS/Desk (1)/Office_Chair.001 (1)");
            var seat = chair.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Seat").bounds;
            var desktop = chair.parent.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "top").bounds;
            var workers = all.Select(t => t.GetComponent<PostOfficeAmbientWorkers>()).Single(c => c != null);
            var presenter = owner.GetComponent<PostOfficeS10Scene>();
            if (presenter == null) presenter = Undo.AddComponent<PostOfficeS10Scene>(owner.gameObject);
            Undo.RecordObject(presenter, "Configure S10 scene");
            presenter.owner = owner;
            presenter.ambientWorkers = workers;
            presenter.fifthBasket = basket.gameObject;
            BindEndingVariants(presenter);
            presenter.hiddenDeskProps = new[] { basketRoot.Find("Pens_518").gameObject, basketRoot.Find("Mail_Stack_2.001").gameObject };
            presenter.tableClock = all.Single(t => Path(t) == "H3 Chapter Flow/Clock");
            presenter.coworker = actor.gameObject;
            presenter.coworkerSeat = chair;

            // Seat only the new character. Existing furniture, basket and background actors stay authored.
            Undo.RecordObjects(actor.GetComponentsInChildren<Transform>(true), "Seat S10 young coworker");
            actor.position = new Vector3(seat.center.x, actor.position.y, seat.center.z);
            actor.rotation = Quaternion.Euler(0f, chair.eulerAngles.y, 0f);
            var source = workers.workers[0].workLoop;
            presenter.seatedWork = RetargetWork(source, actor, seat, desktop.max.y);
            var animator = actor.GetComponent<Animator>();
            Undo.RecordObject(animator, "Use S10 seated bone loop");
            animator.applyRootMotion = false;
            animator.enabled = false;
            var animation = actor.GetComponent<Animation>();
            if (animation == null) animation = Undo.AddComponent<Animation>(actor.gameObject);
            Undo.RecordObject(animation, "Configure S10 seated animation");
            animation.playAutomatically = false;
            animation.cullingType = AnimationCullingType.AlwaysAnimate;
            animation.AddClip(presenter.seatedWork, "S10 Seated Work");
            presenter.coworkerAnimation = animation;
            presenter.seatedWork.SampleAnimation(actor.gameObject, presenter.seatedWork.length * presenter.workOffset);
            foreach (var component in actor.GetComponentsInChildren<Component>(true))
                if (component is Transform || component is Animator || component is Animation)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);

            var anchors = Anchor(owner.transform, "S10 Scene Anchors", Vector3.zero, Quaternion.identity);
            presenter.anchorsRoot = anchors.gameObject;
            var body = basket.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Basket_Body").bounds;
            var rim = basket.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Basket_Rim").bounds;
            presenter.fifthBasketEntry = Anchor(anchors, "Fifth Basket Entry", new Vector3(body.center.x, rim.max.y + .10f, body.center.z), basket.rotation);
            presenter.fifthBasketLanding = Anchor(anchors, "Fifth Basket Landing", new Vector3(body.center.x, body.min.y + .025f, body.center.z), basket.rotation);
            presenter.coworkerHome = Anchor(anchors, "Coworker Seated Home", actor.position, actor.rotation);
            float ground = actor.position.y;
            presenter.coworkerStand = Anchor(anchors, "Coworker Stand Clear of Chair", new Vector3(4.05f, ground, 2.65f), actor.rotation);
            var route1 = Anchor(anchors, "Route 01 Aisle", new Vector3(4.05f, ground, 3.95f), actor.rotation);
            var route2 = Anchor(anchors, "Route 02 Around Desk", new Vector3(3.4f, ground, 4.02f), actor.rotation);
            var approachPosition = new Vector3(.5f, ground, 3.95f);
            var camera = owner.opening.deskCamera;
            Vector3 towardPlayer = camera.transform.position - approachPosition; towardPlayer.y = 0f;
            var facing = Quaternion.LookRotation(towardPlayer, Vector3.up);
            presenter.coworkerApproach = Anchor(anchors, "Coworker Approach Left", approachPosition, facing);
            presenter.coworkerRetreat = Anchor(anchors, "Coworker Retreat Left", new Vector3(.85f, ground, 3.95f), facing);
            presenter.approachRoute = new[] { presenter.coworkerStand, route1, route2, presenter.coworkerApproach };
            presenter.coworkerLookTarget = Anchor(anchors, "Coworker Face Target", presenter.coworkerRetreat.position + Vector3.up * 1.57f, facing);
            var viewPosition = camera.transform.position + new Vector3(.06f, 0f, -.02f);
            presenter.alignedCamera = Anchor(anchors, "Camera Aligned to Left Coworker", viewPosition,
                Quaternion.LookRotation(presenter.coworkerLookTarget.position - viewPosition, Vector3.up));
            var wide1 = new Vector3(-.65f, 2.45f, 4.45f);
            var wide2 = new Vector3(-.65f, 3.4f, 4.65f);
            presenter.pullbackRoute = new[] { presenter.alignedCamera,
                Anchor(anchors, "Pullback 01 Desk and Baskets", wide1, Quaternion.LookRotation(new Vector3(-1f, 1f, 1.5f) - wide1)),
                Anchor(anchors, "Pullback 02 Office and Clock", wide2, Quaternion.LookRotation(new Vector3(-1f, 1f, .2f) - wide2)) };

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/AlegreyaSans-BoldItalic SDF.asset");
            AddNote(basket, "Note_Emilia", "Sunday. Drag Bodhi\nalong if I have to.", font, 8f);
            AddNote(basket, "Note_Bodhi", "Emilia\nwould...", font, 8f);
            // Keep normal scene editing readable; the runtime owns all S10-only visibility.
            Undo.RecordObject(basket.gameObject, "Keep fifth basket exclusive to S10");
            basket.gameObject.SetActive(false);
            EditorUtility.SetDirty(presenter);
            EditorUtility.SetDirty(animation);
            EditorUtility.SetDirty(presenter.seatedWork);
            AssetDatabase.SaveAssetIfDirty(presenter.seatedWork);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save S10 scene props.");
            Debug.Log("Configured S10 fifth basket, note text placeholders, three seated workers and left-side route/camera anchors. Later story stages were not started.", presenter);
        }

        [MenuItem("ImPossible/PostOffice/H5/Configure S10 Ending Variants")]
        public static void ConfigureEndingVariants()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != PostOfficeS10Entry.ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before configuring S10.");
            var presenter = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PostOfficeS10Scene>(true)).Single();
            Undo.RecordObject(presenter, "Bind S10 ending variants");
            BindEndingVariants(presenter);
            EditorUtility.SetDirty(presenter);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save S10 ending bindings.");
            Debug.Log("Bound both authored S10 ending groups and delivery pairs without changing their placement.", presenter);
        }

        private static void BindEndingVariants(PostOfficeS10Scene presenter)
        {
            if (presenter.fifthBasket == null) throw new InvalidOperationException("Keep the authored S10 fifth-basket reference.");
            var basket = presenter.fifthBasket.transform;
            var laterNote = EndingChild(basket, "LaterEndingNote");
            var laterLetters = EndingChild(basket, "LaterEndingLetter");
            var worthNote = EndingChild(basket, "WorthEndingNote");
            var worthLetters = EndingChild(basket, "WorthEndingLetter");
            var laterFirst = EndingChild(laterLetters, "NewLetter");
            var laterSecond = EndingChild(laterLetters, "NewLetter (1)");
            var worthFirst = EndingChild(worthLetters, "NewLetter");
            var worthSecond = EndingChild(worthLetters, "NewLetter (1)");
            presenter.laterEndingNote = laterNote.gameObject;
            presenter.laterEndingLetters = laterLetters.gameObject;
            presenter.worthEndingNote = worthNote.gameObject;
            presenter.worthEndingLetters = worthLetters.gameObject;
            presenter.deliveredLetter = laterFirst.gameObject;
            presenter.secondDeliveredLetter = laterSecond.gameObject;
            presenter.worthDeliveredLetter = worthFirst.gameObject;
            presenter.worthSecondDeliveredLetter = worthSecond.gameObject;
            if (!presenter.HasEndingBindings) throw new InvalidOperationException("S10 ending groups must have distinct delivery pairs.");
        }

        private static Transform EndingChild(Transform parent, string name)
        {
            // The artist's WorthEndingLetter currently has a trailing space; retain its authored name.
            var matches = parent.Cast<Transform>().Where(t => string.Equals(t.name.Trim(), name, StringComparison.Ordinal)).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected one " + name + " directly under " + parent.name + ".");
            return matches[0];
        }

        private static AnimationClip RetargetWork(AnimationClip source, Transform actor, Bounds seat, float deskTop)
        {
            var clip = new AnimationClip { name = "S10 Young Clerk Seated Work", legacy = true, frameRate = source.frameRate, wrapMode = WrapMode.Loop };
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                var target = binding;
                int slash = target.path.IndexOf('/');
                if (slash < 0) continue;
                target.path = target.path.Substring(slash + 1);
                if (actor.Find(target.path) == null) throw new InvalidOperationException("S10 coworker is missing bone " + target.path);
                AnimationUtility.SetEditorCurve(clip, target, AnimationUtility.GetEditorCurve(source, binding));
            }
            // Calibrate the translated hip curves on a neutral prefab in an isolated preview scene.
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(actor.gameObject));
                var clone = UnityEngine.Object.Instantiate(prefab);
                SceneManager.MoveGameObjectToScene(clone, preview);
                clone.transform.SetPositionAndRotation(actor.position, actor.rotation);
                clone.transform.localScale = actor.lossyScale;
                var animator = clone.GetComponent<Animator>();
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                animator.enabled = false;
                clip.SampleAnimation(clone, 0f);
                var desired = new Vector3(seat.center.x, seat.max.y + .085f, seat.center.z) + actor.forward * .12f;
                var delta = hips.parent.InverseTransformVector(desired - hips.position);
                string path = AnimationUtility.CalculateTransformPath(hips, clone.transform);
                string[] axes = { "x", "y", "z" };
                for (int axis = 0; axis < 3; axis++)
                {
                    var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition." + axes[axis]);
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);
                    if (curve == null) throw new InvalidOperationException("The seated source needs hip position curves.");
                    var keys = curve.keys;
                    for (int i = 0; i < keys.Length; i++) keys[i].value += delta[axis];
                    curve.keys = keys;
                    AnimationUtility.SetEditorCurve(clip, binding, curve);
                }
                FitHands(clip, clone, animator, deskTop + .025f);
                clip.SampleAnimation(clone, 0f);
                float hand = animator.GetBoneTransform(HumanBodyBones.RightHand).position.y;
                if (Mathf.Abs(hand - deskTop) > .05f) throw new InvalidOperationException("S10 seated hand is not near the authored desk.");
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
            clip.EnsureQuaternionContinuity();
            EnsureFolder("Assets/PostOffice/Animations/H5");
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (existing == null) AssetDatabase.CreateAsset(clip, ClipPath);
            else
            {
                if ((File.GetAttributes(ClipPath) & FileAttributes.ReadOnly) != 0) throw new InvalidOperationException("Checkout " + ClipPath + " before regenerating it.");
                EditorUtility.CopySerialized(clip, existing);
                UnityEngine.Object.DestroyImmediate(clip);
                clip = existing;
            }
            return clip;
        }

        private static void FitHands(AnimationClip clip, GameObject character, Animator rig, float height)
        {
            var bones = new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand }
                .Select(rig.GetBoneTransform).ToArray();
            int frames = Mathf.RoundToInt(clip.length * clip.frameRate);
            float length = clip.length;
            var values = bones.Select(_ => new Quaternion[frames + 1]).ToArray();
            for (int frame = 0; frame <= frames; frame++)
            {
                clip.SampleAnimation(character, length * frame / frames);
                for (int side = 0; side < 2; side++)
                {
                    int i = side * 3;
                    var upper = bones[i]; var lower = bones[i + 1]; var hand = bones[i + 2];
                    var rotation = hand.rotation;
                    var target = hand.position; target.y = height;
                    SolveArm(upper, lower, hand, target,
                        upper.position + character.transform.right * (side == 0 ? -.6f : .6f) - Vector3.up * .4f);
                    hand.rotation = rotation;
                }
                for (int i = 0; i < bones.Length; i++)
                {
                    var q = bones[i].localRotation;
                    if (frame > 0 && Quaternion.Dot(values[i][frame - 1], q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    values[i][frame] = q;
                }
            }
            string[] axes = { "x", "y", "z", "w" };
            for (int i = 0; i < bones.Length; i++)
                for (int channel = 0; channel < 4; channel++)
                {
                    int c = channel;
                    var curve = new AnimationCurve(values[i].Select((q, f) => new Keyframe(length * f / frames, q[c])).ToArray());
                    for (int key = 0; key < curve.length; key++)
                    { AnimationUtility.SetKeyLeftTangentMode(curve, key, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, key, AnimationUtility.TangentMode.Linear); }
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(
                        AnimationUtility.CalculateTransformPath(bones[i], character.transform), typeof(Transform), "m_LocalRotation." + axes[channel]), curve);
                }
        }

        private static void SolveArm(Transform upper, Transform lower, Transform tip, Vector3 target, Vector3 hint)
        {
            float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, tip.position);
            var direction = target - upper.position;
            float distance = Mathf.Clamp(direction.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
            direction.Normalize();
            var bend = Vector3.ProjectOnPlane(hint - upper.position, direction).normalized;
            float cosine = Mathf.Clamp((a * a + distance * distance - b * b) / (2f * a * distance), -1f, 1f);
            var elbow = upper.position + direction * (a * cosine) + bend * (a * Mathf.Sqrt(1f - cosine * cosine));
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(tip.position - lower.position, target - lower.position) * lower.rotation;
        }

        private static Transform Anchor(Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            var point = parent.Find(name);
            if (point != null) return point; // Preserve later author edits to routes and framing.
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create S10 anchor");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            return go.transform;
        }

        private static void AddNote(Transform basket, string name, string content, TMP_FontAsset font, float size)
        {
            var note = basket.Find(name);
            var existing = note.Find("S10 Text Placeholder");
            if (existing != null) return;
            var textObject = new GameObject("S10 Text Placeholder", typeof(TextMeshPro));
            Undo.RegisterCreatedObjectUndo(textObject, "Add replaceable S10 note text");
            textObject.transform.SetParent(note, false);
            var mesh = note.GetComponent<MeshFilter>().sharedMesh;
            Vector3 outward = basket.forward;
            var vertices = mesh.vertices.Select(v => note.TransformPoint(v)).ToArray();
            float front = vertices.Max(v => Vector3.Dot(v, outward));
            var center = note.GetComponent<Renderer>().bounds.center;
            textObject.transform.SetPositionAndRotation(center + outward * (front - Vector3.Dot(center, outward) + .001f),
                Quaternion.LookRotation(-outward, Vector3.up));
            textObject.transform.localScale = Vector3.one * .01f;
            var text = textObject.GetComponent<TextMeshPro>();
            text.font = font;
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.text = content;
            text.color = new Color(.17f, .13f, .105f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.rectTransform.sizeDelta = name == "Note_Emilia" ? new Vector2(8.7f, 4.3f) : new Vector2(6f, 3.4f);
            text.margin = Vector4.zero;
            text.ForceMeshUpdate(true);
            text.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;

        private static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string part in path.Split('/').Skip(1))
            { if (!AssetDatabase.IsValidFolder(current + "/" + part)) AssetDatabase.CreateFolder(current, part); current += "/" + part; }
        }
    }
}
