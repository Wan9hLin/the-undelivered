using System;
using System.Diagnostics;
using System.Linq;
using ImPossible.Chapter3;
using ImPossible.CompactDistrict;
using ImPossible.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace ImPossible.EditorTools.Chapter3
{
    /// <summary>Explicit one-scene binding. Never rebuilds models or edits their collision settings.</summary>
    public static class Chapter3FoundationSetup
    {
        private const string ScenePath = "Assets/Scenes/Ch3_Dev.unity";

        [MenuItem("ImPossible/Chapter3/Configure foundation in Ch3_Dev")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open Ch3_Dev in Edit Mode before configuring foundation.");
            RequireCheckout(scene.path);

            // Resolve every required existing object and asset before the first scene mutation.
            var player = Required(scene, "Player").GetComponent<CompactDistrictTestPlayer>();
            var camera = Required(scene, "Player/FirstPersonCamera").GetComponent<Camera>();
            var house = Required(scene, "SeashoreEnviroment/Bluehouse");
            var resident = Required(scene, "NPC_BlueHouse");
            var board = Required(scene, "SeashoreEnviroment/TimeSign");
            var seller = Required(scene, "NPC_TicketMan");
            var houseCollider = RequiredCollider(house, Required(scene, "SeashoreEnviroment/Bluehouse/Door_BlueCottage_Right"));
            var residentCollider = RequiredCollider(resident, Required(scene, "NPC_BlueHouse/Character_Female_Coat"));
            var boardCollider = RequiredCollider(board, board);
            var sellerCollider = RequiredCollider(seller, Required(scene, "NPC_TicketMan/Character_Male_Police"));
            var menu = Required(scene, "DemoController/DemoPauseCanvas/PauseContent").GetComponent<CanvasGroup>();
            var restart = Required(scene, "DemoController/DemoPauseCanvas/PauseContent/MenuPanel/RestartStreetButton").GetComponent<UnityEngine.UI.Button>();
            var resume = Required(scene, "DemoController/DemoPauseCanvas/PauseContent/MenuPanel/PostOfficeButton").GetComponent<UnityEngine.UI.Button>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI_WorldInteractionTag.prefab");
            var tag = prefab != null ? prefab.GetComponent<WorldInteractionTagView>() : null;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/SFX_PLAYER-WALK.wav");
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Shared/H1/H1SharedAudio.mixer");
            var groups = mixer != null ? mixer.FindMatchingGroups("") : Array.Empty<AudioMixerGroup>();
            if (player == null || camera == null || menu == null || restart == null || resume == null ||
                tag == null || !tag.IsConfigured || clip == null || mixer == null)
                throw new InvalidOperationException("Missing existing Player/Camera/menu/configured Overlay tag prefab/walk clip/mixer; no setup performed.");
            foreach (var name in new[] { "MUSIC", "AMBIENT", "SFX", "VO", "PA" })
                if (groups.Count(g => g.name == name) != 1)
                    throw new InvalidOperationException("Expected one existing audio group: " + name);
            var existing = scene.GetRootGameObjects().Where(g => g.name == "Ch3Foundation").ToArray();
            if (existing.Length > 1) throw new InvalidOperationException("Duplicate Ch3Foundation roots; resolve before configuring.");

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure Ch3 foundation");
            var root = existing.Length == 1 ? existing[0] : new GameObject("Ch3Foundation");
            if (existing.Length == 0) Undo.RegisterCreatedObjectUndo(root, "Create Ch3 foundation owner");
            var chapter = Component<Chapter3Foundation>(root);
            var gate = Component<PlayerControlGate>(player.gameObject);
            var motion = Component<DistrictPlayerViewMotion>(root);
            var reticle = Component<DistrictInteractionReticle>(root);
            var selector = Component<Chapter3InteractionSelector>(root);
            var feedback = Component<StreetAudioFeedback>(root);
            var router = Component<SharedAudioRouter>(root);
            var source = Component<AudioSource>(root);
            Undo.RecordObject(player, "Bind Ch3 footsteps");

            router.mixer = mixer;
            router.music = groups.Single(g => g.name == "MUSIC");
            router.ambient = groups.Single(g => g.name == "AMBIENT");
            router.sfx = groups.Single(g => g.name == "SFX");
            router.vo = groups.Single(g => g.name == "VO");
            router.pa = groups.Single(g => g.name == "PA");
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = router.sfx;
            source.clip = clip;
            source.volume = feedback.walkVolume;
            source.pitch = feedback.walkPitch;
            source.ignoreListenerPause = false;
            feedback.router = router; feedback.playerWalk = clip; feedback.walkingSource = source;
            player.audioFeedback = feedback;
            motion.player = player; motion.viewCamera = camera; motion.explorationContext = chapter;
            reticle.exploration = motion;
            selector.chapter = chapter; selector.tagPrefab = tag;
            chapter.player = player; chapter.viewCamera = camera; chapter.controlGate = gate;
            chapter.viewMotion = motion; chapter.reticle = reticle; chapter.selector = selector;
            chapter.audioFeedback = feedback; chapter.blueHouse = house.transform; chapter.blueHouseResident = resident.transform;
            chapter.targets = new[]
            {
                BindTarget(chapter, house, houseCollider, Chapter3TargetId.BlueHouse, "street.action.knock"),
                BindTarget(chapter, resident, residentCollider, Chapter3TargetId.BlueHouseResident, "street.action.talk"),
                BindTarget(chapter, board, boardCollider, Chapter3TargetId.FerryTimetable, "street.action.inspect"),
                BindTarget(chapter, seller, sellerCollider, Chapter3TargetId.FerryTicketSeller, "street.action.talk")
            };
            chapter.pauseContent = menu; chapter.continueButton = resume; chapter.restartButton = restart;
            var diagnosticTransform = menu.transform.Find("Ch3Status");
            if (diagnosticTransform == null)
            {
                var diagnosticObject = new GameObject("Ch3Status", typeof(RectTransform), typeof(TextMeshProUGUI));
                Undo.RegisterCreatedObjectUndo(diagnosticObject, "Create Ch3 status label");
                diagnosticObject.transform.SetParent(menu.transform, false);
                var rect = (RectTransform)diagnosticObject.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                rect.anchoredPosition = new Vector2(0f, 260f);
                rect.sizeDelta = new Vector2(1000f, 140f);
            }
            chapter.statusLabel = menu.transform.Find("Ch3Status").GetComponent<TextMeshProUGUI>();
            chapter.statusLabel.font = TMP_Settings.defaultFontAsset;
            chapter.statusLabel.fontSize = 24f;
            chapter.statusLabel.color = Color.white;
            chapter.statusLabel.alignment = TextAlignmentOptions.Center;
            chapter.statusLabel.raycastTarget = false;
            chapter.statusLabel.textWrappingMode = TextWrappingModes.Normal;
            chapter.statusLabel.text = "Chapter 3 / 第三章";
            RemoveEmptyStreetCalls(restart); RemoveEmptyStreetCalls(resume);
            SetLabel(restart, "Restart Chapter 3 / 本章重开");
            SetLabel(resume, "Continue / 继续");
            foreach (var component in root.GetComponents<UnityEngine.Component>()) EditorUtility.SetDirty(component);
            foreach (var target in chapter.targets) EditorUtility.SetDirty(target);
            EditorUtility.SetDirty(player);
            EditorUtility.SetDirty(chapter.statusLabel);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undoGroup);
            if (AssetDatabase.LoadAssetAtPath<SharedAudioProfile>(ImPossible.EditorTools.SharedAudioSetup.ProfilePath) != null)
                ImPossible.EditorTools.SharedAudioSetup.ConfigureChapter(scene);
            UnityEngine.Debug.Log("Ch3 foundation configured. Existing Player/model transforms and Colliders retained. Save Ch3_Dev after review; story receivers remain unimplemented.", chapter);
        }

        private static Chapter3InteractionTarget BindTarget(Chapter3Foundation chapter, GameObject root,
            Collider collider, Chapter3TargetId id, string actionKey)
        {
            var target = Component<Chapter3InteractionTarget>(root);
            target.chapter = chapter; target.targetId = id; target.interactionCollider = collider;
            target.actionKey = actionKey;
            if (target.promptAnchor == null)
            {
                var anchor = new GameObject("Ch3PromptAnchor");
                Undo.RegisterCreatedObjectUndo(anchor, "Create visual prompt anchor");
                anchor.transform.SetParent(root.transform, true);
                anchor.transform.position = collider.bounds.center + Vector3.up * .25f;
                target.promptAnchor = anchor.transform;
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            return target;
        }

        private static T Component<T>(GameObject root) where T : UnityEngine.Component
        {
            var component = root.GetComponent<T>();
            if (component == null) component = Undo.AddComponent<T>(root);
            else Undo.RecordObject(component, "Bind Ch3 foundation");
            return component;
        }

        private static GameObject Required(Scene scene, string path)
        {
            var matches = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Where(t => AnimationUtility.CalculateTransformPath(t, null) == path).ToArray();
            if (matches.Length != 1) throw new InvalidOperationException("Expected exactly one existing scene path: " + path);
            return matches[0].gameObject;
        }

        private static Collider RequiredCollider(GameObject owner, GameObject objectWithCollider)
        {
            var colliders = objectWithCollider.GetComponents<Collider>();
            if (colliders.Length != 1 || !colliders[0].enabled || colliders[0].isTrigger ||
                !objectWithCollider.transform.IsChildOf(owner.transform))
                throw new InvalidOperationException("Expected one enabled non-trigger existing Collider: " + objectWithCollider.name);
            return colliders[0];
        }

        private static void RemoveEmptyStreetCalls(UnityEngine.UI.Button button)
        {
            Undo.RecordObject(button, "Remove orphaned street menu receiver");
            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                if (button.onClick.GetPersistentTarget(i) == null &&
                    (button.onClick.GetPersistentMethodName(i) == "RestartStreet" || button.onClick.GetPersistentMethodName(i) == "GoToPostOffice"))
                    UnityEventTools.RemovePersistentListener(button.onClick, i);
        }

        private static void SetLabel(UnityEngine.UI.Button button, string text)
        {
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null) return;
            Undo.RecordObject(label, "Set chapter menu caption");
            label.text = text; EditorUtility.SetDirty(label);
        }

        private static void RequireCheckout(string path)
        {
            var start = new ProcessStartInfo("p4", "fstat -T action \"" + path + "\"")
            { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
                CreateNoWindow = true, WorkingDirectory = System.IO.Directory.GetParent(Application.dataPath).FullName };
            // An Editor launched by Hub may not inherit the shell's P4CONFIG variable.
            // Resolve the same parent workspace config instead of using p4's non-SSL defaults.
            start.EnvironmentVariables["P4CONFIG"] = "p4config.txt";
            using (var process = Process.Start(start))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0 || !(output.Contains("... action edit") || output.Contains("... action add")))
                    throw new InvalidOperationException("Scene must be checked out in this Perforce workspace before configuration. " + error);
            }
        }
    }
}
