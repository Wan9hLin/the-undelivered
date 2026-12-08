#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class H3S04AutomaticSetup
    {
        [MenuItem("ImPossible/PostOffice/H3/Configure S04 automatic montage")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            var week = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeWeekController>(true)).Single();
            if (week.timeline == null || week.coworkers == null || week.dayTransition == null || week.environment == null)
                throw new InvalidOperationException("Keep the existing S04 timeline, coworkers, day cover and weather references.");
            string timelinePath = AssetDatabase.GetAssetPath(week.timeline);
            foreach (string file in new[] { scene.path, timelinePath })
                if (string.IsNullOrEmpty(file) || (File.GetAttributes(file) & FileAttributes.ReadOnly) != 0)
                    throw new InvalidOperationException("Confirm p4 edit before configuring " + file);

            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure S04 automatic montage");
            Undo.RecordObject(week.timeline, "Set S04 clock");
            week.timeline.days = new[] { Cue("OST_S04_MON", 0f, 8f), Cue("OST_S04_TUE", 8f, 20f),
                Cue("OST_S04_WED", 20f, 29f), Cue("OST_S04_THU", 29f, 39f), Cue("OST_S04_FRI", 39f, 49f) };
            week.timeline.events = new[] { Cue("TUE", 11.2f, 14.7f), Cue("WED", 20f, 29f),
                Cue("THU", 31.2f, 37.4f), Cue("FRI", 39f, 44f), Cue("VIBRATION", 39f, 41f), Cue("VOICEMAIL", 41f, 49f) };
            week.timeline.duration = 49f;
            var director = week.GetComponent<PostOfficeWeekCameraDirector>();
            if (director == null) director = Undo.AddComponent<PostOfficeWeekCameraDirector>(week.gameObject);
            Undo.RecordObject(director, "Bind S04 camera");
            director.week = week; director.controlGate = week.controlGate;
            director.turnSeconds = 1.2f; director.deskHoldAfterReveal = .6f;
            director.thunderDelay = 2.2f; director.exitLookHold = .2f; director.windowHoldSeconds = 1.5f;
            director.coworkerEyeHeight = 1.4f; director.searchYaw = new Vector2(-18f, 18f);
            Undo.RecordObject(week, "Bind S04 direction"); week.cameraDirector = director;
            Undo.RecordObject(week.coworkers, "Set S04 coworker timing");
            week.coworkers.tuesdayWalkSeconds = 2.1f; week.coworkers.tuesdayDepartureGap = .85f;
            Undo.RecordObject(week.chapter, "Mirror S04 message timing");
            week.chapter.config.vibrationWindow = new Vector2(39f, 41f);
            week.chapter.config.voicemailWindow = new Vector2(41f, 49f);
            foreach (var item in new UnityEngine.Object[] { week.timeline, week, director, week.coworkers, week.chapter })
                EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssetIfDirty(week.timeline);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save S04 automatic references.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured S04: 49 seconds, automatic mail, weekday camera direction and optional Friday phone.", week);
        }

        private static PostOfficeWeekCue Cue(string key, float start, float end) =>
            new PostOfficeWeekCue { key = key, start = start, end = end };
    }
}
#endif
