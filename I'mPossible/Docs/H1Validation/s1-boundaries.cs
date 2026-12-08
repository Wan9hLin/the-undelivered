var s = UnityEngine.Object.FindFirstObjectByType<ImPossible.PostOffice.S1.S1OpeningController>();
var report = new System.Collections.Generic.List<string>(); string path = "Library/CodexH1Validation/s1-boundaries.txt";
const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
object Field(string name) => s.GetType().GetField(name, flags).GetValue(s);
void Set(string name, object value) => s.GetType().GetField(name, flags).SetValue(s, value);
object Call(string name, params object[] args) => s.GetType().GetMethod(name, flags).Invoke(s, args);
var presenter = s.GetComponent<ImPossible.Shared.SharedSequencePresenter>();
var originalInputs = UnityEngine.InputSystem.InputSystem.settings;
var probeInputs = UnityEngine.Object.Instantiate(originalInputs);
probeInputs.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
probeInputs.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
UnityEngine.InputSystem.InputSystem.settings = probeInputs;
void RestoreInputs() { if (originalInputs != null) UnityEngine.InputSystem.InputSystem.settings = originalInputs; UnityEngine.Object.Destroy(probeInputs); }
ImPossible.PostOffice.S1.S1RunState State() => (ImPossible.PostOffice.S1.S1RunState)Field("run");
void Check(string label, bool passed) { report.Add((passed ? "PASS " : "FAIL ") + label); System.IO.File.WriteAllLines(path, report); if (!passed) throw new System.Exception(label); }
System.Collections.IEnumerator SetupExtra(int extras) {
    s.NewGame(); presenter.AdvanceClock(18f); yield return null; yield return null;
    for (int i = 0; i < 5 + extras; i++) { var run = State(); run.PickLetter(); run.ViewBack(); run.ViewArchive(); run.SelectStamp(run.CurrentLetter.category); run.ImprintSelectedStamp(); Call("Place", run.CurrentLetter.category); }
}
void Mouse(UnityEngine.Vector2 position, bool held) {
    var state = new UnityEngine.InputSystem.LowLevel.MouseState { position = position };
    if (held) state = state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left);
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, state);
}
System.Collections.IEnumerator Flip(bool fromBack, float delta) {
    if (State().IsHoldingLetter) { Call("StopLetterMotion"); State().CancelLetter(); }
    Call("InspectLetter"); yield return new UnityEngine.WaitForSeconds(.36f);
    // Both faces use the same drag implementation. Seed the opposite face when needed.
    var active = (UnityEngine.Transform)Field("activeLetter");
    if (fromBack) { active.rotation *= UnityEngine.Quaternion.AngleAxis(180f, UnityEngine.Vector3.forward); Set("inspectTurn", 1f); }
    var original = active.rotation; var center = active.position;
    // A point on the visual's local right axis maps to the printed envelope's left/right screen edge.
    var screenRight = s.deskCamera.transform.right;
    var positive = active.InverseTransformDirection(screenRight).x >= 0f ? UnityEngine.Vector3.right : UnityEngine.Vector3.left;
    var leftLocal = -positive * .1f; var rightLocal = positive * .1f;
    var leftBefore = active.TransformPoint(leftLocal); var rightBefore = active.TransformPoint(rightLocal);
    Set("inspectDragStartRotation", active.rotation);
    Set("inspectDragAngle", UnityEngine.Mathf.Sign(delta) * 15f);
    Call("SetInspectionRotation");
    float leftDepth = UnityEngine.Vector3.Dot(active.TransformPoint(leftLocal) - leftBefore, s.deskCamera.transform.forward);
    float rightDepth = UnityEngine.Vector3.Dot(active.TransformPoint(rightLocal) - rightBefore, s.deskCamera.transform.forward);
    Check((fromBack ? "Back " : "Front ") + (delta < 0 ? "left drag moves left edge back" : "right drag moves right edge back"), delta < 0 ? leftDepth > rightDepth : rightDepth > leftDepth);
    yield return null;
    Call("StopLetterMotion"); State().CancelLetter();
    // Return to Desk for the next independent probe without touching source code.
    var mode = s.GetType().GetField("mode", flags); mode.SetValue(s, System.Enum.Parse(mode.FieldType, "Desk"));
}
System.Collections.IEnumerator Steps() {
    UnityEngine.Application.runInBackground = true;
    if (UnityEngine.InputSystem.Mouse.current == null) UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
    s.NewGame(); presenter.AdvanceClock(18f); yield return null; yield return null;
    yield return Flip(false, -1000f); yield return Flip(false, 1000f); yield return Flip(true, -1000f); yield return Flip(true, 1000f);
    for (int extras = 0; extras < 3; extras++) {
        yield return SetupExtra(extras); var run = State(); run.PickLetter(); run.ViewBack(); run.ViewArchive(); run.SelectStamp(run.CurrentLetter.category); run.ImprintSelectedStamp();
        Call("BeginLetterDrag", ((UnityEngine.Transform[])Field("letterVisuals"))[run.CurrentLetterIndex]);
        Set("extraElapsed", 20.1f); yield return new UnityEngine.WaitForSeconds(.12f);
        Check("20s with " + extras + " extra letters waits for active drag", Field("flowStage").ToString() == "Extra" && Field("mode").ToString() == "DraggingLetter");
        Mouse(new UnityEngine.Vector2(-500, -500), false); Call("FinishLetterDrag", new UnityEngine.Vector2(-500, -500)); yield return new UnityEngine.WaitForSeconds(.12f);
        Check("Drag release safely enters time card with " + extras + " extras", Field("flowStage").ToString() == "TimeCard" && run.CompletedCount == 5 + extras && !run.IsAutomaticPhase);
    }
    s.NewGame(); yield return null;
    System.Action<string> resetAtEnd = id => { if (id == "V00") s.NewGame(); };
    s.VideoCompleted += resetAtEnd; presenter.AdvanceClock(18f); yield return null; yield return null; s.VideoCompleted -= resetAtEnd;
    Check("Completion listener restarting cannot advance old tutorial", Field("flowStage").ToString() == "Intro" && presenter.IsPlaying && State().CompletedCount == 0);
    report.Add("COMPLETE S01 boundary supplement"); System.IO.File.WriteAllLines(path, report);
}
System.Collections.IEnumerator Guard() {
    var stack = new System.Collections.Generic.Stack<System.Collections.IEnumerator>(); stack.Push(Steps());
    while (stack.Count > 0) { bool advance; object yielded = null;
        try { advance = stack.Peek().MoveNext(); if (advance) yielded = stack.Peek().Current; }
        catch (System.Exception error) { report.Add("ERROR " + error); System.IO.File.WriteAllLines(path, report); UnityEngine.Debug.LogException(error); RestoreInputs(); yield break; }
        if (!advance) { stack.Pop(); continue; }
        if (yielded is System.Collections.IEnumerator nested) { stack.Push(nested); continue; }
        yield return yielded;
    }
    RestoreInputs();
}
// A separate runner survives Restart's cancellation of S01's own sequence coroutine.
var runner = new UnityEngine.GameObject("S01 Boundary Probe").AddComponent<ImPossible.Shared.Interaction.ObjectInspectionPresenter>(); runner.StartCoroutine(Guard());
return "S01 boundary supplement started";
