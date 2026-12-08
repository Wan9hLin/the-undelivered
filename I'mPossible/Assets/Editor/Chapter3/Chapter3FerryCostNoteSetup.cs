using System;
using System.Diagnostics;
using System.Linq;
using ImPossible.Chapter3;
using ImPossible.Shared.Dialogue;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.EditorTools.Chapter3
{
    /// <summary>Explicit, repeatable binding of existing sources. Never changes model poses or collider settings.</summary>
    public static class Chapter3FerryCostNoteSetup
    {
        private const string ScenePath = "Assets/Scenes/Ch3_Dev.unity";
        private const string PaperPath = "Assets/SeashoreArt/Texture/Original Note.PNG";
        private const string ConversationPath = "Assets/Prefabs/UI_NPCSubtitlePanel.prefab";

        [MenuItem("ImPossible/Chapter3/Configure ferry cost note in Ch3_Dev")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open Ch3_Dev in Edit Mode first.");
            RequireCheckout();
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var chapter = all.Select(t => t.GetComponent<Chapter3Foundation>()).Single(c => c != null);
            var house = all.Select(t => t.GetComponent<Chapter3BlueHouseInvestigation>()).Single(c => c != null);
            var sign = all.Single(t => t.name == "TimeSign" && t.parent != null &&
                (t.parent.name == "SeashoreEnvironment" || t.parent.name == "SeashoreEnviroment"));
            var seller = all.Single(t => AnimationUtility.CalculateTransformPath(t, null) == "NPC_TicketMan");
            var timetable = sign.GetComponent<Chapter3InteractionTarget>();
            var ticket = seller.GetComponent<Chapter3InteractionTarget>();
            var paper = AssetDatabase.LoadAssetAtPath<Texture2D>(PaperPath);
            var panelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ConversationPath);
            var ui = scene.GetRootGameObjects().Single(g => g.name == "UI");
            if (timetable == null || ticket == null || timetable.BindingIssue != null || ticket.BindingIssue != null ||
                timetable.interactionCollider.transform != sign || !ticket.interactionCollider.transform.IsChildOf(seller) ||
                house.body == null || house.letters == null || paper == null || panelPrefab == null ||
                ui.GetComponent<Canvas>() == null || ui.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null ||
                all.Count(t => t.GetComponent<UnityEngine.EventSystems.EventSystem>() != null) != 1)
                throw new InvalidOperationException("Repair the existing TimeSign/seller Colliders, Ch2 UI, paper or EventSystem before setup.");

            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure Ch3 ferry sources and cost note");
            var root = scene.GetRootGameObjects().SingleOrDefault(g => g.name == "Ch3FerryCostNote");
            if (root == null) { root = new GameObject("Ch3FerryCostNote"); Undo.RegisterCreatedObjectUndo(root, "Create ferry owner"); }
            var flow = Component<Chapter3FerryCostNote>(root);
            var view = Component<Chapter3NoteView>(root);
            var dialogue = Component<DialogueSequencePlayer>(root);
            var subtitles = Component<SubtitlePresenter>(root);

            Undo.RecordObject(chapter, "Register only the current timetable");
            Undo.RecordObject(timetable, "Bind TimeSign identity"); Undo.RecordObject(ticket, "Bind ticket seller identity");
            timetable.chapter = ticket.chapter = chapter;
            timetable.targetId = Chapter3TargetId.FerryTimetable; ticket.targetId = Chapter3TargetId.FerryTicketSeller;
            timetable.actionKey = "street.action.inspect"; ticket.actionKey = "street.action.talk";
            chapter.targets = chapter.targets.Where(t => t != null && t.targetId != Chapter3TargetId.FerryTimetable &&
                t.targetId != Chapter3TargetId.FerryTicketSeller).Concat(new[] { timetable, ticket }).ToArray();
            foreach (var previous in all.Select(t => t.GetComponent<Chapter3InteractionTarget>()).Where(t => t != null &&
                t != timetable && t.targetId == Chapter3TargetId.FerryTimetable))
            { Undo.RecordObject(previous, "Disable old timetable registration"); previous.available = false; EditorUtility.SetDirty(previous); }
            var look = Anchor(seller, "Ch3ConversationLook", ticket.interactionCollider.bounds.center + Vector3.up * .55f, seller.rotation);
            var facing = Anchor(root.transform, "TicketConversationFacing", seller.position, seller.rotation);

            var panel = ui.transform.Find("TicketConversation")?.gameObject;
            if (panel == null)
            {
                panel = (GameObject)PrefabUtility.InstantiatePrefab(panelPrefab, ui.transform); panel.name = "TicketConversation";
                Undo.RegisterCreatedObjectUndo(panel, "Reuse Ch2 ticket conversation prefab");
            }
            var speaker = panel.transform.Find("SpeakerName").GetComponent<TextMeshProUGUI>();
            var body = panel.transform.Find("DialogueBody").GetComponent<TextMeshProUGUI>();
            var next = panel.transform.Find("NextButton").GetComponent<UnityEngine.UI.Button>();
            var nextLabel = next.GetComponentInChildren<TextMeshProUGUI>(true);
            var serialized = new SerializedObject(flow); var conversation = serialized.FindProperty("ticketPanel");
            conversation.FindPropertyRelative("root").objectReferenceValue = panel;
            conversation.FindPropertyRelative("speaker").objectReferenceValue = speaker;
            conversation.FindPropertyRelative("body").objectReferenceValue = body;
            conversation.FindPropertyRelative("next").objectReferenceValue = next;
            conversation.FindPropertyRelative("nextLabel").objectReferenceValue = nextLabel;
            serialized.ApplyModifiedProperties();

            var timetableRoot = Rect(ui.transform, "FerryTimetable", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var timetableGroup = Component<CanvasGroup>(timetableRoot.gameObject);
            Backdrop(timetableRoot, new Color(0f, 0f, 0f, .72f));
            var board = Rect(timetableRoot, "Content", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(880, 530), Vector2.zero);
            Backdrop(board, new Color(.07f, .10f, .13f, 1f));
            var title = Text(board, "Title", house.body, new Vector2(.06f, .79f), new Vector2(.94f, .95f), 36f, Color.white);
            var facts = Text(board, "Facts", house.body, new Vector2(.08f, .19f), new Vector2(.92f, .78f), 29f, Color.white);
            facts.lineSpacing = 15f;
            var close = Button(board, "Close", house.body, new Vector2(0, -215), new Vector2(360, 52), out var closeLabel);

            var noteRoot = Rect(ui.transform, "CostNote", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var noteGroup = Component<CanvasGroup>(noteRoot.gameObject);
            Backdrop(noteRoot, new Color(0f, 0f, 0f, .48f));
            var paperRect = Rect(noteRoot, "Paper", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(500, 500), new Vector2(0, 50));
            var image = Component<UnityEngine.UI.RawImage>(paperRect.gameObject); image.texture = paper; image.raycastTarget = false;
            var aspect = Component<UnityEngine.UI.AspectRatioFitter>(paperRect.gameObject);
            aspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.WidthControlsHeight;
            aspect.aspectRatio = (float)paper.width / paper.height;
            var ink = new Color(.07f, .045f, .02f, 1f);
            var noteTitle = Text(paperRect, "Title", house.body, new Vector2(.1f, .78f), new Vector2(.9f, .9f), 33f, ink);
            noteTitle.fontStyle = FontStyles.Bold;
            var rows = new TMP_Text[5];
            for (int i = 0; i < rows.Length; i++) rows[i] = Text(paperRect, "Entry" + (i + 1), house.body,
                new Vector2(.1f, .62f - i * .115f), new Vector2(.9f, .73f - i * .115f), 27f, ink);
            foreach (var row in rows) row.fontStyle = FontStyles.Bold;
            var noteClose = Button(noteRoot, "Close", house.body, new Vector2(0, -245), new Vector2(360, 48), out var noteCloseLabel);

            // All monologues reuse TicketConversation's NPC prefab; never create a second subtitle UI.
            var legacyThoughts = ui.transform.Find("CostNoteSubtitles");
            if (legacyThoughts != null)
            {
                Undo.RecordObject(legacyThoughts.gameObject, "Retire custom monologue subtitles");
                legacyThoughts.gameObject.SetActive(false);
            }

            flow.chapter = chapter; flow.investigation = house; flow.letters = house.letters;
            flow.timetableTarget = timetable; flow.ticketSellerTarget = ticket;
            flow.ticketLookAnchor = look; flow.ticketConversationFacing = facing;
            flow.dialogue = dialogue; flow.subtitles = subtitles;
            flow.timetable = timetableGroup; flow.timetableTitle = title; flow.timetableBody = facts;
            flow.timetableClose = close; flow.timetableCloseLabel = closeLabel;
            flow.monologue = null; flow.monologueBody = null;
            flow.noteClose = noteClose; flow.noteCloseLabel = noteCloseLabel; flow.ticketNextLabel = nextLabel;
            flow.noteView = view; flow.costNote = Chapter3NoteDefinition.FerryCost();
            flow.ticketLines = Enumerable.Range(0, 7).Select(i => new DialogueLine
            { textKey = "S08-TICKET-" + (i + 1).ToString("00"), cueId = "ticket-" + i, displaySeconds = 3f, afterSeconds = .15f }).ToArray();
            view.chapter = chapter; view.root = noteGroup; view.paper = image; view.title = noteTitle; view.rows = rows;
            title.text = "Island Ferry Timetable"; facts.text = ""; noteTitle.text = "";
            closeLabel.text = "Finish reading · E / Esc"; noteCloseLabel.text = "Put note away · Esc";
            foreach (var row in rows) { row.text = ""; row.gameObject.SetActive(false); }
            foreach (var group in new[] { timetableGroup, noteGroup })
            { group.alpha = 0f; group.interactable = group.blocksRaycasts = false; }
            Undo.RecordObject(panel, "Hide idle conversation"); panel.SetActive(false); noteClose.gameObject.SetActive(false);
            foreach (var obj in new UnityEngine.Object[] { chapter, timetable, ticket, flow, view, dialogue, subtitles }) EditorUtility.SetDirty(obj);
            foreach (var component in new UnityEngine.Component[] { timetable, ticket }) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            EditorSceneManager.MarkSceneDirty(scene); Undo.CollapseUndoOperations(undo);
            UnityEngine.Debug.Log("Ch3 ferry bound to existing TimeSign/seller Colliders; shared note uses " + PaperPath, flow);
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max, Vector2 size, Vector2 position)
        {
            var existing = parent.Find(name);
            var rect = existing != null ? existing.GetComponent<RectTransform>() : null;
            if (existing != null && rect == null) throw new InvalidOperationException("Expected UI RectTransform: " + name);
            if (rect == null)
            {
                var obj = new GameObject(name, typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(obj, "Create ferry UI");
                obj.transform.SetParent(parent, false); rect = obj.GetComponent<RectTransform>();
            }
            Undo.RecordObject(rect, "Configure ferry UI bounds"); rect.anchorMin = min; rect.anchorMax = max;
            rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = size; rect.anchoredPosition = position; return rect;
        }
        private static TMP_Text Text(Transform parent, string name, TMP_Text template, Vector2 min, Vector2 max, float size, Color color)
        {
            var rect = Rect(parent, name, min, max, Vector2.zero, Vector2.zero);
            var text = Component<TextMeshProUGUI>(rect.gameObject);
            text.font = template.font; text.fontSharedMaterial = template.fontSharedMaterial; text.color = color;
            text.fontSize = size; text.enableAutoSizing = true; text.fontSizeMax = size; text.fontSizeMin = size * .75f;
            text.textWrappingMode = TextWrappingModes.Normal; text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false; text.overflowMode = TextOverflowModes.Overflow; return text;
        }
        private static UnityEngine.UI.Button Button(Transform parent, string name, TMP_Text template,
            Vector2 position, Vector2 size, out TMP_Text label)
        {
            var rect = Rect(parent, name, new Vector2(.5f, .5f), new Vector2(.5f, .5f), size, position);
            var image = Component<UnityEngine.UI.Image>(rect.gameObject); image.color = new Color(.13f, .18f, .22f, 1f);
            var button = Component<UnityEngine.UI.Button>(rect.gameObject); button.targetGraphic = image;
            label = Text(rect, "Label", template, new Vector2(.03f, .05f), new Vector2(.97f, .95f), 24f, Color.white);
            label.alignment = TextAlignmentOptions.Center; return button;
        }
        private static void Backdrop(RectTransform rect, Color color)
        { var image = Component<UnityEngine.UI.Image>(rect.gameObject); image.color = color; image.raycastTarget = true; }
        private static Transform Anchor(Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            var anchor = parent.Find(name); if (anchor != null) return anchor;
            var obj = new GameObject(name); Undo.RegisterCreatedObjectUndo(obj, "Create conversation anchor");
            obj.transform.SetParent(parent, false); obj.transform.SetPositionAndRotation(position, rotation); return obj.transform;
        }
        private static T Component<T>(GameObject obj) where T : UnityEngine.Component
        { var c = obj.GetComponent<T>(); if (c == null) return Undo.AddComponent<T>(obj); Undo.RecordObject(c, "Configure ferry component"); return c; }
        private static void RequireCheckout()
        {
            var start = new ProcessStartInfo("p4", "fstat -T action \"" + ScenePath + "\"")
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
