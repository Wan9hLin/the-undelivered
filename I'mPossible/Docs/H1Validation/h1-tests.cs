var d = UnityEngine.Object.FindFirstObjectByType<ImPossible.Shared.Samples.H1SampleDriver>();
if (d == null || !UnityEditor.EditorApplication.isPlaying) throw new System.InvalidOperationException("Open H1 main sample in Play Mode first.");
var report = new System.Collections.Generic.List<string>();
string reportPath = "Library/CodexH1Validation/h1-results.txt";
void Check(string name, bool pass) {
    report.Add((pass ? "PASS " : "FAIL ") + name);
    System.IO.File.WriteAllLines(reportPath, report);
    if (!pass) throw new System.Exception(name);
}
System.Collections.IEnumerator Steps() {
    var session = ImPossible.Shared.SharedGameSession.Ensure();
    d.NewRun(); yield return null; yield return null;
    var store = session.State;
    Check("New run clears legacy and extension flags", !ImPossible.Shared.Session.GameSessionState.GetFlag(ImPossible.Shared.Session.GameSessionState.Q1SawMailbox) && store.TryGetBool("FLAG_Q2_STAYED", out bool oldStay) && !oldStay);
    int changed = 0; System.Action<string> handler = id => { if (id == ImPossible.Shared.SharedStateStore.MailboxSeen) changed++; }; store.Changed += handler;
    store.TrySetBool(ImPossible.Shared.SharedStateStore.MailboxSeen, true);
    store.TrySetBool(ImPossible.Shared.SharedStateStore.MailboxSeen, true);
    Check("Same value does not duplicate notifications; H1 writes visible to Kx", changed == 1 && ImPossible.Shared.Session.GameSessionState.GetFlag(ImPossible.Shared.Session.GameSessionState.Q1SawMailbox));
    ImPossible.Shared.Session.GameSessionState.SetFlag(ImPossible.Shared.Session.GameSessionState.Q1SawMailbox, false);
    Check("Kx writes visible to H1 and notify once", changed == 2 && store.TryGetBool(ImPossible.Shared.SharedStateStore.MailboxSeen, out bool seen) && !seen);
    store.Changed -= handler;
    Check("Finite integer and route validation", store.TrySetInteger("S08_MISSED_BEAT", 3) && store.TryGetInteger("S08_MISSED_BEAT", out int missed) && missed == 3 && store.TrySetRoute("FLAG_S08_PATH", "B") && store.TryGetRoute("FLAG_S08_PATH", out string route) && route == "B");
    Check("Unknown, wrong type and invalid integer fail explicitly", !store.TrySetBool("INVALID_H1_SAMPLE", true) && !store.TrySetInteger(ImPossible.Shared.SharedStateStore.MailboxSeen, 1) && !store.TrySetInteger("S08_MISSED_BEAT", 4));
    var marker = d.nextTarget;
    store.TrySetBool("FLAG_Q1_COMPLETE", true);
    Check("Current target visible", marker.visualRoot.activeSelf);
    var hidden = marker.HideTemporarily(); Check("Temporary hide", !marker.visualRoot.activeSelf);
    store.TrySetBool("FLAG_Q1_COMPLETE", false); hidden.Dispose(); Check("Cleared target does not reappear", !marker.visualRoot.activeSelf);
    store.TrySetBool("FLAG_Q1_COMPLETE", true); var hideA = marker.HideTemporarily(); var hideB = marker.HideTemporarily(); hideA.Dispose(); Check("Multiple marker owners", !marker.visualRoot.activeSelf); hideB.Dispose(); Check("Last owner restores valid target", marker.visualRoot.activeSelf);

    var eye = d.interaction.view;
    var target = d.mailbox;
    var acceptsMethod = typeof(ImPossible.Shared.SharedInteractionController).GetMethod("Accepts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    System.Predicate<ImPossible.Shared.SharedInspectableTarget> accepts = t => (bool)acceptsMethod.Invoke(d.interaction, new object[] { t });
    var controller = d.player.GetComponent<UnityEngine.CharacterController>();
    var spawn = new UnityEngine.GameObject("H1 Probe Pose").transform;
    void Pose(UnityEngine.Vector3 position, float yaw) { spawn.position = position; spawn.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f); d.player.ResetPose(spawn); UnityEngine.Physics.SyncTransforms(); }
    bool Finds(ImPossible.Shared.SharedInspectableTarget expected) {
        return ImPossible.Shared.Interaction.WorldInteractionQuery.TryFind<ImPossible.Shared.SharedInspectableTarget>(eye, ImPossible.Shared.Interaction.WorldQueryMode.Center, UnityEngine.Vector2.zero, 20f, ~0, accepts, out var found, out _, 45f) && found == expected;
    }
    Pose(new UnityEngine.Vector3(0f, .02f, -5f), 0f); Check("Beyond 3m cannot select", !Finds(target));
    Pose(new UnityEngine.Vector3(0f, .02f, -3f), 10f); Check("Outside 5 degrees cannot select", !Finds(target));
    Pose(new UnityEngine.Vector3(3f, .02f, -3f), 0f); var blocked = UnityEngine.GameObject.Find("BlockedInspectableRoot").GetComponent<ImPossible.Shared.SharedInspectableTarget>(); Check("Wall occludes selection", !Finds(blocked));
    Pose(new UnityEngine.Vector3(0f, .02f, -3f), 0f); Check("Near centered mailbox selectable", Finds(target));
    var originalVisual = target.visual.position; var originalCamera = eye.transform.position;
    Check("Inspection opens", d.interaction.Open(target));
    yield return null; yield return null;
    d.interaction.inspection.RequestClose();
    Check("Early close queued; minimum 1s not bypassed", d.interaction.IsInspecting && d.InspectionCompletions == 0);
    Check("Inspection blocks movement look and interaction", !d.gate.Allows(ImPossible.Shared.ControlChannels.Move) && !d.gate.Allows(ImPossible.Shared.ControlChannels.Look));
    yield return new UnityEngine.WaitForSeconds(1.15f);
    Check("Minimum hold complete once, fixed world pose restored", !d.interaction.IsInspecting && d.InspectionCompletions == 1 && UnityEngine.Vector3.Distance(originalVisual, target.visual.position) < .001f && UnityEngine.Vector3.Distance(originalCamera, eye.transform.position) < .02f);
    Check("Inspection unlocks controls and conditionally reveals door", d.gate.Allows(ImPossible.Shared.ControlChannels.All) && store.TryGetBool(ImPossible.Shared.SharedStateStore.MailboxSeen, out bool read) && read && UnityEngine.GameObject.Find("DoorMarker").GetComponent<ImPossible.Shared.ConditionalWorldMarker>().visualRoot.activeSelf && !UnityEngine.GameObject.Find("SearchArea").GetComponent<ImPossible.Shared.ConditionalWorldMarker>().visualRoot.activeSelf);
    var noEmphasis = UnityEngine.GameObject.Find("StillInspectableRoot").GetComponent<ImPossible.Shared.SharedInspectableTarget>(); noEmphasis.Highlight(true);
    Check("Emphasis can be disabled", !(bool)typeof(ImPossible.Shared.SharedInspectableTarget).GetField("highlighted", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(noEmphasis));
    d.interaction.Open(target); yield return new UnityEngine.WaitForSeconds(1.1f);
    if (UnityEngine.InputSystem.Keyboard.current == null) UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
    yield return null; yield return null;
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState());
    yield return null;
    Check("Escape closes without unlocking player cursor", !d.interaction.IsInspecting && d.player.CursorLocked);
    target.fixedObject = false; d.interaction.Open(target); yield return new UnityEngine.WaitForSeconds(.35f); Check("Movable visual centered near camera", UnityEngine.Vector3.Distance(target.visual.position, eye.transform.position + eye.transform.forward * target.inspectionDistance) < .02f); d.interaction.Cancel(); target.fixedObject = true;
    Check("Cancel movable inspection restores exact visual", UnityEngine.Vector3.Distance(target.visual.position, originalVisual) < .001f);
    d.interaction.Open(noEmphasis); yield return null; Check("Inspection can display supplied still", d.interaction.stillImage.texture == noEmphasis.still && d.interaction.stillImage.gameObject.activeSelf); d.interaction.Cancel();

    Pose(new UnityEngine.Vector3(0f, .02f, -3f), 0f);
    d.PlayDialogue();
    yield return null; Check("Dialogue starts automatically and hides next target", d.dialogue.IsPlaying && !marker.visualRoot.activeSelf && !string.IsNullOrEmpty(d.dialogueText.text));
    float languageTime = UnityEngine.Time.time; ImPossible.Localization.LocalizationManager.SetLanguage("zh"); Check("Dialogue language refresh does not restart", d.dialogueText.text.Contains("开发对白") && UnityEngine.Time.time - languageTime < .1f); ImPossible.Localization.LocalizationManager.SetLanguage("en");
    yield return new UnityEngine.WaitForSeconds(2.1f); Check("Default interline gap clears text while playing", d.dialogue.IsPlaying && string.IsNullOrEmpty(d.dialogueText.text));
    yield return new UnityEngine.WaitForSeconds(1.5f); Check("Second line after 1.5s", d.dialogueText.text.Contains("three-second"));
    yield return new UnityEngine.WaitForSeconds(2.1f); Check("Long gap begins", d.dialogue.IsPlaying && string.IsNullOrEmpty(d.dialogueText.text));
    yield return new UnityEngine.WaitForSeconds(1.7f); Check("3s gap has not been shortened", d.dialogue.IsPlaying && string.IsNullOrEmpty(d.dialogueText.text));
    yield return new UnityEngine.WaitForSeconds(1.5f); Check("Third line follows 3s gap", d.dialogueText.text.Contains("complete"));
    store.TrySetBool("FLAG_Q1_COMPLETE", false);
    yield return new UnityEngine.WaitForSeconds(2.1f); Check("Dialogue completion does not restore removed target", !d.dialogue.IsPlaying && !marker.visualRoot.activeSelf);
    int completions = 0, interruptions = 0; System.Action<string> complete = id => completions++; System.Action<string> interrupt = id => interruptions++; d.dialogue.Completed += complete; d.dialogue.Interrupted += interrupt;
    d.PlayDialogue(); yield return null; d.dialogue.Interrupt("probe exit"); Check("Interruption distinct from completion", interruptions == 1 && completions == 0); Check("Subtitle remains during 0.3s clear", !string.IsNullOrEmpty(d.dialogueText.text)); yield return new UnityEngine.WaitForSeconds(.36f); Check("Interrupted subtitle cleared", string.IsNullOrEmpty(d.dialogueText.text));
    d.PlayDialogue(); yield return null; d.InterruptAndReplay(); yield return new UnityEngine.WaitForSeconds(.4f); Check("Old delayed clear cannot erase immediate replay", d.dialogueText.text.Contains("new sequence"));
    d.NewRun(); yield return null; Check("New run cancels old dialogue and clears its text", !d.dialogue.IsPlaying && string.IsNullOrEmpty(d.dialogueText.text)); d.dialogue.Completed -= complete; d.dialogue.Interrupted -= interrupt;
    Pose(new UnityEngine.Vector3(0f, .02f, 1f), 180f); yield return new UnityEngine.WaitForSeconds(.15f); Check("Real trigger starts dialogue while facing away", d.dialogue.IsPlaying); Pose(new UnityEngine.Vector3(0f, .02f, -3f), 0f); yield return new UnityEngine.WaitForSeconds(.5f); Check("Leaving real zone interrupts", !d.dialogue.IsPlaying && string.IsNullOrEmpty(d.dialogueText.text)); Pose(new UnityEngine.Vector3(0f, .02f, 1f), 180f); yield return new UnityEngine.WaitForSeconds(.15f); Check("Once consumed zone does not restart branch", !d.dialogue.IsPlaying);
    Pose(new UnityEngine.Vector3(-5f, .02f, 1f), 180f); yield return new UnityEngine.WaitForSeconds(3.15f); Check("Dwell independent of gaze", System.Linq.Enumerable.Any(d.EventLog, line => line.Contains("Dwelled TRG_H1_DWELL")));
    Pose(new UnityEngine.Vector3(0f, .02f, -3f), 0f);

    var hud = d.sequence.hiddenHUD[0]; float hudBefore = hud.alpha; var cameraBefore = eye.transform.position;
    var run = d.PlaySequence(); Check("Sequence hides HUD and locks input", hud.alpha == 0f && !d.gate.Allows(ImPossible.Shared.ControlChannels.All));
    ImPossible.Localization.LocalizationManager.SetLanguage("zh"); Check("Sequence text refresh", d.sequence.subtitle.text.Contains("开发视频")); ImPossible.Localization.LocalizationManager.SetLanguage("en");
    var secondOwner = d.gate.Acquire(ImPossible.Shared.ControlChannels.All); d.sequence.Cancel(); Check("Ending video does not release other owner", run.WasCancelled && !d.gate.Allows(ImPossible.Shared.ControlChannels.All)); secondOwner.Dispose(); Check("Last control owner releases", d.gate.Allows(ImPossible.Shared.ControlChannels.All) && hud.alpha == hudBefore);
    int pre = d.Preparations, finishCount = d.SequenceCompletions; run = d.PlaySequence(); d.sequence.AdvanceClock(20f);
    Check("Long frame prepares once before completion", run.IsDone && !run.WasCancelled && d.Preparations == pre + 1 && d.SequenceCompletions == finishCount + 1 && UnityEngine.Vector3.Distance(eye.transform.position, cameraBefore) < .001f);
    var cancelledRun = d.PlaySequence(); d.sequence.Cancel(); run = d.PlaySequence(true); Check("Static frame uses supplied texture", d.sequence.stillImage.texture == d.still.still && d.sequence.stillImage.gameObject.activeSelf); d.sequence.AdvanceClock(20f); Check("Cancel and immediate replay do not finish old run", cancelledRun.WasCancelled && run.IsDone);
    run = d.PlaySequence(); d.NewRun(); yield return null; Check("Restart cancels sequence and restores HUD", run.WasCancelled && !d.sequence.IsPlaying && hud.alpha == hudBefore);
    yield return null; d.interaction.Open(target); yield return null; run = d.PlaySequence(); d.interaction.Cancel(); Check("Inspection release cannot unlock active sequence", !d.gate.Allows(ImPossible.Shared.ControlChannels.Interact)); d.sequence.Cancel();
    d.interaction.Open(target); yield return null; ImPossible.Localization.LocalizationManager.SetLanguage("zh"); Check("Inspection localized without reopening", d.interaction.inspectionText.text.Contains("开发信箱") && d.interaction.IsInspecting); ImPossible.Localization.LocalizationManager.SetLanguage("en"); d.interaction.Cancel();
    ImPossible.Localization.LocalizationManager.SetLanguage("zh"); Check("Existing Chinese fallback to English", ImPossible.Localization.LocalizationManager.Get("OST_H1_SAMPLE_FALLBACK").StartsWith("Development fallback")); ImPossible.Localization.LocalizationManager.SetLanguage("en"); Check("Missing English key diagnosed", ImPossible.Localization.LocalizationManager.Get("INVALID_H1_TEXT").Contains("missing"));
    Check("Mixer has five configured buses and MUSIC mute", d.audioRouter.IsConfigured && d.audioRouter.IsMuted(ImPossible.Shared.SharedAudioBus.MUSIC));
    foreach (ImPossible.Shared.SharedAudioBus bus in System.Enum.GetValues(typeof(ImPossible.Shared.SharedAudioBus))) Check("Mixer independently controls " + bus, d.audioRouter.SetVolume(bus, -6f));
    Check("Music stays mute", d.audioRouter.mixer.GetFloat("MUSIC_Volume", out float musicVolume) && musicVolume == -80f);
    Check("No temporary sounds assigned", System.Linq.Enumerable.All(UnityEngine.Object.FindObjectsByType<UnityEngine.AudioSource>(UnityEngine.FindObjectsSortMode.None), source => source.clip == null && !source.isPlaying));
    UnityEngine.Object.Destroy(spawn.gameObject);
    store.TrySetBool(ImPossible.Shared.SharedStateStore.MailboxSeen, true); store.TrySetBool("FLAG_Q2_STAYED", true); int generation = session.RunGeneration;
    d.GoToOtherScene(); yield return null; yield return null; yield return null;
    var next = UnityEngine.Object.FindFirstObjectByType<ImPossible.Shared.Samples.H1SampleDriver>();
    Check("Continuation keeps same run and values", next != null && next.continuation && ImPossible.Shared.SharedGameSession.Ensure().RunGeneration == generation && store.TryGetBool("FLAG_Q2_STAYED", out bool stayed) && stayed && store.TryGetBool(ImPossible.Shared.SharedStateStore.MailboxSeen, out bool retained) && retained);
    next.NewRun(); next.NewRun(); Check("Continuation new run clears both stores repeatedly", !ImPossible.Shared.Session.GameSessionState.GetFlag(ImPossible.Shared.SharedStateStore.MailboxSeen) && store.TryGetBool("FLAG_Q2_STAYED", out bool cleared) && !cleared);
    report.Add("COMPLETE H1 integration"); System.IO.File.WriteAllLines(reportPath, report);
}
System.Collections.IEnumerator Guard() {
    var steps = Steps();
    while (true) {
        bool advance; object yielded = null;
        try { advance = steps.MoveNext(); if (advance) yielded = steps.Current; }
        catch (System.Exception error) { report.Add("ERROR " + error); System.IO.File.WriteAllLines(reportPath, report); UnityEngine.Debug.LogException(error); yield break; }
        if (!advance) yield break;
        yield return yielded;
    }
}
// Survive the sample scene change to verify the next scene in the same run.
var runnerObject = new UnityEngine.GameObject("H1 Validation Runner");
UnityEngine.Object.DontDestroyOnLoad(runnerObject);
var runner = runnerObject.AddComponent<ImPossible.Shared.Interaction.ObjectInspectionPresenter>();
runner.StartCoroutine(Guard());
return "H1 integration started; results at Library/CodexH1Validation/h1-results.txt";
