using System;
using System.Collections;
using System.Collections.Generic;
using ImPossible.CompactDistrict;
using ImPossible.PostOffice.Common;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.Chapter3
{
    /// <summary>One same-run S07 arrival. Owns only the accepted load and its temporary cover.</summary>
    [DisallowMultipleComponent]
    public sealed class Chapter3StreetEntry : MonoBehaviour
    {
        private static Chapter3StreetEntry active;
        public static bool HasPendingLoad => active != null;
        private SharedGameSession session;
        private SharedStateStore state;
        private StreetChapterThreeHandoffController source;
        private Chapter3Foundation destination;
        private int generation, destinationHandle;
        private string targetPath, sourcePath;
        private AsyncOperation operation;
        private GameObject cover, recoveryMenu;
        private TMP_FontAsset font;
        private bool consumed, invalidated, finished, recovering;
        private readonly List<PlayerControlGate.Lease> recoveryLeases = new List<PlayerControlGate.Lease>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active = null;

        private bool SameRun => !invalidated && session != null && SharedGameSession.Instance == session &&
            session.RunGeneration == generation && ReferenceEquals(session.State, state);

        public static bool TryLoad(StreetChapterThreeHandoffController source, SharedGameSession session,
            int generation, string targetPath, TMP_FontAsset font, out string issue)
        {
            issue = "";
            if (active != null || source == null || session == null || session.RunGeneration != generation ||
                !Application.CanStreamedLevelBeLoaded(targetPath))
            { issue = "Ch3 load is already pending, stale or unavailable: " + targetPath; return false; }
            if (!CompactDistrictDemoController.TryLockSceneHandoffFor(source))
            { issue = "Street pause/menu owner did not accept the scene handoff lock."; return false; }
            var root = new GameObject("S07 Ch3 Entry (Runtime)");
            DontDestroyOnLoad(root);
            var entry = root.AddComponent<Chapter3StreetEntry>();
            active = entry;
            entry.source = source; entry.session = session; entry.state = session.State;
            entry.generation = generation; entry.targetPath = targetPath;
            entry.sourcePath = source.gameObject.scene.path; entry.font = font;
            try
            {
                entry.BuildCover();
                session.RunResetting += entry.Invalidate;
                entry.operation = SceneManager.LoadSceneAsync(targetPath, LoadSceneMode.Single);
                if (entry.operation == null) throw new InvalidOperationException("Unity rejected the scene load: " + targetPath);
                entry.StartCoroutine(entry.ObserveArrival());
                return true;
            }
            catch (Exception error)
            {
                issue = error.Message;
                CompactDistrictDemoController.ReleaseSceneHandoffFor(source);
                entry.Finish();
                return false;
            }
        }

        /// <summary>Called by Foundation before the other Ch3 owners read chapter flags.</summary>
        internal static bool BindExisting(Chapter3Foundation chapter, out string issue)
        {
            issue = "";
            var entry = active;
            if (entry == null || chapter.gameObject.scene.path != entry.targetPath) return false;
            entry.destination = chapter;
            entry.destinationHandle = chapter.gameObject.scene.handle;
            if (!entry.SameRun || entry.consumed)
            { issue = "S07 arrival is stale or already consumed. Restart this chapter to recover."; return false; }
            entry.consumed = true;
            // Only these current-Ch3 keys are reset; Ch2, inventory and legacy flags are untouched.
            entry.state.TrySetBool(SharedStateStore.BlueHouseChecked, false);
            entry.state.TrySetBool(SharedStateStore.IslandClueHeard, false);
            entry.state.ResetChapter3FinalChoice();
            return true;
        }

        private IEnumerator ObserveArrival()
        {
            while (!operation.isDone) yield return null;
            // scene activation precedes Start; allow the saved target owners to finish binding.
            yield return null;
            var scene = SceneManager.GetActiveScene();
            if (!SameRun || !consumed || destination == null || scene.path != targetPath ||
                scene.handle != destinationHandle || !destination.isActiveAndEnabled ||
                !destination.EnteredFromStreet || !destination.IsReady || destination.Player == null ||
                !destination.Player.isActiveAndEnabled)
            {
                ArrivalFailed("Ch3 did not accept a ready same-run S07 arrival. " +
                    (destination != null ? destination.Diagnostic : "Missing target Foundation / entry request."));
                yield break;
            }
            session.EnterSegment("S08", "BlueHouseEntry");
            destination.ConsumeStreetArrivalInput();
            Debug.Log("S07 -> Ch3 arrival verified; session=" + generation + "; source=" + sourcePath + ".", destination);
            Finish();
        }

        private void BuildCover()
        {
            cover = DistrictDeliveryUI.Canvas(transform, "Ch3 Loading Cover", 30000);
            var background = cover.AddComponent<UnityEngine.UI.Image>();
            background.color = Color.black; background.raycastTarget = false;
            var label = DistrictDeliveryUI.Text(cover.transform, "Loading", 24f);
            label.font = font; label.alignment = TextAlignmentOptions.Center; label.text = "Loading...";
        }

        private void Invalidate() => invalidated = true;

        private void ArrivalFailed(string issue)
        {
            Debug.LogError("S07/Ch3 arrival failed: " + issue, this);
            // A non-cancellable load may arrive after a reset. Show recovery without publishing story state.
            if (destination != null)
            {
                destination.RejectStreetArrival(issue);
                Finish();
                return;
            }
            // A scene without Foundation has no chapter menu; reuse the existing menu presentation.
            if (cover != null) cover.SetActive(false);
            foreach (var gate in FindObjectsByType<PlayerControlGate>(FindObjectsSortMode.None))
                recoveryLeases.Add(gate.Acquire(ControlChannels.All, SharedCursorPolicy.Free));
            recoveryMenu = PostOfficePauseMenu.CreatePauseInterface(transform, "Ch3 Arrival Recovery",
                RecoverSource, PostOfficePauseMenu.QuitApplication, font, font);
            recoveryMenu.SetActive(true);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        private void RecoverSource()
        {
            if (recovering || finished) return;
            if (!Application.CanStreamedLevelBeLoaded(sourcePath))
            { Debug.LogError("Source scene is unavailable: " + sourcePath, this); return; }
            // This is an explicit recovery action, never a second formal Ch3 load.
            try
            {
                recovering = true;
                if (SceneManager.LoadSceneAsync(sourcePath, LoadSceneMode.Single) == null)
                    throw new InvalidOperationException("Unity rejected source recovery: " + sourcePath);
                Finish();
            }
            catch (Exception error) { recovering = false; Debug.LogError(error.Message, this); }
        }

        private void Finish()
        {
            if (finished) return;
            finished = true;
            if (session != null) session.RunResetting -= Invalidate;
            if (source != null) CompactDistrictDemoController.ReleaseSceneHandoffFor(source);
            foreach (var lease in recoveryLeases) lease.Dispose();
            recoveryLeases.Clear();
            if (active == this) active = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (session != null) session.RunResetting -= Invalidate;
            foreach (var lease in recoveryLeases) lease.Dispose();
            if (active == this) active = null;
        }
    }
}
