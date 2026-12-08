using System;
using ImPossible.Shared.Session;
using UnityEngine;

namespace ImPossible.Shared
{
    [DefaultExecutionOrder(-600)]
    [DisallowMultipleComponent]
    public sealed class SharedGameSession : MonoBehaviour
    {
        public static SharedGameSession Instance { get; private set; }
        public SharedStateStore State { get; private set; }
        public int RunGeneration => GameSessionState.Generation;
        public string SceneId { get; private set; } = "";
        public string SegmentId { get; private set; } = "";
        public event Action RunResetting;
        public event Action RunReset;
        public event Action<string, string> SegmentEntered;

        public static SharedGameSession Ensure()
        {
            if (Instance == null) new GameObject("Shared Game Session").AddComponent<SharedGameSession>();
            return Instance;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; State = new SharedStateStore();
            State.Diagnostic += ReportDiagnostic;
            GameSessionState.SessionReset += OnExistingSessionReset;
            DontDestroyOnLoad(gameObject);
        }
        private void ReportDiagnostic(string message) => Debug.LogError("Shared state: " + message, this);
        public void BeginNewRun()
        {
            GameSessionState.BeginNewGame();
        }
        private void OnExistingSessionReset(int generation)
        {
            RunResetting?.Invoke();
            State.Reset(); SceneId = ""; SegmentId = "";
            RunReset?.Invoke();
        }
        public void EnterSegment(string sceneId, string segmentId)
        {
            if (string.IsNullOrWhiteSpace(sceneId) || string.IsNullOrWhiteSpace(segmentId))
            { Debug.LogError("Segment entry requires scene and segment IDs.", this); return; }
            if (SceneId == sceneId && SegmentId == segmentId) return;
            SceneId = sceneId; SegmentId = segmentId; SegmentEntered?.Invoke(sceneId, segmentId);
        }
        private void OnDestroy()
        {
            if (Instance != this) return;
            RunResetting?.Invoke();
            State.Diagnostic -= ReportDiagnostic;
            State.Dispose();
            GameSessionState.SessionReset -= OnExistingSessionReset;
            Instance = null;
        }
    }
}
