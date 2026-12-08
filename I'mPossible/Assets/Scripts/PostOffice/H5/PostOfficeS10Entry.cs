using System;
using ImPossible.Shared.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.H5
{
    public enum PostOfficeS10EndingVariant { Later = 0, WorthDeliver = 1 }

    /// <summary>Runtime arrival intent. Scene initialization must never start a new run.</summary>
    public static class PostOfficeS10Entry
    {
        public const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private static int pendingGeneration = -1;
        private static int consumedGeneration = -1;
        private static PostOfficeS10EndingVariant pendingEnding;

        internal static bool IsSupported(PostOfficeS10EndingVariant ending) =>
            ending == PostOfficeS10EndingVariant.Later || ending == PostOfficeS10EndingVariant.WorthDeliver;

        private static void ClearPending()
        {
            pendingGeneration = -1;
            pendingEnding = PostOfficeS10EndingVariant.Later;
        }

        public static bool HasPendingEntry
        {
            get
            {
                if (pendingGeneration != GameSessionState.Generation) ClearPending();
                return pendingGeneration >= 0;
            }
        }

        /// <summary>For an existing scene loader: request first, then load ScenePath.</summary>
        public static bool TryRequestEntry(int expectedGeneration) =>
            TryRequestEntry(PostOfficeS10EndingVariant.Later, expectedGeneration);

        /// <summary>Reserve this run's ending before using a caller-owned scene loader.</summary>
        public static bool TryRequestEntry(PostOfficeS10EndingVariant ending, int expectedGeneration)
        {
            if (!IsSupported(ending) || !Application.isPlaying || expectedGeneration != GameSessionState.Generation ||
                consumedGeneration == expectedGeneration || HasPendingEntry) return false;
            pendingGeneration = expectedGeneration;
            pendingEnding = ending;
            return true;
        }

        /// <summary>Compatibility entry: callers without an ending parameter retain Later.</summary>
        public static AsyncOperation LoadPostOfficeAtS10() =>
            LoadPostOfficeAtS10(PostOfficeS10EndingVariant.Later, GameSessionState.Generation);

        public static AsyncOperation LoadPostOfficeAtS10(PostOfficeS10EndingVariant ending) =>
            LoadPostOfficeAtS10(ending, GameSessionState.Generation);

        /// <summary>Pass a captured generation when calling from an asynchronous completion.</summary>
        public static AsyncOperation LoadPostOfficeAtS10(int expectedGeneration) =>
            LoadPostOfficeAtS10(PostOfficeS10EndingVariant.Later, expectedGeneration);

        /// <summary>Load the selected ending without resetting the run. Null means rejected.</summary>
        public static AsyncOperation LoadPostOfficeAtS10(PostOfficeS10EndingVariant ending, int expectedGeneration)
        {
            if (!IsSupported(ending) || !Application.isPlaying || expectedGeneration != GameSessionState.Generation ||
                consumedGeneration == expectedGeneration || HasPendingEntry) return null;
            if (!Application.CanStreamedLevelBeLoaded(ScenePath))
            {
                Debug.LogError("S10 entry requires PostOffice in the existing scene list: " + ScenePath);
                return null;
            }
            if (!TryRequestEntry(ending, expectedGeneration)) return null;
            try
            {
                var operation = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
                if (operation == null) ClearPending();
                return operation;
            }
            catch (Exception error)
            {
                ClearPending();
                Debug.LogError("Could not load PostOffice for S10: " + error.Message);
                return null;
            }
        }

        internal static bool Consume(int generation, out PostOfficeS10EndingVariant ending)
        {
            ending = PostOfficeS10EndingVariant.Later;
            if (!HasPendingEntry || pendingGeneration != generation || consumedGeneration == generation)
                return false;
            ending = pendingEnding;
            ClearPending();
            consumedGeneration = generation;
            return true;
        }

        internal static void RegisterPreview(int generation) => consumedGeneration = generation;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession()
        {
            ClearPending();
            consumedGeneration = -1;
        }
    }
}
