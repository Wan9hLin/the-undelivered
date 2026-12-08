using System;
using ImPossible.Shared;
using UnityEngine;
using UnityEngine.Events;

namespace ImPossible.PostOffice.S1
{
    /// <summary>Publishes real S01 boundaries; owns no letter or Kx story logic.</summary>
    public sealed class S1SharedBridge : MonoBehaviour
    {
        [Serializable] public sealed class VideoEvent : UnityEvent<string> { }
        public S1OpeningController opening;
        public UnityEvent onRunStarted = new UnityEvent();
        public UnityEvent onTutorialCompleted = new UnityEvent();
        public VideoEvent onVideoStarted = new VideoEvent();
        public VideoEvent onVideoCompleted = new VideoEvent();
        public UnityEvent onOpeningCompleted = new UnityEvent();
        private S1OpeningController subscribed;
        private SharedGameSession session;

        private void OnEnable() { if (opening != null) Connect(opening); }
        public void Connect(S1OpeningController controller)
        {
            Disconnect(); opening = controller; session = SharedGameSession.Ensure();
            if (controller == null || !isActiveAndEnabled) return;
            subscribed = controller;
            subscribed.RunStarted += RunStarted;
            subscribed.TutorialCompleted += TutorialCompleted;
            subscribed.VideoStarted += VideoStarted;
            subscribed.VideoCompleted += VideoCompleted;
            subscribed.OpeningCompleted += OpeningCompleted;
        }
        private void OnDisable() => Disconnect();
        private void Disconnect()
        {
            if (subscribed == null) return;
            subscribed.RunStarted -= RunStarted; subscribed.TutorialCompleted -= TutorialCompleted;
            subscribed.VideoStarted -= VideoStarted; subscribed.VideoCompleted -= VideoCompleted;
            subscribed.OpeningCompleted -= OpeningCompleted; subscribed = null;
        }
        private void RunStarted() { session.BeginNewRun(); session.EnterSegment("S01", "INTRO"); onRunStarted.Invoke(); }
        private void TutorialCompleted()
        {
            session.State.TrySetBool(SharedStateStore.TutorialDone, true);
            session.EnterSegment("S01", "EXTRA"); onTutorialCompleted.Invoke();
        }
        private void VideoStarted(string id) { session.EnterSegment("S01", id); onVideoStarted.Invoke(id); }
        private void VideoCompleted(string id) => onVideoCompleted.Invoke(id);
        private void OpeningCompleted() { session.EnterSegment("S01", "COMPLETE"); onOpeningCompleted.Invoke(); }
    }
}
