using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.H5;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class H5S10CoworkerSetup
    {
        [MenuItem("ImPossible/PostOffice/H5/Configure S10 Coworker and Clock")]
        public static void Configure()
        {
            var current = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || current.path != PostOfficeS10Entry.ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(current.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var components = current.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
            var owner = components.OfType<PostOfficeS10Controller>().Single();
            var scene = owner.scenePresentation;
            var source = components.OfType<PostOfficeWeekCoworkers>().Single();
            if (scene == null || scene.coworker == null || scene.tableClock == null || source.actors.Length == 0 ||
                scene.approachRoute == null || scene.approachRoute.Length < 2 || scene.coworkerApproach == null)
                throw new InvalidOperationException("Keep the existing S10 model, route, clock and scene references.");
            var presenter = owner.GetComponent<PostOfficeS10Coworker>();
            if (presenter == null) presenter = Undo.AddComponent<PostOfficeS10Coworker>(owner.gameObject);
            Undo.RecordObject(presenter, "Configure S10 coworker and clock");
            Undo.RecordObject(owner, "Bind S10 coworker");
            presenter.owner = owner; presenter.scene = scene; owner.coworkerPresentation = presenter;
            if (presenter.walk == null)
                presenter.walk = Retarget(source.actors[0].walk, scene.coworker.transform,
                    "Assets/PostOffice/Animations/H5/S10_YoungClerk_Walk.anim");
            if (presenter.conversation == null)
            {
                presenter.conversation = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/InGameAnimation/S10/S10_Coworker_TalkGesture.anim");
                if (presenter.conversation == null)
                    presenter.conversation = Retarget(source.actors[0].conversation, scene.coworker.transform,
                        "Assets/PostOffice/Animations/H5/S10_YoungClerk_Conversation.anim");
            }
            if (presenter.listening == null)
                presenter.listening = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/InGameAnimation/S10/S10_Coworker_TalkSubtle.anim");
            if (presenter.listening == null)
                throw new InvalidOperationException("Keep the authored S10 listening animation.");
            presenter.secondHand = scene.tableClock.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "SeecondArm" || t.name.IndexOf("secondarm", StringComparison.OrdinalIgnoreCase) >= 0);
            var clock = scene.tableClock.GetComponent<S1TimePassage>();
            if (clock != null) { presenter.secondHandAxis = clock.handAxis; presenter.negativeIsClockwise = clock.negativeIsClockwise; }
            if (presenter.tickSource == null) presenter.tickSource = Undo.AddComponent<AudioSource>(scene.tableClock.gameObject);
            if (presenter.voiceSource == null) presenter.voiceSource = Undo.AddComponent<AudioSource>(owner.gameObject);
            var audio = owner.opening.audioFeedback.router;
            ConfigureSource(presenter.tickSource, audio.Group(SharedAudioBus.SFX), true, .45f);
            ConfigureSource(presenter.voiceSource, audio.Group(SharedAudioBus.VO), false, 1f);
            if (presenter.tickClip == null)
                presenter.tickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PostOffice/Sound/S10_Clock_Loop.wav");
            if (presenter.tickSource.clip == null) presenter.tickSource.clip = presenter.tickClip;
            // Keep custom recordings; the loop above is derived from the supplied S10Clock.wav.
            EditorUtility.SetDirty(presenter); EditorUtility.SetDirty(owner);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(current);
            if (!EditorSceneManager.SaveScene(current)) throw new InvalidOperationException("Could not save S10 coworker configuration.");
            Debug.Log("Configured the S10 coworker, standing animation and desktop clock.", presenter);
        }
        private static void ConfigureSource(AudioSource source, UnityEngine.Audio.AudioMixerGroup group, bool loop, float volume)
        {
            Undo.RecordObject(source, "Configure dedicated S10 source");
            source.playOnAwake = false; source.loop = loop; source.spatialBlend = 0f; source.volume = volume;
            source.outputAudioMixerGroup = group; EditorUtility.SetDirty(source);
        }
        private static AnimationClip Retarget(AnimationClip source, Transform actor, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null) return existing;
            if (source == null) throw new InvalidOperationException("Missing existing coworker source clip.");
            var clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(path), legacy = true,
                frameRate = source.frameRate, wrapMode = WrapMode.Loop };
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                var target = binding;
                const string prefix = "Visual - Coworker/";
                if (target.path.StartsWith(prefix, StringComparison.Ordinal)) target.path = target.path.Substring(prefix.Length);
                if (actor.Find(target.path) == null) throw new InvalidOperationException("S10 model is missing animated bone " + target.path);
                AnimationUtility.SetEditorCurve(clip, target, AnimationUtility.GetEditorCurve(source, binding));
            }
            clip.EnsureQuaternionContinuity(); AssetDatabase.CreateAsset(clip, path); return clip;
        }
    }
}
