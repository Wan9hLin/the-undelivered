#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace ImPossible.PostOffice.Editor
{
    public static class ChapterOneFormalVideosSetup
    {
        [MenuItem("ImPossible/PostOffice/H3/Configure updated V01 and formal V03-V04")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var videos = chapter.GetComponent<PostOfficeChapterVideoController>();
            VideoClip Clip(string name)
            {
                var clip = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/PostOffice/Video/" + name + ".mp4");
                if (clip == null || clip.frameCount == 0) throw new InvalidOperationException("Imported video required: " + name);
                return clip;
            }
            var v01 = Clip("V01_new"); var v03 = Clip("V03"); var v04 = Clip("V04");
            if (chapter.opening == null || videos == null || videos.presenter == null)
                throw new InvalidOperationException("Existing opening, chapter-video controller and presenter required.");
            if (chapter.opening.video01Clip == v01 && videos.video03Clip == v03 && videos.video04Clip == v04 &&
                videos.formalPlayback != null)
            {
                Debug.Log("Updated V01 and formal V03/V04 already configured.", videos);
                return;
            }
            if (scene.isDirty && !EditorUtility.DisplayDialog("Save existing PostOffice changes?",
                "Configuring these videos also saves your current scene edits. Continue?", "Apply and save", "Cancel")) return;

            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure updated chapter-one videos");
            Undo.RecordObject(chapter.opening, "Bind latest V01");
            Undo.RecordObject(videos, "Bind formal V03/V04");
            var playback = videos.formalPlayback;
            if (playback == null)
            {
                var target = chapter.transform.Find("V03 V04 Formal Playback");
                if (target == null)
                {
                    var child = new GameObject("V03 V04 Formal Playback");
                    Undo.RegisterCreatedObjectUndo(child, "Create dedicated V03/V04 playback");
                    child.transform.SetParent(chapter.transform, false);
                    target = child.transform;
                }
                playback = target.GetComponent<S1VideoPlayback>();
                if (playback == null) playback = Undo.AddComponent<S1VideoPlayback>(target.gameObject);
            }
            chapter.opening.video01Clip = v01;
            videos.video03Clip = v03; videos.video04Clip = v04; videos.formalPlayback = playback;
            foreach (var item in new UnityEngine.Object[] { chapter.opening, videos, playback })
            {
                EditorUtility.SetDirty(item);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
            Undo.CollapseUndoOperations(group); Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save formal video references.");
            Debug.Log("Configured V01_new, V03 and V04. Existing V00/V02/V05 and storyboard fallback kept.", videos);
        }
    }
}
#endif
