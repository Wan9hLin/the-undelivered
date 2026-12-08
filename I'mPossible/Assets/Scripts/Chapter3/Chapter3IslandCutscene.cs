using System;
using ImPossible.CompactDistrict;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEngine;
using UnityEngine.Video;

namespace ImPossible.Chapter3
{
    internal sealed class Chapter3IslandCutscene : IDisposable
    {
        private const string ClipPath = "Video/Ch3IslandEnding";

        private GameObject root;
        private SharedSequenceDefinition definition;
        private S1VideoPlayback playback;
        private S1VideoPlayback.Playback run;
        private string startupFailure;
        private bool transportPaused;

        public bool IsDone => startupFailure != null || run?.IsDone == true;
        public string Failure => startupFailure ?? (run?.Succeeded == false
            ? run.Failure ?? "The island cutscene was interrupted." : null);

        public void Begin(Chapter3Foundation chapter, Transform cover)
        {
            try
            {
                var clip = Resources.Load<VideoClip>(ClipPath);
                if (clip == null) throw new InvalidOperationException("Missing island cutscene at Resources/" + ClipPath + ".mp4.");

                root = FullPanel(cover, "Ch3 Island Cutscene");
                var panel = FullPanel(root.transform, "Island Movie");
                var presenter = root.AddComponent<SharedSequencePresenter>();
                presenter.controlGate = chapter.controlGate;
                presenter.Bind(panel, null, null, null);
                // Movie completion owns the transition, including any time spent preparing the decoder.
                definition = ScriptableObject.CreateInstance<SharedSequenceDefinition>();
                definition.hideFlags = HideFlags.DontSave;
                definition.sequenceId = "V10_A";
                definition.duration = float.MaxValue;
                definition.fadeOutSeconds = 0f;
                playback = root.AddComponent<S1VideoPlayback>();
                run = playback.Begin(clip, presenter, presenter.Play(definition),
                    chapter.audioFeedback?.router, S1VideoPlayback.Framing.Letterbox);
            }
            catch (Exception error)
            {
                startupFailure = "The island cutscene could not start. " + error.Message;
            }
        }

        private static GameObject FullPanel(Transform parent, string name)
        {
            var rect = DistrictDeliveryUI.Rect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect.gameObject;
        }

        public void Update(bool paused)
        {
            if (run == null || run.IsDone || !run.Started || run.Player == null) return;
            if (paused)
            {
                if (transportPaused || !run.Player.isPlaying) return;
                transportPaused = true;
                run.Player.Pause();
                foreach (var audio in run.AudioSources) audio.Pause();
                return;
            }
            if (transportPaused)
            {
                transportPaused = false;
                run.Player.Play();
                foreach (var audio in run.AudioSources) audio.UnPause();
            }
        }

        public void Dispose()
        {
            if (playback != null) playback.Cancel();
            if (root != null)
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
            if (definition != null) UnityEngine.Object.Destroy(definition);
        }
    }
}
