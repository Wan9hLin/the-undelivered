using System;
using System.IO;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Binds the authored desktop clock without replacing art or rebuilding the office.</summary>
    public static class S1TimePassageSetup
    {
        [MenuItem("Tools/ImPossible/PostOffice/Configure S01 Time Passage")]
        public static void Configure()
        {
            if (Application.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Exit Play and finish script import before configuring S01 time passage.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open the checked-out PostOffice scene first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before saving time passage.");
            var opening = UnityEngine.Object.FindFirstObjectByType<S1OpeningController>();
            var chapter = UnityEngine.Object.FindFirstObjectByType<PostOfficeChapterOneController>();
            var s02 = UnityEngine.Object.FindFirstObjectByType<PostOfficeS02Controller>();
            var clock = GameObject.Find("H3 Chapter Flow/Clock");
            if (opening == null || chapter == null || s02 == null || s02.eveningSun == null || clock == null)
                throw new InvalidOperationException("The office opening, chapter, daylight and authored Clock are required.");
            var model = clock.transform.Find("QuartzClock_FBX");
            var hour = model != null ? model.Find("HourArm") : null;
            var minute = model != null ? model.Find("MinuteArm") : null;
            if (hour == null || minute == null)
                throw new InvalidOperationException("The desktop clock must retain its independent HourArm and MinuteArm.");
            var motion = clock.GetComponent<S1TimePassage>();
            if (motion == null) motion = Undo.AddComponent<S1TimePassage>(clock);
            Undo.RecordObject(motion, "Bind S01 time passage");
            motion.opening = opening;
            motion.chapter = chapter;
            motion.daylight = s02.eveningSun;
            motion.hourHand = hour;
            motion.minuteHand = minute;
            motion.handAxis = Vector3.right;
            motion.hourZeroEuler = motion.minuteZeroEuler = Vector3.zero;
            motion.negativeIsClockwise = true;
            EditorUtility.SetDirty(motion);
            if (PrefabUtility.IsPartOfPrefabInstance(motion))
                PrefabUtility.RecordPrefabInstancePropertyModifications(motion);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("PostOffice scene save failed.");
            Debug.Log("S01 time passage bound to the original desktop clock and daylight; art transforms are retained.", motion);
        }
    }
}
