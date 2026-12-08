var d = UnityEngine.Object.FindFirstObjectByType<ImPossible.Shared.Samples.H1SampleDriver>();
var report = new System.Collections.Generic.List<string>(); string path = "Library/CodexH1Validation/h1-supplement.txt";
void Check(string label, bool passed) { report.Add((passed ? "PASS " : "FAIL ") + label); System.IO.File.WriteAllLines(path, report); if (!passed) throw new System.Exception(label); }
var originalInputs = UnityEngine.InputSystem.InputSystem.settings;
var probeInputs = UnityEngine.Object.Instantiate(originalInputs);
probeInputs.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
probeInputs.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
UnityEngine.InputSystem.InputSystem.settings = probeInputs;
void RestoreInputs() { if (originalInputs != null) UnityEngine.InputSystem.InputSystem.settings = originalInputs; UnityEngine.Object.Destroy(probeInputs); }
System.Collections.IEnumerator Steps() {
    UnityEngine.Application.runInBackground = true; d.NewRun(); yield return null;
    var pose = new UnityEngine.GameObject("Supplement Pose").transform; pose.position = new UnityEngine.Vector3(0f, .02f, -3f); d.player.ResetPose(pose); UnityEngine.Physics.SyncTransforms(); yield return null;
    var eye = d.interaction.view;
    var point = new UnityEngine.Vector2(eye.pixelWidth * .5f, eye.pixelHeight * .5f);
    void Mouse(bool held) { var state = new UnityEngine.InputSystem.LowLevel.MouseState { position = point }; if (held) state = state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left); UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, state); }
    Mouse(false); yield return null; yield return null;
    var renderer = d.mailbox.visual.GetComponent<UnityEngine.Renderer>(); var block = new UnityEngine.MaterialPropertyBlock(); renderer.GetPropertyBlock(block);
    Check("Available world target receives slight highlight", block.GetColor("_BaseColor").r > renderer.sharedMaterial.GetColor("_BaseColor").r);
    Mouse(true); yield return null; yield return null; Mouse(false); yield return null;
    Check("Actual centered mouse click opens inspection once", d.interaction.IsInspecting && d.InspectionCompletions == 0);
    yield return new UnityEngine.WaitForSeconds(1.1f);
    Mouse(true); yield return null; yield return null; Mouse(false); yield return null;
    Check("Actual mouse click closes once without cursor relock side effect", !d.interaction.IsInspecting && d.InspectionCompletions == 1 && d.player.CursorLocked);
    var hud = d.sequence.hiddenHUD[0]; float originalAlpha = hud.alpha;
    var otherRoot = new UnityEngine.GameObject("Supplement Sequence"); var other = otherRoot.AddComponent<ImPossible.Shared.SharedSequencePresenter>();
    other.controlGate = d.gate; other.hiddenHUD = new[] { hud }; other.panel = UnityEngine.Object.Instantiate(d.sequence.panel, d.sequence.panel.transform.parent); other.background = other.panel.GetComponent<UnityEngine.UI.Image>();
    d.sequence.Play(d.video); other.Play(d.video); d.sequence.Cancel();
    Check("First overlapping presenter cannot reveal HUD owned by second", hud.alpha == 0f && !d.gate.Allows(ImPossible.Shared.ControlChannels.All));
    other.Cancel(); Check("Last presenter restores original HUD and controls", hud.alpha == originalAlpha && d.gate.Allows(ImPossible.Shared.ControlChannels.All));
    UnityEngine.Object.Destroy(other.panel); UnityEngine.Object.Destroy(otherRoot);
    var zone = d.dwellZone; int entered = 0, exited = 0;
    System.Action<ImPossible.Shared.InteractionZone> onEnter = z => entered++; System.Action<ImPossible.Shared.InteractionZone> onExit = z => exited++;
    zone.Entered += onEnter; zone.Exited += onExit;
    zone.ResetZone(); var a = d.player.GetComponent<UnityEngine.CharacterController>(); var b = d.player.gameObject.AddComponent<UnityEngine.BoxCollider>();
    pose.position = new UnityEngine.Vector3(-5f, .02f, 2f); d.player.ResetPose(pose); UnityEngine.Physics.SyncTransforms();
    zone.SendMessage("OnTriggerEnter", a); zone.SendMessage("OnTriggerEnter", b);
    Check("Multiple colliders count player enter once", entered == 1);
    zone.SendMessage("OnTriggerExit", a); Check("First collider exit does not exit player", exited == 0);
    zone.SendMessage("OnTriggerExit", b); Check("Last collider exit sends one exit", exited == 1);
    zone.Entered -= onEnter; zone.Exited -= onExit; UnityEngine.Object.Destroy(b); UnityEngine.Object.Destroy(pose.gameObject);
    d.NewRun(); report.Add("COMPLETE H1 supplement"); System.IO.File.WriteAllLines(path, report);
}
System.Collections.IEnumerator Guard() {
    var steps = Steps(); while (true) { bool advance; object yielded = null;
        try { advance = steps.MoveNext(); if (advance) yielded = steps.Current; }
        catch (System.Exception error) { report.Add("ERROR " + error); System.IO.File.WriteAllLines(path, report); UnityEngine.Debug.LogException(error); RestoreInputs(); yield break; }
        if (!advance) { RestoreInputs(); yield break; } yield return yielded;
    }
}
d.StartCoroutine(Guard()); return "H1 supplement started";
