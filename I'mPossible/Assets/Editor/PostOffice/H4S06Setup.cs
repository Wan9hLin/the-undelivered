using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.H4;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class H4S06Setup
    {
        [MenuItem("ImPossible/PostOffice/H4/Configure Simplified S06")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before configuring S06.");
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var bridge = all.Select(t => t.GetComponent<PostOfficeS05V06Bridge>()).Single(x => x != null);
            var modes = all.Select(t => t.GetComponent<PostOfficePlayerModeAdapter>()).Single(x => x != null);
            var week = all.Select(t => t.GetComponent<PostOfficeWeekCoworkers>()).Single(x => x != null);
            var boss = all.Single(t => t.name == "Character_BusinessMan_Suit_01");
            var cart = all.Single(t => t.name == "S06EmiliaObj");
            var bag = cart.Find("bag");
            var flap = bag != null ? bag.Find("Prop_Emilia_Bag_Flap") : null;
            if (bag == null || flap == null || week.actors.Length < 1)
                throw new InvalidOperationException("Keep the authored bag/flap and existing coworker clips in PostOffice.");
            var root = scene.GetRootGameObjects().SingleOrDefault(g => g.name == "H4 S06 Emilia Bag");
            if (root == null) root = new GameObject("H4 S06 Emilia Bag");
            var owner = Get<PostOfficeS06Controller>(root);
            owner.s05 = bridge; owner.opening = bridge.opening; owner.controlGate = bridge.controlGate;
            owner.modes = modes; owner.door = week.door;
            owner.streetScene = PostOfficeS06Controller.DefaultStreetScene;
            owner.seatedWorkers = all.Select(t => t.GetComponent<ImPossible.PostOffice.S1.PostOfficeAmbientWorkers>()).Single(x => x != null);
            owner.belongingsLineSeconds = 3f; owner.talkSeconds = 2f;
            owner.supervisor = boss; owner.supervisorAnimator = boss.GetComponent<Animator>();
            owner.walkClip = SupervisorClip(week.actors[0].walk, "Walk");
            owner.conversationClip = SupervisorClip(week.actors[0].conversation, "Conversation");
            owner.cartAndBag = cart.gameObject; owner.bagFlap = flap;
            owner.bagCollider = Fit(bag.gameObject);
            var bagTarget = Get<PostOfficeS06Target>(bag.gameObject);
            bagTarget.owner = owner; bagTarget.letterIndex = -1;
            string[] names = { "Q1Letter", "Q2Letter", "BlueHouseLetter" };
            string[] identities = { "Q1", "RoseBadge", "BlueHouse" };
            owner.letters = names.Select((name, i) =>
            {
                var letter = cart.Find(name);
                if (letter == null) throw new InvalidOperationException("Missing authored S06 letter " + name);
                var target = Get<PostOfficeS06Target>(letter.gameObject);
                target.owner = owner; target.letterIndex = i;
                return new PostOfficeS06Controller.Letter { identity = identities[i], root = letter, collider = Fit(letter.gameObject) };
            }).ToArray();
            var route = Child(root.transform, "Supervisor Route");
            var points = new[] { new Vector3(-3.4f, .0075f, .3f), new Vector3(-1.37f, .0075f, 1.45f) };
            owner.supervisorRoute = points.Select((p, i) =>
            { var t = Child(route, "Point " + i); t.position = p; return t; }).ToArray();
            owner.standingPose = Child(root.transform, "S06 Standing Pose");
            var standPosition = new Vector3(-.55f, .045f, 4f);
            var lookAtBag = bag.GetComponent<Renderer>().bounds.center - (standPosition + Vector3.up * modes.standingEyeHeight);
            owner.standingPose.SetPositionAndRotation(standPosition, Quaternion.LookRotation(lookAtBag));
            owner.exitPose = Child(root.transform, "S06 Door Approach");
            owner.exitPose.position = new Vector3(-5.07f, .045f, -4.4f);
            var solid = Child(cart, "S06 Cart Walk Collision");
            solid.SetPositionAndRotation(new Vector3(-2.417f, .52f, .629f), Quaternion.Euler(0f, -7.6629f, 0f));
            var cartBox = Get<BoxCollider>(solid.gameObject);
            cartBox.center = Vector3.zero; cartBox.size = new Vector3(.62f, 1.03f, 1.14f); cartBox.isTrigger = false;

            var canvasRoot = Child(root.transform, "S06 Canvas", true);
            owner.ui = Get<Canvas>(canvasRoot.gameObject);
            owner.ui.renderMode = RenderMode.ScreenSpaceOverlay; owner.ui.sortingOrder = 5000;
            var scaler = Get<UnityEngine.UI.CanvasScaler>(canvasRoot.gameObject);
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f); scaler.matchWidthOrHeight = .5f;
            var coverObject = Child(canvasRoot, "Black Transition", true);
            Stretch((RectTransform)coverObject);
            owner.cover = Get<UnityEngine.UI.Image>(coverObject.gameObject);
            owner.cover.color = Color.black; owner.cover.raycastTarget = false;
            var promptObject = Child(canvasRoot, "S06 Prompt", true);
            var promptRect = (RectTransform)promptObject;
            promptRect.anchorMin = new Vector2(0f, 0f); promptRect.anchorMax = new Vector2(1f, 0f);
            promptRect.pivot = new Vector2(.5f, 0f); promptRect.anchoredPosition = new Vector2(0f, 35f);
            promptRect.sizeDelta = new Vector2(-100f, 80f);
            owner.prompt = Get<TextMeshProUGUI>(promptObject.gameObject);
            owner.prompt.font = bridge.opening.chapterTextFont;
            owner.prompt.fontSize = ImPossible.PostOffice.S1.S1OpeningController.ChapterUISize(23f);
            owner.prompt.color = ImPossible.PostOffice.S1.S1OpeningController.ChapterPromptColor;
            bridge.opening.ApplyChapterPromptStyle(owner.prompt);
            owner.prompt.alignment = TextAlignmentOptions.Center;
            owner.prompt.raycastTarget = false; owner.prompt.text = "";
            var dotObject = Child(canvasRoot, "Reticle", true);
            var dotRect = (RectTransform)dotObject;
            dotRect.anchorMin = dotRect.anchorMax = dotRect.pivot = new Vector2(.5f, .5f);
            dotRect.anchoredPosition = Vector2.zero; dotRect.sizeDelta = Vector2.one * 5f;
            owner.reticle = Get<UnityEngine.UI.Image>(dotObject.gameObject);
            owner.reticle.color = Color.white; owner.reticle.raycastTarget = false;
            owner.reticle.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            BindSupervisorDialogue(owner);
            coverObject.SetAsLastSibling(); // Cover also hides prompts during transitions.
            canvasRoot.gameObject.SetActive(false);
            EditorUtility.SetDirty(owner); EditorUtility.SetDirty(modes);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("H4 S06 configured with authored supervisor, cart, bag and three letters. Kx and art poses unchanged.", owner);
        }

        [MenuItem("ImPossible/PostOffice/H4/Configure S06 Supervisor Dialogue Only")]
        public static void ConfigureSupervisorDialogue()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before configuring its dialogue.");
            var owner = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PostOfficeS06Controller>(true)).Single();
            if (owner.ui == null || owner.cover == null)
                throw new InvalidOperationException("Keep the existing configured S06 Canvas and cover.");
            BindSupervisorDialogue(owner);
            owner.cover.transform.SetAsLastSibling();
            EditorUtility.SetDirty(owner);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("S06 supervisor dialogue configured from the district NPC panel. Existing routes and art poses preserved.", owner);
        }

        private static void BindSupervisorDialogue(PostOfficeS06Controller owner)
        {
            const string name = "S06 Supervisor Dialogue";
            var panel = owner.ui.transform.Find(name);
            if (panel == null)
            {
                const string sourcePath = "Assets/Scenes/" + PostOfficeS06Controller.DefaultStreetScene + ".unity";
                var destination = owner.gameObject.scene;
                var previousActive = SceneManager.GetActiveScene();
                var source = SceneManager.GetSceneByPath(sourcePath);
                bool openedHere = !source.isLoaded;
                try
                {
                    if (openedHere) source = EditorSceneManager.OpenScene(sourcePath, OpenSceneMode.Additive);
                    var original = source.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                        .Single(t => t.name == "NPCSubtitlePanel");
                    // Use the street NPC panel with its speaker, body and advance cue.
                    var copy = UnityEngine.Object.Instantiate(original.gameObject, owner.ui.transform, false);
                    copy.name = name;
                    panel = copy.transform;
                    if (copy.scene != destination)
                        throw new InvalidOperationException("Supervisor panel must belong to PostOffice.");
                }
                finally
                {
                    if (openedHere && source.isLoaded) EditorSceneManager.CloseScene(source, true);
                    if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
                }
            }
            owner.supervisorPanel = panel.gameObject;
            owner.supervisorSpeaker = panel.Find("SpeakerName").GetComponent<TextMeshProUGUI>();
            owner.supervisorBody = panel.Find("DialogueBody").GetComponent<TextMeshProUGUI>();
            owner.supervisorNext = panel.Find("NextButton").GetComponent<UnityEngine.UI.Button>();
            owner.supervisorNextLabel = owner.supervisorNext.GetComponentInChildren<TextMeshProUGUI>(true);
            if (owner.supervisorNext.onClick.GetPersistentEventCount() != 0)
                throw new InvalidOperationException("Keep scene-specific callbacks out of the copied Next button.");
            owner.supervisorSpeaker.text = owner.supervisorBody.text = "";
            owner.supervisorNextLabel.text = PostOfficeS06Controller.SupervisorAdvanceCue;
            owner.supervisorNext.interactable = false;
            panel.gameObject.SetActive(false);
            Get<UnityEngine.UI.GraphicRaycaster>(owner.ui.gameObject);
        }
        private static T Get<T>(GameObject go) where T : Component
        {
            var existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }
        private static AnimationClip SupervisorClip(AnimationClip source, string action)
        {
            const string folder = "Assets/PostOffice/Animations/H4Supervisor";
            string path = folder + "/PostOffice_Supervisor_" + action + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null) return existing;
            if (source == null) throw new InvalidOperationException("Missing coworker source clip for " + action);
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/PostOffice/Animations", "H4Supervisor");
            var clip = new AnimationClip { name = "S06 Supervisor " + action, legacy = true,
                frameRate = source.frameRate, wrapMode = WrapMode.Loop };
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                const string prefix = "Visual - Coworker/";
                string target = binding.path.StartsWith(prefix, StringComparison.Ordinal)
                    ? binding.path.Substring(prefix.Length) : binding.path;
                clip.SetCurve(target, binding.type, binding.propertyName, AnimationUtility.GetEditorCurve(source, binding));
            }
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }
        private static Transform Child(Transform parent, string name, bool rect = false)
        {
            var found = parent.Find(name); if (found != null) return found;
            var go = rect ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
            go.transform.SetParent(parent, false); return go.transform;
        }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static BoxCollider Fit(GameObject go)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) throw new InvalidOperationException("Missing mesh renderer on " + go.name);
            var box = Get<BoxCollider>(go); box.center = renderer.localBounds.center;
            var size = renderer.localBounds.size;
            size.z = Mathf.Max(size.z, .00006f);
            box.size = size; box.isTrigger = false; box.enabled = true;
            return box;
        }
    }
}
