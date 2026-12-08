using System;
using System.Diagnostics;
using System.Linq;
using ImPossible.Chapter3;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Localization;
using ImPossible.Shared.Dialogue;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImPossible.EditorTools.Chapter3
{
    /// <summary>Explicit scene migration to the user's Bluehouse and the existing Ch2 presentations.</summary>
    public static class Chapter3BlueHouseSetup
    {
        private const string SubtitlePrefab = "Assets/Prefabs/UI_NPCSubtitlePanel.prefab";

        [MenuItem("ImPossible/Chapter3/Configure single-letter hub in Ch3_Dev")]
        public static void ConfigureLetterHub()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/Ch3_Dev.unity")
                throw new InvalidOperationException("Open Ch3_Dev in Edit Mode first.");
            RequireCheckout(scene.path);
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var ui = Required(all, "UI");
            var owner = Required(all, "Ch3BlueHouseInvestigation").GetComponent<Chapter3LetterInspection>();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PostalOfficeART/Textures/new letters/Blue.jpg");
            if (owner == null || ui.GetComponent<Canvas>() == null || texture == null)
                throw new InvalidOperationException("Missing root UI Canvas, Ch3 inspection owner or original blue letter texture.");
            var previewScene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Ch2_Dev.unity");
            try
            {
                var sourceObjects = previewScene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var source = Required(sourceObjects, "UIs/DistrictDeliveryHubCanvas/HubContent");
                if (source.Find("Q1Card/EnvelopePreview") == null || source.Find("MovementHint") == null)
                    throw new InvalidOperationException("Ch2 Hub template is missing its card or hint references.");
                Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("Configure Ch3 single-letter Hub");
                var hub = ui.Find("LetterHub");
                if (hub == null)
                {
                    var clone = UnityEngine.Object.Instantiate(source.gameObject, ui, false);
                    clone.name = "LetterHub";
                    Undo.RegisterCreatedObjectUndo(clone, "Reuse original Ch2 Hub layout");
                    hub = clone.transform;
                }
                Remove(hub.Find("RoseBadgeCard"));
                var card = hub.Find("BlueHouseCard") ?? hub.Find("Q1Card");
                if (card == null) throw new InvalidOperationException("The single-letter Hub needs its BlueHouseCard.");
                Undo.RecordObject(card.gameObject, "Name blue house card"); card.name = "BlueHouseCard";
                Undo.RecordObject(owner, "Bind single-letter Hub");
                owner.hub = hub.GetComponent<CanvasGroup>();
                owner.hubInspectionHint = hub.Find("InspectionHint").GetComponent<TMP_Text>();
                owner.hubMovementHint = hub.Find("MovementHint").GetComponent<TMP_Text>();
                owner.hubLetterLabel = card.Find("LetterLabel").GetComponent<TMP_Text>();
                owner.hubStatusLabel = card.Find("StatusLabel").GetComponent<TMP_Text>();
                owner.hubKeyHint = card.Find("KeyHint").GetComponent<TMP_Text>();
                owner.hubEnvelopePreview = card.Find("EnvelopePreview").GetComponent<RawImage>();
                foreach (var obj in new UnityEngine.Object[] { owner.hub, owner.hubInspectionHint, owner.hubMovementHint,
                    owner.hubLetterLabel, owner.hubStatusLabel, owner.hubKeyHint, owner.hubEnvelopePreview })
                    Undo.RecordObject(obj, "Configure one-letter content");
                owner.hubLetterLabel.text = LocalizationManager.Get("ch3.hub.letter");
                owner.hubStatusLabel.text = LocalizationManager.Get("district.status.pending");
                owner.hubKeyHint.text = string.Format(LocalizationManager.Get("district.hub.inspect"), 1);
                owner.hubInspectionHint.text = LocalizationManager.Get("ch3.hub.inspect_hint");
                owner.hubMovementHint.text = LocalizationManager.Get("ch3.hub.move_hint");
                owner.hubEnvelopePreview.texture = texture;
                owner.hub.alpha = 1f; owner.hub.interactable = owner.hub.blocksRaycasts = false;
                hub.gameObject.SetActive(true);
                var rect = (RectTransform)hub;
                Undo.RecordObject(rect, "Fit Hub to one original card");
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                rect.sizeDelta = new Vector2(((RectTransform)source).sizeDelta.x, LayoutUtility.GetPreferredHeight(rect));
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                foreach (var obj in new UnityEngine.Object[] { owner, rect, owner.hub, owner.hubInspectionHint, owner.hubMovementHint,
                    owner.hubLetterLabel, owner.hubStatusLabel, owner.hubKeyHint, owner.hubEnvelopePreview }) EditorUtility.SetDirty(obj);
                EditorSceneManager.MarkSceneDirty(scene); Undo.CollapseUndoOperations(undo);
            }
            finally { EditorSceneManager.ClosePreviewScene(previewScene); }
        }
        [MenuItem("ImPossible/Chapter3/Configure blue house investigation in Ch3_Dev")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/Ch3_Dev.unity")
                throw new InvalidOperationException("Open Ch3_Dev in Edit Mode first.");
            RequireCheckout(scene.path);
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var chapter = Required(all, "Ch3Foundation").GetComponent<Chapter3Foundation>();
            var house = Required(all, "SeashoreEnviroment/Bluehouse");
            var door = Required(all, "SeashoreEnviroment/Bluehouse/Door_BlueCottage_Right");
            var doorCollider = door.GetComponent<BoxCollider>();
            var stairs = Required(all, "SeashoreEnviroment/Bluehouse/Stairs_BlueCottage");
            var stairsMesh = stairs.GetComponent<MeshFilter>();
            var npc = Required(all, "NPC_BlueHouse");
            var resident = npc.GetComponent<Chapter3InteractionTarget>();
            var timetableObject = Required(all, "SeashoreEnviroment/TimeSign");
            var timetableCollider = timetableObject.GetComponent<BoxCollider>();
            var ticketSeller = Required(all, "NPC_TicketMan").GetComponent<Chapter3InteractionTarget>();
            var sourceLetter = Required(all, "LetterInspectionController/Q1Letter").gameObject;
            var sourceHint = Required(all, "LetterInspectionController/StampedLetterInspectionCanvas").gameObject;
            var sourcePanel = AssetDatabase.LoadAssetAtPath<GameObject>(SubtitlePrefab);
            var blue = AssetDatabase.LoadAssetAtPath<Material>("Assets/PostalOfficeART/Textures/Blue.mat");
            var note = AssetDatabase.LoadAssetAtPath<Material>("Assets/PostalOfficeART/Textures/BlueLetterNote.mat");
            var knock = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/SFX_DOOR_KNOCK.wav");
            var open = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/SFX_DOOR_OPEN.wav");
            var events = all.Where(t => t.GetComponent<UnityEngine.EventSystems.EventSystem>() != null).ToArray();
            var uiRoots = scene.GetRootGameObjects().Where(g => g.name == "UI").ToArray();
            if (uiRoots.Length > 1 || uiRoots.Length == 1 &&
                (uiRoots[0].GetComponent<Canvas>() == null || uiRoots[0].GetComponent<CanvasScaler>() == null ||
                 uiRoots[0].GetComponent<GraphicRaycaster>() == null))
                throw new InvalidOperationException("Expected at most one scene-root UI Canvas with scaler and raycaster.");
            if (chapter == null || doorCollider == null || !doorCollider.enabled || doorCollider.isTrigger ||
                stairsMesh == null || stairsMesh.sharedMesh == null || resident == null || timetableCollider == null ||
                !timetableCollider.enabled || timetableCollider.isTrigger ||
                ticketSeller == null || ticketSeller.chapter != chapter || sourcePanel == null ||
                blue == null || note == null || knock == null || open == null || events.Length != 1)
                throw new InvalidOperationException("Missing the authored Bluehouse door, resident, Ch2 presentations, meshes or clips. No setup performed.");
            if (all.Count(t => t.name == "Ch3BlueHouseInvestigation") > 1)
                throw new InvalidOperationException("Resolve duplicate investigation roots first.");
            var animator = npc.GetComponent<Animator>();
            if (animator == null || !animator.isHuman) throw new InvalidOperationException("Bind the original Humanoid resident.");
            var leftToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
            var rightToes = animator.GetBoneTransform(HumanBodyBones.RightToes);
            float clearance = Mathf.Max(npc.position.y - leftToes.position.y, npc.position.y - rightToes.position.y);

            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure Ch3 Bluehouse and Ch2 presentation");
            Undo.RecordObject(events[0].gameObject, "Enable existing UI input"); events[0].gameObject.SetActive(true);
            var root = all.SingleOrDefault(t => t.name == "Ch3BlueHouseInvestigation")?.gameObject;
            if (root == null) root = New("Ch3BlueHouseInvestigation", null);
            var investigation = Component<Chapter3BlueHouseInvestigation>(root);
            var letters = Component<Chapter3LetterInspection>(root);
            var dialogue = Component<DialogueSequencePlayer>(root);
            var subtitles = Component<SubtitlePresenter>(root);
            var target = Component<Chapter3InteractionTarget>(house.gameObject);
            var timetable = Component<Chapter3InteractionTarget>(timetableObject.gameObject);
            timetable.chapter = chapter; timetable.targetId = Chapter3TargetId.FerryTimetable;
            timetable.interactionCollider = timetableCollider; timetable.actionKey = "street.action.inspect";
            if (timetable.promptAnchor == null)
                timetable.promptAnchor = Anchor(timetableObject, "Ch3PromptAnchor",
                    timetableCollider.bounds.center + Vector3.up * .25f, Quaternion.identity, false);
            Undo.RecordObject(chapter, "Bind replacement Bluehouse");
            Undo.RecordObject(resident, "Keep resident behind door");
            chapter.blueHouse = house;
            chapter.targets = new[] { target, resident, timetable, ticketSeller };
            target.chapter = chapter; target.targetId = Chapter3TargetId.BlueHouse;
            target.interactionCollider = doorCollider; target.actionKey = "street.action.knock"; target.available = true;
            resident.available = false;
            var previousAnimation = npc.GetComponent<NpcInteractionAnimation>();
            if (previousAnimation != null) Undo.DestroyObjectImmediate(previousAnimation);
            var animation = Component<ConvenienceOwnerAnimation>(npc.gameObject);
            // The authored stairs have no collision surface. Add only their exact static mesh in this scene.
            var stairCollider = Component<MeshCollider>(stairs.gameObject);
            stairCollider.sharedMesh = stairsMesh.sharedMesh; stairCollider.convex = false;
            Physics.SyncTransforms();
            Vector3 front = Vector3.ProjectOnPlane(house.forward, Vector3.up).normalized;
            Quaternion facingRotation = Quaternion.LookRotation(front, Vector3.up);
            Vector3 threshold = doorCollider.bounds.center;
            float landing = StairHeight(stairCollider, threshold, doorCollider.bounds.min.y - .08f);
            threshold.y = landing + clearance;
            Vector3 insidePosition = threshold - front * .85f;
            Vector3 standPosition = threshold + front * .5f;
            standPosition.y = StairHeight(stairCollider, standPosition, landing) + clearance;
            Vector3 playerPosition = threshold + front * 2.2f;
            playerPosition.y = StairHeight(stairCollider, playerPosition, landing);
            var oldDoor = investigation.houseDoor;
            bool newBinding = oldDoor != door || root.transform.Find("ResidentInside") == null;
            if (newBinding) investigation.doorOpeningDegrees = 95f;
            var doorAnchor = Anchor(root.transform, "DoorAnchor", doorCollider.bounds.center, facingRotation, newBinding);
            var inside = Anchor(root.transform, "ResidentInside", insidePosition, facingRotation, newBinding);
            var doorway = Anchor(root.transform, "ResidentDoorway", threshold, facingRotation, newBinding);
            var stand = Anchor(root.transform, "ResidentStand", standPosition, facingRotation, newBinding);
            var facing = Anchor(root.transform, "ResidentFacing", standPosition, facingRotation, newBinding);
            var playerStand = Anchor(root.transform, "PlayerStand", playerPosition, facingRotation, newBinding);
            target.rangeAnchor = target.promptAnchor = doorAnchor;
            Undo.RecordObject(npc, "Keep resident initially indoors"); Undo.RecordObject(npc.gameObject, "Hide indoor resident");
            npc.SetPositionAndRotation(inside.position, facing.rotation); npc.gameObject.SetActive(false);
            Undo.RecordObject(chapter.audioFeedback, "Reuse Ch2 door sound bindings");
            chapter.audioFeedback.doorKnock = knock; chapter.audioFeedback.doorOpen = open;

            var letter = root.transform.Find("BlueHouseLetter")?.gameObject;
            if (letter == null)
            {
                letter = UnityEngine.Object.Instantiate(sourceLetter, root.transform, false); letter.name = "BlueHouseLetter";
                Undo.RegisterCreatedObjectUndo(letter, "Create independent Ch3 letter");
                letter.GetComponent<MeshRenderer>().sharedMaterial = blue;
                foreach (var renderer in letter.GetComponentsInChildren<MeshRenderer>(true))
                    if (renderer.gameObject != letter) renderer.sharedMaterial = note;
            }
            Undo.RecordObject(letter, "Hide inspection letter"); letter.SetActive(false);
            Remove(root.transform.Find("SundayNote"));
            var ui = uiRoots.SingleOrDefault() ?? root.transform.Find("PresentationCanvas")?.gameObject;
            if (ui == null)
            {
                ui = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                Undo.RegisterCreatedObjectUndo(ui, "Create scene-root UI canvas");
                ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; ui.GetComponent<Canvas>().sortingOrder = 100;
                EditorUtility.CopySerialized(sourceHint.GetComponent<CanvasScaler>(), ui.GetComponent<CanvasScaler>());
            }
            else if (ui.transform.parent != null)
            {
                Undo.SetTransformParent(ui.transform, null, "Move chapter presentation to scene-root UI");
                Undo.RecordObject(ui, "Name scene-root UI canvas"); ui.name = "UI";
            }
            var panel = ui.transform.Find("HouseConversation")?.gameObject;
            if (panel != null && PrefabUtility.GetCorrespondingObjectFromSource(panel) != sourcePanel)
            { Undo.DestroyObjectImmediate(panel); panel = null; }
            if (panel == null)
            {
                panel = (GameObject)PrefabUtility.InstantiatePrefab(sourcePanel, ui.transform);
                panel.name = "HouseConversation"; Undo.RegisterCreatedObjectUndo(panel, "Use Ch2 NPC subtitle prefab");
            }
            var conversation = Component<CanvasGroup>(panel);
            conversation.alpha = 1f; conversation.interactable = conversation.blocksRaycasts = true;
            var speaker = panel.transform.Find("SpeakerName").GetComponent<TextMeshProUGUI>();
            var body = panel.transform.Find("DialogueBody").GetComponent<TextMeshProUGUI>();
            var next = panel.transform.Find("NextButton").GetComponent<Button>();
            var nextLabel = next.GetComponentInChildren<TextMeshProUGUI>(true);
            Remove(ui.transform.Find("InspectionHint"));
            var hintCanvas = root.transform.Find("InspectionCanvas")?.gameObject;
            if (hintCanvas == null)
            {
                hintCanvas = UnityEngine.Object.Instantiate(sourceHint, root.transform, false); hintCanvas.name = "InspectionCanvas";
                Undo.RegisterCreatedObjectUndo(hintCanvas, "Reuse Ch2 physical letter hint");
            }
            var hint = hintCanvas.GetComponent<CanvasGroup>();
            var hintText = hintCanvas.transform.Find("ExitHintPanel/ExitHint").GetComponent<TMP_Text>();
            Remove(ui.transform.Find("ExplorationHint"));
            letters.chapter = chapter; letters.blueHouseLetter = letter; letters.hint = hint; letters.hintText = hintText;
            investigation.chapter = chapter; investigation.letters = letters;
            investigation.houseTarget = target; investigation.residentTarget = resident;
            investigation.houseDoor = door; investigation.doorAnchor = doorAnchor;
            investigation.residentInside = inside; investigation.residentDoorway = doorway;
            investigation.residentStand = stand; investigation.residentFacing = facing; investigation.playerStand = playerStand;
            investigation.residentAnimation = animation; investigation.dialogue = dialogue; investigation.subtitles = subtitles;
            investigation.conversation = conversation; investigation.speaker = speaker; investigation.body = body;
            investigation.nextButton = next; investigation.nextLabel = nextLabel;
            var existingLines = investigation.lines;
            investigation.lines = Chapter3BlueHouseInvestigation.ConversationLineNumbers.Select(number =>
            {
                string key = "S08-HOUSE-" + number.ToString("00");
                string cue = "house-line-" + (number - 1);
                return existingLines?.FirstOrDefault(line => line != null && line.textKey == key && line.cueId == cue)
                    ?? new DialogueLine
                    {
                        textKey = key,
                        cueId = cue,
                        displaySeconds = 3f,
                        afterSeconds = .15f,
                        voiceover = Resources.Load<AudioClip>("Sounds/NPCDialogue/" + key)
                    };
            }).ToArray();
            var serialized = new SerializedObject(investigation); var p = serialized.FindProperty("conversationPanel");
            p.FindPropertyRelative("root").objectReferenceValue = panel;
            p.FindPropertyRelative("speaker").objectReferenceValue = speaker;
            p.FindPropertyRelative("body").objectReferenceValue = body;
            p.FindPropertyRelative("next").objectReferenceValue = next;
            p.FindPropertyRelative("nextLabel").objectReferenceValue = nextLabel;
            serialized.ApplyModifiedProperties();
            panel.SetActive(false); hint.alpha = 0f; hint.interactable = hint.blocksRaycasts = false; hintCanvas.SetActive(false);
            foreach (var obj in new UnityEngine.Object[] { investigation, letters, dialogue, subtitles, chapter, target, resident, timetable,
                conversation, hint, animation, stairCollider, chapter.audioFeedback }) EditorUtility.SetDirty(obj);
            foreach (var component in new UnityEngine.Component[] { target, timetable, animation, stairCollider })
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            ConfigureLetterHub();
            EditorSceneManager.MarkSceneDirty(scene); Undo.CollapseUndoOperations(undo);
            UnityEngine.Debug.Log("Ch3 Bluehouse bound: original door collider, indoor resident route, Ch2 subtitle prefab/Next and letter hint.", investigation);
        }
        private static float StairHeight(MeshCollider stairs, Vector3 position, float fallback)
        {
            var ray = new Ray(new Vector3(position.x, stairs.bounds.max.y + .5f, position.z), Vector3.down);
            return stairs.Raycast(ray, out var hit, 10f) && hit.normal.y > .65f ? hit.point.y : fallback;
        }
        private static Transform Anchor(Transform parent, string name, Vector3 position, Quaternion rotation, bool reset)
        {
            var found = parent.Find(name);
            if (found == null) found = New(name, parent).transform;
            else if (!reset) return found;
            Undo.RecordObject(found, "Bind doorway route"); found.SetPositionAndRotation(position, rotation); return found;
        }
        private static void Remove(Transform owned) { if (owned != null) Undo.DestroyObjectImmediate(owned.gameObject); }
        private static GameObject New(string name, Transform parent)
        {
            var obj = new GameObject(name); Undo.RegisterCreatedObjectUndo(obj, "Create chapter binding");
            if (parent != null) obj.transform.SetParent(parent, false); return obj;
        }
        private static T Component<T>(GameObject obj) where T : UnityEngine.Component
        {
            var c = obj.GetComponent<T>(); if (c == null) return Undo.AddComponent<T>(obj);
            Undo.RecordObject(c, "Configure chapter binding"); return c;
        }
        private static Transform Required(Transform[] all, string path)
        {
            var matches = all.Where(t => AnimationUtility.CalculateTransformPath(t, null) == path).ToArray();
            if (matches.Length != 1) throw new InvalidOperationException("Expected one existing scene object: " + path); return matches[0];
        }
        private static void RequireCheckout(string path)
        {
            var start = new ProcessStartInfo("p4", "fstat -T action \"" + path + "\"")
            { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
                WorkingDirectory = System.IO.Directory.GetParent(Application.dataPath).FullName };
            start.EnvironmentVariables["P4CONFIG"] = "p4config.txt";
            using (var process = Process.Start(start))
            {
                string output = process.StandardOutput.ReadToEnd(); string error = process.StandardError.ReadToEnd(); process.WaitForExit();
                if (process.ExitCode != 0 || !(output.Contains("... action edit") || output.Contains("... action add")))
                    throw new InvalidOperationException("Check out Ch3_Dev in this workspace before configuration. " + error);
            }
        }
    }
}
