using System;
using System.Collections;
using System.Collections.Generic;
using ImPossible.CompactDistrict;
using ImPossible.Localization;
using ImPossible.PostOffice.H5;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.Chapter3
{
    /// <summary>Owns the island cutscene and the covered handoff to the PostOffice ending.</summary>
    [DisallowMultipleComponent]
    public sealed class Chapter3PostOfficeTransfer : MonoBehaviour
    {
        public static Chapter3PostOfficeTransfer Active { get; private set; }
        public bool LoadAccepted { get; private set; }
        public string Diagnostic { get; private set; } = "";
        public int LoadRequestCount { get; private set; }
#if UNITY_EDITOR
        public bool RejectLoadInEditor { get; set; }
#endif
        private Chapter3FinalChoice choice;
        private Chapter3FinalChoice.Submission request;
        private Chapter3Foundation chapter;
        private Chapter3Foundation.PresentationLease sourceLease;
        private SharedGameSession session;
        private SharedStateStore originalState;
        private PostOfficeS10EndingVariant ending;
        private Chapter3IslandCutscene islandCutscene;
        private AsyncOperation operation;
        private Canvas cover;
        private TMP_Text errorText, restartLabel;
        private UnityEngine.UI.Button restart;
        private GameObject recoveryEvents;
        private readonly List<PlayerControlGate.Lease> recoveryLeases = new List<PlayerControlGate.Lease>();
        private string sourcePath, errorKey;
        private bool returning, recovering, finished, destinationSeen;
        private int recoveryFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active = null;

        public static Chapter3PostOfficeTransfer Begin(Chapter3FinalChoice choice,
            Chapter3FinalChoice.Submission request, PostOfficeS10EndingVariant ending)
        {
            if (Active != null || choice == null || !choice.IsCurrent(request) || choice.notes == null ||
                choice.notes.chapter == null) return null;
            var root = new GameObject("Ch3 PostOffice Handoff (Runtime)");
            DontDestroyOnLoad(root);
            var flow = root.AddComponent<Chapter3PostOfficeTransfer>();
            Active = flow; flow.choice = choice; flow.request = request; flow.ending = ending;
            flow.chapter = choice.notes.chapter; flow.sourcePath = flow.chapter.gameObject.scene.path;
            flow.session = SharedGameSession.Ensure(); flow.originalState = flow.session.State;
            try
            {
                flow.BuildCover(choice.notes.noteView.title);
                // Opaque independent cover exists before TryClaimPresentation hides the comparison.
                if (!choice.TryClaimPresentation(request, out flow.sourceLease)) { flow.Finish(); return null; }
                flow.chapter.ChapterResetting += flow.SourceResetting;
                flow.session.RunResetting += flow.NewRun;
                SceneManager.sceneLoaded += flow.SceneLoaded;
                LocalizationManager.LanguageChanged += flow.RefreshLanguage;
                flow.StartCoroutine(flow.Load());
                return flow;
            }
            catch (Exception error)
            {
                Debug.LogException(error, flow);
                // A claimed presentation retains its black cover and recovery controls even if setup fails.
                if (flow.sourceLease != null) { flow.Fail("ch3.ending.failed", error.Message); return flow; }
                flow.Finish(); return null;
            }
        }

        private bool SameRun => session != null && SharedGameSession.Instance == session &&
            session.RunGeneration == request.SessionGeneration && ReferenceEquals(session.State, originalState);
        private bool SourceCurrent => !returning && SameRun && choice != null && choice.IsCurrent(request) &&
            chapter != null && chapter.IsCurrent(request.Generation);

        private void BuildCover(TMP_Text template)
        {
            var canvas = DistrictDeliveryUI.Canvas(transform, "EndingHandoffCover", 7000, true);
            cover = canvas.GetComponent<Canvas>();
            var image = canvas.AddComponent<UnityEngine.UI.Image>(); image.color = Color.black; image.raycastTarget = true;
            errorText = DistrictDeliveryUI.Text(canvas.transform, "Failure", 28f);
            errorText.font = template.font; errorText.fontSharedMaterial = template.fontSharedMaterial;
            errorText.alignment = TextAlignmentOptions.Center;
            errorText.rectTransform.anchorMin = new Vector2(.1f, .42f);
            errorText.rectTransform.anchorMax = new Vector2(.9f, .72f);
            errorText.enableAutoSizing = true; errorText.fontSizeMin = 20f; errorText.fontSizeMax = 28f;
            restart = DistrictDeliveryUI.Button(canvas.transform, "RestartChapter", new Vector2(0f, -100f),
                new Vector2(440f, 64f), RestartChapter, out var label);
            restartLabel = label; restartLabel.font = template.font; restartLabel.fontSharedMaterial = template.fontSharedMaterial;
            restartLabel.enableAutoSizing = true; restartLabel.fontSizeMin = 18f; restartLabel.fontSizeMax = 24f;
            errorText.gameObject.SetActive(false); restart.gameObject.SetActive(false);
        }

        private IEnumerator Load()
        {
            yield return null; // Render the cover, and permit pause/restart before any irreversible request.
            while (SourceCurrent && (chapter.IsPaused || Time.timeScale <= 0f)) yield return null;
            if (!SourceCurrent) { Finish(); yield break; }
            if (request.Route == Chapter3FinalRoute.FERRY)
            {
                islandCutscene = new Chapter3IslandCutscene();
                islandCutscene.Begin(chapter, cover.transform);
                while (SourceCurrent)
                {
                    bool paused = chapter.IsPaused || Time.timeScale <= 0f;
                    if (islandCutscene.IsDone && !paused) break;
                    islandCutscene.Update(paused);
                    yield return null;
                }
                if (!SourceCurrent) { Finish(); yield break; }
                string failure = islandCutscene.Failure;
                ReleaseIslandCutscene();
                if (failure != null) { Fail("ch3.ending.failed", failure); yield break; }
            }
            if (!chapter.TryLockSceneHandoff(request.Generation))
            { Fail("ch3.ending.failed", "Source chapter did not accept the handoff lock."); yield break; }
            // Lock this request before invoking external code. This is the only formal ending load call.
            LoadRequestCount++;
#if UNITY_EDITOR
            if (RejectLoadInEditor) Diagnostic = "Editor fault injection: load rejected before dispatch (not a Henry API test).";
            else
#endif
            {
                try { operation = PostOfficeS10Entry.LoadPostOfficeAtS10(ending, request.SessionGeneration); }
                catch (Exception error) { Diagnostic = error.Message; }
            }
            if (operation == null)
            {
                chapter.ReleaseSceneHandoff(request.Generation);
                Fail("ch3.ending.rejected", string.IsNullOrEmpty(Diagnostic)
                    ? "PostOffice rejected the ending request (scene unavailable, pending, consumed or stale)." : Diagnostic);
                yield break;
            }
            LoadAccepted = true;
            Debug.Log("Ch3 PostOffice load accepted: " + request.Route + " -> " + ending +
                "; chapter=" + request.Generation + "; session=" + request.SessionGeneration + "; loads=" + LoadRequestCount + ".", this);
            operation.allowSceneActivation = false;
            while (operation.progress < .9f) yield return null;
            operation.allowSceneActivation = true;
            while (!operation.isDone) yield return null;
            // sceneLoaded occurs before Start. Verify S10 after its startup consumers have run.
            yield return null;
            if (returning || !SameRun)
            {
                // An accepted Unity operation cannot be cancelled. A stale destination is disabled in
                // SceneLoaded before Start, then replaced under this cover without dispatching an old branch.
                yield return RecoverSource(); yield break;
            }
            if (!destinationSeen)
            { Fail("ch3.ending.arrival_failed", "The accepted operation did not arrive in PostOffice."); yield break; }
            var scene = SceneManager.GetActiveScene();
            PostOfficeS10Controller target = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var candidate = root.GetComponentInChildren<PostOfficeS10Controller>(true);
                if (candidate != null) { target = candidate; break; }
            }
            if (target == null || !target.isActiveAndEnabled || !target.StartupPrepared || !target.IsActive ||
                target.Generation != request.SessionGeneration || target.EntrySource != "RuntimeArrival" ||
                target.EndingVariant != ending || target.Phase == PostOfficeS10Phase.Cancelled ||
                target.Phase == PostOfficeS10Phase.Dormant || target.scenePresentation == null ||
                !target.scenePresentation.isActiveAndEnabled || !target.scenePresentation.IsPresenting ||
                !target.scenePresentation.HasEndingBindings || target.scenePresentation.PresentedEnding != ending ||
                target.scenePresentation.worthEndingNote.activeSelf != (ending == PostOfficeS10EndingVariant.WorthDeliver) ||
                target.scenePresentation.worthEndingLetters.activeSelf != (ending == PostOfficeS10EndingVariant.WorthDeliver) ||
                target.scenePresentation.laterEndingNote.activeSelf != (ending == PostOfficeS10EndingVariant.Later) ||
                target.scenePresentation.laterEndingLetters.activeSelf != (ending == PostOfficeS10EndingVariant.Later) ||
                originalState.FinalRoute != request.Route)
            { Fail("ch3.ending.arrival_failed", "PostOffice did not initialize the requested same-run S10 ending and selected props."); yield break; }
            Diagnostic = "Verified RuntimeArrival/" + ending + "; session=" + request.SessionGeneration +
                "; choice=" + originalState.FinalRoute + ". Ending completion belongs to PostOffice.";
            Debug.Log("Ch3 PostOffice arrival: " + Diagnostic, this);
            Finish();
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (recovering || scene.path != PostOfficeS10Entry.ScenePath) return;
            destinationSeen = true;
            if (returning || !SameRun)
            {
                foreach (var root in scene.GetRootGameObjects()) root.SetActive(false);
            }
        }
        private void SourceResetting(int _)
        {
            if (!LoadAccepted) { Finish(); return; }
            // Expected scene unload only releases the source-owned lease/subscription, never shared choice state.
            DetachSource();
        }
        private void NewRun()
        {
            returning = true;
            if (!LoadAccepted) Finish();
        }
        public void CancelBeforeLoad() { if (!LoadAccepted && !recovering) Finish(); }

        private void Update()
        {
            if (finished || cover == null) return;
            // Before acceptance the chapter menu can still pause/restart safely. Once the non-cancellable
            // load is accepted, Foundation freezes its source menu until unload or a synchronous rejection.
            cover.enabled = LoadAccepted || chapter == null || !chapter.IsPaused;
            if (!LoadAccepted && errorKey == null && !SourceCurrent) { Finish(); return; }
            if (restart != null && restart.gameObject.activeSelf)
                restart.interactable = !recovering && Time.frameCount > recoveryFrame &&
                    (chapter == null || !chapter.IsPaused) && Time.timeScale > 0f;
        }
        private void Fail(string key, string reason)
        {
            errorKey = key; Diagnostic = reason; recoveryFrame = Time.frameCount;
            if (chapter != null) chapter.ReleaseSceneHandoff(request.Generation);
            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                recoveryEvents = new GameObject("Handoff Recovery EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                recoveryEvents.transform.SetParent(transform, false);
            }
            // Arrival failure may have no usable H5 gate binding. Block all extant target gates while
            // retaining the original lease in the source, so only recovery UI can accept input.
            foreach (var gate in FindObjectsByType<PlayerControlGate>(FindObjectsSortMode.None))
                if (chapter == null || gate != chapter.controlGate)
                    recoveryLeases.Add(gate.Acquire(ControlChannels.All, SharedCursorPolicy.Free));
            errorText.gameObject.SetActive(true); restart.gameObject.SetActive(true);
            RefreshLanguage(null);
            Debug.LogError("Ch3 PostOffice handoff failed: " + reason + " Chosen branch is retained; no fallback or automatic retry.", this);
        }
        private void RefreshLanguage(string _)
        {
            if (errorKey == null || errorText == null) return;
            errorText.text = LocalizationManager.Get(errorKey);
            restartLabel.text = LocalizationManager.Get("ch3.ending.restart");
        }
        private void RestartChapter()
        {
            if (recovering || finished || errorKey == null || Time.frameCount <= recoveryFrame ||
                Time.timeScale <= 0f || chapter != null && chapter.IsPaused) return;
            if (!LoadAccepted && chapter != null && chapter.isActiveAndEnabled)
            {
                var source = chapter;
                source.ReleaseSceneHandoff(request.Generation);
                source.RestartChapter(); Finish();
            }
            else StartCoroutine(RecoverSource());
        }
        private IEnumerator RecoverSource()
        {
            if (recovering) yield break;
            recovering = true; restart.interactable = false;
            // This is a chapter restart only. Do not reset Henry's consumed-generation guard or start a new global run.
            try { operation = SceneManager.LoadSceneAsync(sourcePath, LoadSceneMode.Single); }
            catch (Exception error) { Diagnostic = error.Message; operation = null; }
            if (operation == null)
            {
                recovering = false;
                Fail("ch3.ending.recovery_failed", "Could not reload the source chapter: " + Diagnostic);
                yield break;
            }
            operation.allowSceneActivation = false;
            while (operation.progress < .9f) yield return null;
            if (recoveryEvents != null)
            {
                Destroy(recoveryEvents); recoveryEvents = null;
                yield return null; // Remove the temporary fallback before the source EventSystem wakes.
            }
            operation.allowSceneActivation = true;
            while (!operation.isDone) yield return null;
            yield return null;
            if (SceneManager.GetActiveScene().path != sourcePath)
            {
                recovering = false;
                Fail("ch3.ending.recovery_failed", "Recovery did not arrive in the source chapter.");
                yield break;
            }
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                var restored = root.GetComponentInChildren<Chapter3Foundation>(true);
                if (restored != null) { restored.RestartChapter(); break; }
            }
            Finish();
        }
        private void DetachSource()
        {
            if (chapter != null)
            {
                chapter.ChapterResetting -= SourceResetting;
                chapter.ReleaseSceneHandoff(request.Generation);
            }
            sourceLease?.Dispose(); sourceLease = null;
        }
        private void Finish()
        {
            if (finished) return;
            finished = true;
            Cleanup(); gameObject.SetActive(false); Destroy(gameObject);
        }
        private void Cleanup()
        {
            ReleaseIslandCutscene();
            DetachSource();
            if (session != null) session.RunResetting -= NewRun;
            SceneManager.sceneLoaded -= SceneLoaded;
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            foreach (var lease in recoveryLeases) lease.Dispose(); recoveryLeases.Clear();
            if (Active == this) Active = null;
        }

        private void ReleaseIslandCutscene()
        {
            islandCutscene?.Dispose();
            islandCutscene = null;
        }

        private void OnDisable() { StopAllCoroutines(); Cleanup(); }
    }
}
