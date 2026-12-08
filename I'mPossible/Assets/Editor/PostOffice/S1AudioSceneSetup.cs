#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Assigns the delivered clips and existing buses without changing other office objects.</summary>
    public static class S1AudioSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string SoundPath = "Assets/PostOffice/Sound/";

        [MenuItem("ImPossible/PostOffice/S01/Configure delivered office sounds")]
        public static void Configure()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(ScenePath) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before audio setup.");
            var opening = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<S1OpeningController>(true)).Single();
            var clips = new[] { "AMB_S01_OFFICE_ROOM", "SFX_S01_DISTANT_FOOTSTEPS", "SFX_LETTER_PICKUP",
                "SFX_LETTER_FLIP", "SFX_LETTER_DROP", "SFX_STAMP_IMPACT", "SFX_STAMP_WRONG", "SFX_BASKET_DROP" }
                .Select(name => AssetDatabase.LoadAssetAtPath<AudioClip>(SoundPath + name + ".wav")).ToArray();
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Shared/H1/H1SharedAudio.mixer");
            if (clips.Any(clip => clip == null) || mixer == null)
                throw new InvalidOperationException("Import the eight delivered office wav clips and H1 Mixer first.");
            var groups = mixer.FindMatchingGroups("").ToDictionary(group => group.name);
            foreach (string name in new[] { "MUSIC", "AMBIENT", "SFX", "VO", "PA" })
                if (!groups.ContainsKey(name)) throw new InvalidOperationException("H1 Mixer is missing " + name);

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure delivered S01 office sounds");
            var rootTransform = opening.transform.Find("PostOffice Audio");
            var audioObject = rootTransform == null ? Child("PostOffice Audio", opening.transform) : rootTransform.gameObject;
            var audio = Component<S1AudioFeedback>(audioObject);
            var router = Component<SharedAudioRouter>(audioObject);
            Undo.RecordObject(router, "Assign existing H1 audio buses");
            router.mixer = mixer;
            router.music = groups["MUSIC"]; router.ambient = groups["AMBIENT"];
            router.sfx = groups["SFX"]; router.vo = groups["VO"]; router.pa = groups["PA"];
            Undo.RecordObject(audio, "Assign delivered office clips");
            audio.router = router;
            audio.officeRoom = clips[0]; audio.distantFootsteps = clips[1]; audio.letterPickup = clips[2];
            audio.letterFlip = clips[3]; audio.letterDrop = clips[4]; audio.stampImpact = clips[5];
            audio.stampWrong = clips[6]; audio.basketDrop = clips[7];
            audio.roomSource = Source(audioObject.transform, "AMBIENT Office Room", groups["AMBIENT"], clips[0], true);
            audio.footstepSource = Source(audioObject.transform, "AMBIENT Distant Footsteps", groups["AMBIENT"], clips[1], false);
            audio.interactionSource = Source(audioObject.transform, "SFX Desk Interactions", groups["SFX"], null, false);
            Undo.RecordObject(opening, "Bind S01 audio feedback");
            opening.audioFeedback = audio;
            EditorUtility.SetDirty(audio); EditorUtility.SetDirty(router); EditorUtility.SetDirty(opening);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("PostOffice did not save after audio configuration.");
            Undo.CollapseUndoOperations(undoGroup);
            Debug.Log("S01 audio configured: eight clips, two AMBIENT sources, one SFX source; Play On Awake off. Existing audio levels preserved on repeated setup.");
        }

        private static GameObject Child(string name, Transform parent)
        {
            var child = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(child, "Add office audio object");
            child.transform.SetParent(parent, false);
            return child;
        }

        private static T Component<T>(GameObject owner) where T : Component
        {
            var existing = owner.GetComponent<T>();
            return existing != null ? existing : Undo.AddComponent<T>(owner);
        }

        private static AudioSource Source(Transform parent, string name, AudioMixerGroup group, AudioClip clip, bool loop)
        {
            var child = parent.Find(name);
            var source = Component<AudioSource>(child == null ? Child(name, parent) : child.gameObject);
            Undo.RecordObject(source, "Route dedicated office audio source");
            source.outputAudioMixerGroup = group;
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 1f;
            EditorUtility.SetDirty(source);
            return source;
        }
    }
}
#endif
