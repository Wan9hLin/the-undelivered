using System;
using System.Collections.Generic;
using ImPossible.CompactDistrict;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ImPossible.EditorTools
{
    [CustomEditor(typeof(FontManager))]
    public sealed class FontManagerEditor : UnityEditor.Editor
    {
        private const string UndoName = "Replace Scene UI Fonts";
        private Button replaceButton;
        private HelpBox scope;
        private HelpBox feedback;

        private void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeChanged;
        private void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayModeChanged;

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            scope = new HelpBox(string.Empty, HelpBoxMessageType.Info);
            root.Add(scope);
            replaceButton = new Button(ReplaceSceneFonts) { text = "Replace Scene UI Fonts" };
            root.Add(replaceButton);
            feedback = new HelpBox(string.Empty, HelpBoxMessageType.Info) { visible = false };
            root.Add(feedback);
            root.TrackPropertyValue(serializedObject.FindProperty("targetFont"), _ => RefreshAvailability());
            RefreshAvailability();
            return root;
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (feedback != null) feedback.visible = false;
            RefreshAvailability();
        }

        private void RefreshAvailability()
        {
            if (replaceButton == null || target == null) return;
            var manager = (FontManager)target;
            bool validScene = TryGetScene(manager, out var scene, out string issue);
            bool transitioning = EditorApplication.isPlayingOrWillChangePlaymode != EditorApplication.isPlaying;
            replaceButton.SetEnabled(validScene && manager.TargetFont != null && !transitioning);
            string mode = EditorApplication.isPlaying
                ? "Play Mode: temporary changes only. Stop Play to restore the Edit Mode state."
                : "Edit Mode: supports one-step Undo. Save the scene manually to keep changes.";
            scope.text = $"Scene: {(validScene ? scene.name : "none")}\n" +
                "Replaces all existing TextMeshProUGUI in this scene, including inactive objects. " +
                "Later-created text needs another click. Uses the new font's default material.\n" + mode;
            if (!validScene) scope.text += "\n" + issue;
            else if (transitioning) scope.text += "\nWait for the Play Mode transition to finish.";
            else if (manager.TargetFont == null) scope.text += "\nAssign a TMP Font Asset first (not a TTF file).";
        }

        private void ReplaceSceneFonts()
        {
            serializedObject.ApplyModifiedProperties();
            serializedObject.Update();
            var manager = target as FontManager;
            if (!TryGetScene(manager, out var scene, out string issue))
            {
                ShowFeedback(issue, true);
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode != EditorApplication.isPlaying)
            {
                ShowFeedback("Wait for the Play Mode transition to finish.", true);
                return;
            }
            var font = manager.TargetFont;
            if (font == null || font.material == null || font.atlasTexture == null)
            {
                ShowFeedback("Assign a TMP Font Asset with a valid atlas texture and material first.", true);
                return;
            }

            var candidates = new List<TextMeshProUGUI>();
            int found = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (text == null || text.gameObject.scene != scene || EditorUtility.IsPersistent(text)) continue;
                    found++;
                    if (text.font != font) candidates.Add(text);
                }
            }
            if (candidates.Count == 0)
            {
                ShowFeedback($"Changed 0 of {found} UI texts in {scene.name}. No changes needed.");
                return;
            }

            bool playing = EditorApplication.isPlaying;
            int undoGroup = -1;
            if (!playing)
            {
                Undo.IncrementCurrentGroup();
                undoGroup = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName(UndoName);
                Undo.RecordObjects(candidates.ToArray(), UndoName);
            }
            int changed = 0;
            try
            {
                foreach (var text in candidates)
                {
                    text.font = font;
                    text.fontSharedMaterial = font.material;
                    if (!playing && PrefabUtility.IsPartOfPrefabInstance(text))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(text);
                    changed++;
                }
                if (!playing)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    Undo.FlushUndoRecordObjects();
                    Undo.CollapseUndoOperations(undoGroup);
                }
                SceneView.RepaintAll();
                ShowFeedback($"Changed {changed} of {found} UI texts in {scene.name} to {font.name}. " +
                    (playing ? "Temporary Play Mode changes; newly created text needs another click."
                        : "One Undo restores this batch. Save the scene to keep it."));
            }
            catch (Exception exception)
            {
                if (!playing)
                {
                    Undo.FlushUndoRecordObjects();
                    Undo.RevertAllDownToGroup(undoGroup);
                }
                ShowFeedback((playing ? $"Stopped after {changed} temporary replacements. " : "Replacement rolled back. ") +
                    exception.Message, true);
            }
        }

        private static bool TryGetScene(FontManager manager, out Scene scene, out string issue)
        {
            scene = manager != null ? manager.gameObject.scene : default;
            if (manager == null || EditorUtility.IsPersistent(manager) || !scene.IsValid() || !scene.isLoaded ||
                EditorSceneManager.IsPreviewScene(scene) || PrefabStageUtility.GetPrefabStage(manager.gameObject) != null)
            {
                issue = "Attach the Font Manager to an object in a loaded scene. Prefab assets and Prefab Mode are excluded.";
                return false;
            }
            issue = null;
            return true;
        }

        private void ShowFeedback(string message, bool warning = false)
        {
            if (feedback == null) return;
            feedback.text = message;
            feedback.messageType = warning ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info;
            feedback.visible = true;
        }

    }
}
