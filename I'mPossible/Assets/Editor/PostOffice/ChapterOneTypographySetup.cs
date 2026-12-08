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
    public static class ChapterOneTypographySetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string FontPath = "Assets/Fonts/AlegreyaSans-BoldItalic SDF.asset";
        private const string TimeDateFontPath = "Assets/Fonts/AlegreyaSans-Bold SDF.asset";
        private const string PromptMaterialPath = "Assets/PostOffice/H3/ChapterOne_UI_Readable.mat";

        // Explicit pre-readability sizes make the menu repeatable without multiplying again.
        private static readonly Dictionary<string, float> SceneUISizes = new Dictionary<string, float>
        {
            { "V05 Boundary Title", 42f }, { "Envelope Label", 32f }, { "Video Title", 46f },
            { "Video Subtitle", 28f }, { "S02 Absolute Subtitle", 34f }, { "Unknown Address", 34f },
            { "S03 Absolute Subtitle", 34f }, { "Address Or Note", 34f }, { "S04 V05 Absolute Subtitle", 34f },
            { "Boundary Video Title", 46f }, { "S04 Voicemail Subtitle", 27f }, { "Sender and Playback", 25f },
            { "S02 Phone Notification", 26f }, { "S04 Phone Notification", 26f },
            { "Message Text", 34f }, { "X", 36f }
        };

        private static bool IsScenePrompt(TMP_Text text) =>
            text.name == "S02 Phone Notification" || text.name == "S04 Phone Notification";

        private static Material TextMaterial(TMP_Text text, S1OpeningController opening, TMP_FontAsset font) =>
            IsScenePrompt(text) && opening.chapterPromptMaterial != null ? opening.chapterPromptMaterial : font.material;

        [MenuItem("ImPossible/PostOffice/H3/Apply chapter-one text font (keep time and dates)")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var chapter = scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var s02 = chapter.GetComponent<PostOfficeS02Controller>();
            var week = chapter.GetComponent<PostOfficeWeekController>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (chapter.opening == null || font == null || font.material == null || s02 == null ||
                s02.timeCaption == null || week == null || week.weekdayText == null ||
                week.dayTransition == null || week.dayTransition.dayLabel == null ||
                week.saturdayTransition == null || week.saturdayTransition.dayLabel == null)
                throw new InvalidOperationException("The existing chapter, font, time and date references are required.");
            if (scene.isDirty && !EditorUtility.DisplayDialog("Save existing PostOffice changes?",
                "Applying the font also saves your current scene edits. Continue?", "Apply and save", "Cancel"))
                return;

            var excluded = new HashSet<TMP_Text>
            {
                s02.timeCaption, week.weekdayText, week.dayTransition.dayLabel, week.saturdayTransition.dayLabel
            };
            var texts = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TMP_Text>(true))
                .Where(t => !excluded.Contains(t) && (t.font != font || t.fontSharedMaterial != TextMaterial(t, chapter.opening, font))).ToArray();
            bool bindFont = chapter.opening.chapterTextFont != font;
            if (!bindFont && texts.Length == 0)
            {
                Debug.Log("Chapter-one text font already applied; time and date fonts preserved.", chapter);
                return;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply chapter-one text font");
            if (bindFont)
            {
                Undo.RecordObject(chapter.opening, "Bind chapter text font");
                chapter.opening.chapterTextFont = font;
                EditorUtility.SetDirty(chapter.opening);
                PrefabUtility.RecordPrefabInstancePropertyModifications(chapter.opening);
            }
            foreach (var text in texts)
            {
                Undo.RecordObject(text, "Replace non-time text font");
                text.font = font;
                text.fontSharedMaterial = TextMaterial(text, chapter.opening, font);
                EditorUtility.SetDirty(text);
                PrefabUtility.RecordPrefabInstancePropertyModifications(text);
            }
            Undo.CollapseUndoOperations(group);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save chapter text fonts.");
            Debug.Log("Updated " + texts.Length + " chapter texts; time and date fonts, text sizes and layout settings preserved.", chapter);
        }

        [MenuItem("ImPossible/PostOffice/H3/Apply S01-S02 time and S04 date font (Bold)")]
        public static void ConfigureTimeAndDateFonts()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var s02 = chapter.GetComponent<PostOfficeS02Controller>();
            var week = chapter.GetComponent<PostOfficeWeekController>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TimeDateFontPath);
            if (chapter.opening == null || s02 == null || s02.timeCaption == null ||
                week == null || week.dayTransition == null || week.dayTransition.dayLabel == null ||
                week.saturdayTransition == null || week.saturdayTransition.dayLabel == null || font == null || font.material == null)
                throw new InvalidOperationException("The existing chapter, S02 time, black-screen date labels and Bold font are required.");
            var labels = new[] { s02.timeCaption, week.dayTransition.dayLabel, week.saturdayTransition.dayLabel };
            var changed = labels.Where(t => t.font != font || t.fontSharedMaterial != font.material).ToArray();
            bool bindFont = chapter.opening.timeCardFont != font;
            if (!bindFont && changed.Length == 0)
            {
                Debug.Log("S01-S02 time and S04 black-screen date font already applied.", chapter);
                return;
            }
            if (scene.isDirty && !EditorUtility.DisplayDialog("Save existing PostOffice changes?",
                "Applying time/date fonts also saves your current scene edits. Continue?", "Apply and save", "Cancel")) return;

            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply S01-S02 time and S04 date font");
            if (bindFont)
            {
                Undo.RecordObject(chapter.opening, "Bind independent S01 time font");
                chapter.opening.timeCardFont = font;
                EditorUtility.SetDirty(chapter.opening);
                PrefabUtility.RecordPrefabInstancePropertyModifications(chapter.opening);
            }
            foreach (var label in changed)
            {
                Undo.RecordObject(label, "Apply Bold time/date font");
                label.font = font; label.fontSharedMaterial = font.material;
                EditorUtility.SetDirty(label);
                PrefabUtility.RecordPrefabInstancePropertyModifications(label);
            }
            Undo.CollapseUndoOperations(group); Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save time/date font configuration.");
            Debug.Log("Configured S01-S02 time and S04 black-screen dates with Alegreya Sans Bold; size, color and layout preserved.", chapter);
        }

        [MenuItem("ImPossible/PostOffice/H3/Apply chapter-one UI readability (keep time, dates and stamps)")]
        public static void ConfigureReadability()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var s02 = chapter.GetComponent<PostOfficeS02Controller>();
            var week = chapter.GetComponent<PostOfficeWeekController>();
            if (chapter.opening == null || chapter.opening.chapterTextFont == null || s02 == null || s02.timeCaption == null ||
                week == null || week.weekdayText == null || week.dayTransition == null || week.dayTransition.dayLabel == null ||
                week.saturdayTransition == null || week.saturdayTransition.dayLabel == null)
                throw new InvalidOperationException("Configure the existing chapter font, time and date references first.");
            var excluded = new HashSet<TMP_Text> { s02.timeCaption, week.weekdayText, week.dayTransition.dayLabel, week.saturdayTransition.dayLabel };
            var texts = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TextMeshProUGUI>(true))
                .Where(t => !excluded.Contains(t)).ToArray();
            foreach (var text in texts)
                if (!SceneUISizes.ContainsKey(text.name))
                    throw new InvalidOperationException("No explicit UI size baseline for " + text.name + "; preserve it and review the size table first.");
            if (scene.isDirty && !EditorUtility.DisplayDialog("Save existing PostOffice changes?",
                "Applying readability also saves your current scene edits. Continue?", "Apply and save", "Cancel")) return;

            var font = chapter.opening.chapterTextFont;
            var material = AssetDatabase.LoadAssetAtPath<Material>(PromptMaterialPath);
            if (material == null)
            {
                if (File.Exists(PromptMaterialPath)) throw new InvalidOperationException("The prompt material exists but could not be loaded.");
                if (!font.material.HasProperty("_OutlineWidth") || !font.material.HasProperty("_OutlineColor"))
                    throw new InvalidOperationException("The chapter font requires its existing SDF outline shader.");
                material = new Material(font.material) { name = "ChapterOne_UI_Readable" };
                material.SetColor("_OutlineColor", new Color32(22, 28, 38, 255));
                material.SetFloat("_OutlineWidth", .1f);
                if (material.HasProperty("_OutlineSoftness")) material.SetFloat("_OutlineSoftness", 0f);
                AssetDatabase.CreateAsset(material, PromptMaterialPath);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            if (material.shader != font.material.shader || material.GetTexture("_MainTex") != font.material.GetTexture("_MainTex"))
                throw new InvalidOperationException("The prompt preset must use the chapter font's shader and atlas.");

            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply chapter-one UI readability");
            bool changed = false;
            if (chapter.opening.chapterPromptMaterial != material)
            {
                Undo.RecordObject(chapter.opening, "Bind prompt outline preset");
                chapter.opening.chapterPromptMaterial = material;
                EditorUtility.SetDirty(chapter.opening);
                PrefabUtility.RecordPrefabInstancePropertyModifications(chapter.opening);
                changed = true;
            }
            foreach (var text in texts)
            {
                float size = S1OpeningController.ChapterUISize(SceneUISizes[text.name]);
                Color color = S1OpeningController.ChapterUIForeground(text.color);
                var targetMaterial = IsScenePrompt(text) ? material : text.fontSharedMaterial;
                if (Mathf.Approximately(text.fontSize, size) && text.color == color && text.fontSharedMaterial == targetMaterial) continue;
                Undo.RecordObject(text, "Apply UI size and foreground");
                text.fontSize = size; text.color = color; text.fontSharedMaterial = targetMaterial;
                EditorUtility.SetDirty(text);
                PrefabUtility.RecordPrefabInstancePropertyModifications(text);
                changed = true;
            }
            foreach (var button in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<UnityEngine.UI.Button>(true)))
            {
                if (!(button.targetGraphic is TextMeshProUGUI target) || !texts.Contains(target)) continue;
                var colors = button.colors; var readable = colors;
                readable.normalColor = S1OpeningController.ChapterUIForeground(colors.normalColor);
                readable.highlightedColor = S1OpeningController.ChapterUIForeground(colors.highlightedColor);
                readable.pressedColor = S1OpeningController.ChapterUIForeground(colors.pressedColor);
                readable.selectedColor = S1OpeningController.ChapterUIForeground(colors.selectedColor);
                readable.disabledColor = S1OpeningController.ChapterUIForeground(colors.disabledColor);
                if (colors.Equals(readable)) continue;
                Undo.RecordObject(button, "Preserve readable close-button text colors");
                button.colors = readable;
                EditorUtility.SetDirty(button);
                PrefabUtility.RecordPrefabInstancePropertyModifications(button);
                changed = true;
            }
            Undo.CollapseUndoOperations(group); Undo.FlushUndoRecordObjects();
            if (!changed) { Debug.Log("Chapter-one UI readability already applied; no repeated size increase.", chapter); return; }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save chapter UI readability.");
            Debug.Log("Applied +10% UI text sizes and cool-white prompts; time, date, stamp and crosshair settings preserved.", chapter);
        }
    }
}
#endif
