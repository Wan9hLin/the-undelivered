#if UNITY_EDITOR
using System;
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
    public static class H3SaturdayV05Setup
    {
        [MenuItem("ImPossible/PostOffice/H3/Configure Saturday evening and formal V05")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var week = chapter.GetComponent<PostOfficeWeekController>();
            var evening = chapter.GetComponent<PostOfficeS02Controller>();
            var finale = chapter.GetComponent<PostOfficeFinaleController>();
            var clip = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>("Assets/PostOffice/Video/V05_v3.mp4");
            if (week == null || week.dayTransition == null || week.dayTransition.panel == null ||
                evening == null || finale == null || clip == null || clip.frameCount == 0 || chapter.doorViewPose == null)
                throw new InvalidOperationException("The existing weekday UI, evening lights, door view and imported V05 are required.");

            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure Saturday evening and formal V05");
            var saturday = chapter.GetComponent<PostOfficeSaturdayTransition>();
            if (saturday == null) saturday = Undo.AddComponent<PostOfficeSaturdayTransition>(chapter.gameObject);
            Undo.RecordObject(saturday, "Bind Saturday handoff");
            saturday.week = week; saturday.evening = evening;
            if (saturday.panel == null)
            {
                var existing = week.dayTransition.panel.transform.parent.Find("S04 Saturday Transition");
                if (existing != null) saturday.panel = existing.gameObject;
                else
                {
                    saturday.panel = UnityEngine.Object.Instantiate(week.dayTransition.panel, week.dayTransition.panel.transform.parent, false);
                    Undo.RegisterCreatedObjectUndo(saturday.panel, "Reuse weekday cover style");
                    saturday.panel.name = "S04 Saturday Transition";
                    saturday.panel.transform.SetAsLastSibling();
                }
            }
            saturday.cover = Equivalent(week.dayTransition.cover.transform, week.dayTransition.panel.transform,
                saturday.panel.transform).GetComponent<UnityEngine.UI.Image>();
            saturday.dayLabel = Equivalent(week.dayTransition.dayLabel.transform, week.dayTransition.panel.transform,
                saturday.panel.transform).GetComponent<TMP_Text>();
            if (saturday.cover == null) throw new InvalidOperationException("Saturday cover needs the original weekday Image.");
            saturday.saturdayLabel = "Saturday evening";
            saturday.fadeToBlackSeconds = .6f; saturday.blackHoldSeconds = .6f; saturday.revealSeconds = .8f;
            saturday.turnSeconds = 1.2f; saturday.frameSeconds = .6f; saturday.settleSeconds = .6f;
            Undo.RecordObject(saturday.dayLabel, "Clear Saturday edit preview");
            saturday.dayLabel.text = "";
            saturday.panel.SetActive(false);

            var playback = chapter.GetComponent<S1VideoPlayback>();
            if (playback == null) playback = Undo.AddComponent<S1VideoPlayback>(chapter.gameObject);
            Undo.RecordObject(week, "Bind Saturday transition");
            week.saturdayTransition = saturday;
            Undo.RecordObject(finale, "Bind formal V05");
            finale.video05Clip = clip; finale.video05Playback = playback;
            foreach (var item in new UnityEngine.Object[] { saturday, saturday.dayLabel, week, finale, playback })
            {
                EditorUtility.SetDirty(item);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
            Undo.CollapseUndoOperations(group);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Saturday / V05 configuration.");
            Debug.Log("Configured Saturday evening handoff (4.4s) and formal V05 (" + clip.length.ToString("F3") + "s).", finale);
        }

        private static Transform Equivalent(Transform source, Transform sourceRoot, Transform targetRoot)
        {
            string path = AnimationUtility.CalculateTransformPath(source, sourceRoot);
            var target = string.IsNullOrEmpty(path) ? targetRoot : targetRoot.Find(path);
            if (target == null) throw new InvalidOperationException("Missing copied weekday UI child: " + path);
            return target;
        }
    }
}
#endif
