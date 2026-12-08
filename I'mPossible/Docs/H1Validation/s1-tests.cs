var s = UnityEngine.Object.FindFirstObjectByType<ImPossible.PostOffice.S1.S1OpeningController>();
if (s == null || !UnityEditor.EditorApplication.isPlaying) throw new System.InvalidOperationException("Open PostOffice in Play Mode first.");
var report = new System.Collections.Generic.List<string>();
string path = "Library/CodexH1Validation/s1-results.txt";
const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
object Field(string name) => typeof(ImPossible.PostOffice.S1.S1OpeningController).GetField(name, flags).GetValue(s);
void Set(string name, object value) => typeof(ImPossible.PostOffice.S1.S1OpeningController).GetField(name, flags).SetValue(s, value);
object Call(string name, params object[] args) => typeof(ImPossible.PostOffice.S1.S1OpeningController).GetMethod(name, flags).Invoke(s, args);
void Check(string name, bool pass) { report.Add((pass ? "PASS " : "FAIL ") + name); System.IO.File.WriteAllLines(path, report); if (!pass) throw new System.Exception(name); }
ImPossible.PostOffice.S1.S1RunState State() => (ImPossible.PostOffice.S1.S1RunState)Field("run");
var events = new System.Collections.Generic.List<string>();
s.RunStarted += () => events.Add("NEW");
s.TutorialCompleted += () => events.Add("TUTORIAL");
s.VideoStarted += id => events.Add("START " + id);
s.VideoCompleted += id => events.Add("END " + id);
s.OpeningCompleted += () => events.Add("COMPLETE");
var presenter = s.GetComponent<ImPossible.Shared.SharedSequencePresenter>();
var gate = s.GetComponent<ImPossible.Shared.PlayerControlGate>();
bool preparedUnderCover = false;
presenter.onBeforeReveal.AddListener(id => { if (id == "V01") preparedUnderCover = presenter.background.color.a > .99f && State().IsAutomaticPhase; });
System.Collections.IEnumerator ProcessOne(bool verifyFirst = false) {
    var state = State(); var category = state.CurrentLetter.category; var visual = ((UnityEngine.Transform[])Field("letterVisuals"))[state.CurrentLetterIndex];
    Call("InspectLetter"); yield return new UnityEngine.WaitForSeconds(.36f);
    if (verifyFirst) {
        Check("Entity letter remains centered at current inspection distance", UnityEngine.Vector3.Distance(visual.position, s.deskCamera.transform.position + s.deskCamera.transform.forward * .36f) < .001f);
        Call("CloseLetterView"); Check("E close eligibility remains locked before back/archive", Field("mode").ToString() == "Inspect");
    }
    state.ViewBack(); state.ViewArchive(); Call("CloseLetterView"); yield return new UnityEngine.WaitForSeconds(.28f);
    if (verifyFirst) {
        Call("InspectLetter"); yield return new UnityEngine.WaitForSeconds(.36f); Check("Per-letter archive read survives put-down/reopen", state.ViewedBack && state.ViewedArchive); Call("CloseLetterView"); yield return new UnityEngine.WaitForSeconds(.28f);
    }
    var stamp = System.Linq.Enumerable.First(s.GetComponentsInChildren<ImPossible.PostOffice.S1.S1WorldTarget>(), t => t.kind == ImPossible.PostOffice.S1.S1TargetKind.Stamp && t.category == category);
    Call("Stamp", stamp); yield return new UnityEngine.WaitForSeconds(.2f);
    if (verifyFirst) { Call("InspectLetter"); Check("Selected stamp suppresses reading", Field("mode").ToString() == "Desk"); }
    Call("ImprintLetter"); yield return new UnityEngine.WaitForSeconds(1.1f);
    Check("Manual correct stamp commits " + state.CurrentLetter.id, state.IsStamped);
    var renderer = visual.GetComponentInChildren<UnityEngine.Renderer>();
    int authoredIndex = System.Array.IndexOf((UnityEngine.Transform[])Field("authoredVisuals"), visual);
    Check("Manual stamped atlas matches authored ID", renderer.material.GetTexture("_BaseMap") == s.stampedLetterTextures[authoredIndex]);
    if (verifyFirst) { var wrong = category == ImPossible.PostOffice.S1.MailCategory.Deliver ? ImPossible.PostOffice.S1.MailCategory.Return : ImPossible.PostOffice.S1.MailCategory.Deliver; int count = state.CompletedCount; Call("Place", wrong); Check("Wrong basket does not process letter", state.CompletedCount == count); }
    Call("CaptureLetter", visual);
    var basket = System.Linq.Enumerable.First(s.GetComponentsInChildren<ImPossible.PostOffice.S1.S1WorldTarget>(), t => t.kind == ImPossible.PostOffice.S1.S1TargetKind.Basket && t.category == category).GetComponent<UnityEngine.Collider>();
    string id = state.CurrentLetter.id; int before = state.CompletedCount; bool fifth = before == 4;
    var placement = s.StartCoroutine((System.Collections.IEnumerator)Call("PlaceDraggedLetter", category, basket));
    Set("letterRoutine", placement);
    yield return new UnityEngine.WaitForSeconds(.2f);
    Check("Letter processing waits for basket animation " + id, state.CompletedCount == before);
    if (fifth) Check("Tutorial flag not set before fifth drop completes", !ImPossible.Shared.Session.GameSessionState.GetFlag(ImPossible.Shared.Session.GameSessionState.S01TutorialDone));
    yield return new UnityEngine.WaitForSeconds(.78f);
    Check("Letter accepted after animation " + id, state.CompletedCount == before + 1);
}
System.Collections.IEnumerator Until(System.Func<bool> condition, float timeout, string label) {
    float start = UnityEngine.Time.time;
    while (!condition() && UnityEngine.Time.time - start < timeout) yield return null;
    Check(label, condition());
}
System.Collections.IEnumerator Steps() {
    s.NewGame(); yield return null;
    Check("Restart creates shared new run and V00 starts once", events.Count == 2 && events[0] == "NEW" && events[1] == "START V00");
    var def = (ImPossible.Shared.SharedSequenceDefinition)typeof(ImPossible.Shared.SharedSequencePresenter).GetField("definition", flags).GetValue(presenter);
    Check("V00 preserved: 18 seconds, direct cut, team-logo opening", def.duration == 18f && def.fadeOutSeconds == 0f && def.openingSeconds == 3f && presenter.subtitle.text.Contains("TEAM LOGO"));
    presenter.AdvanceClock(18f); yield return null; yield return null;
    Check("V00 complete unlocks original desk", Field("mode").ToString() == "Desk" && gate.Allows(ImPossible.Shared.ControlChannels.All));
    for (int i = 0; i < 5; i++) yield return ProcessOne(i == 0);
    Check("Fifth completed drop writes tutorial flag exactly once", ImPossible.Shared.Session.GameSessionState.GetFlag(ImPossible.Shared.Session.GameSessionState.S01TutorialDone) && System.Linq.Enumerable.Count(events, e => e == "TUTORIAL") == 1);
    var ids = new System.Collections.Generic.HashSet<string>();
    for (int i = 0; i < 3; i++) { ids.Add(State().CurrentLetter.id); yield return ProcessOne(); }
    Check("Eight authored letters do not repeat and fast path enters time card", ids.Count == 3 && State().CompletedCount == 8 && Field("flowStage").ToString() == "TimeCard");
    Check("Time card keeps existing table and no automatic letters", !State().IsAutomaticPhase && !((UnityEngine.Transform[])Field("letterVisuals"))[8].gameObject.activeSelf);
    yield return Until(() => presenter.IsPlaying, 7f, "Crane and V01 start automatically without click");
    def = (ImPossible.Shared.SharedSequenceDefinition)typeof(ImPossible.Shared.SharedSequencePresenter).GetField("definition", flags).GetValue(presenter);
    Check("V01 preserved 10s and 1.5s fade", def.duration == 10f && def.fadeOutSeconds == 1.5f);
    presenter.AdvanceClock(8.5f);
    Check("BeforeReveal prepares table while cover still opaque", State().IsAutomaticPhase && ((UnityEngine.Transform[])Field("letterVisuals"))[8].gameObject.activeSelf && s.craneOnTable.activeSelf && preparedUnderCover);
    presenter.AdvanceClock(10f); yield return null; yield return null;
    Check("V01 completion starts automatic phase once", Field("flowStage").ToString() == "Auto" && System.Linq.Enumerable.Count(events, e => e == "START V01") == 1 && System.Linq.Enumerable.Count(events, e => e == "END V01") == 1);
    var automaticMaterials = (UnityEngine.Material[])Field("automaticEnvelopeMaterials");
    for (int i = 0; i < 3; i++) {
        yield return Until(() => automaticMaterials[i].GetTexture("_BaseMap") == s.stampedLetterTextures[i], 8f, "Automatic stamped atlas L0" + (i + 1));
        yield return Until(() => State().AutomaticCompletedCount >= i + 1, 3f, "Automatic letter flies into matching basket " + i);
    }
    yield return Until(() => Field("flowStage").ToString() == "Complete", 4f, "S01 reaches real endpoint");
    Check("Endpoint event exactly once", System.Linq.Enumerable.Count(events, e => e == "COMPLETE") == 1);
    Call("FinishOpening"); Check("Duplicate endpoint call ignored", System.Linq.Enumerable.Count(events, e => e == "COMPLETE") == 1);
    s.NewGame(); yield return null; Check("Restart clears tutorial and cancels old sequence", !ImPossible.Shared.Session.GameSessionState.GetFlag(ImPossible.Shared.Session.GameSessionState.S01TutorialDone) && State().CompletedCount == 0 && presenter.IsPlaying);
    presenter.AdvanceClock(18f); yield return null; yield return null;
    // Reach the existing extra boundary through valid state actions, then exercise real timer/inspection safety.
    for (int i = 0; i < 5; i++) { var state = State(); state.PickLetter(); state.ViewBack(); state.ViewArchive(); state.SelectStamp(state.CurrentLetter.category); state.ImprintSelectedStamp(); Call("Place", state.CurrentLetter.category); }
    Call("InspectLetter"); yield return new UnityEngine.WaitForSeconds(.36f); Set("extraElapsed", 19.98f); yield return new UnityEngine.WaitForSeconds(.12f);
    Check("20s expiry does not cut active inspection", Field("flowStage").ToString() == "Extra" && Field("mode").ToString() == "Inspect");
    State().ViewBack(); State().ViewArchive(); Call("CloseLetterView"); yield return new UnityEngine.WaitForSeconds(.35f);
    Check("Safe return enters time card; remaining letters preserved", Field("flowStage").ToString() == "TimeCard" && State().CompletedCount == 5 && ((UnityEngine.Transform[])Field("letterVisuals"))[5].gameObject.activeSelf && !State().IsAutomaticPhase);
    s.NewGame(); yield return null; presenter.AdvanceClock(18f); yield return null; yield return null;
    for (int i = 0; i < 5; i++) { var state = State(); state.PickLetter(); state.ViewBack(); state.ViewArchive(); state.SelectStamp(state.CurrentLetter.category); state.ImprintSelectedStamp(); Call("Place", state.CurrentLetter.category); }
    Set("extraElapsed", 20.1f); yield return null; yield return null; Check("Empty 20s route automatically enters time card", Field("flowStage").ToString() == "TimeCard");
    s.NewGame(); yield return null; Check("Final reset restores original unstamped L01 and hides crane", !s.craneOnTable.activeSelf && !State().ViewedArchive && ((UnityEngine.Transform[])Field("letterVisuals"))[0].gameObject.activeSelf);
    report.Add("COMPLETE S01 integration"); report.Add("EVENTS " + string.Join(" -> ", events)); System.IO.File.WriteAllLines(path, report);
}
System.Collections.IEnumerator Guard() {
    var steps = Steps();
    while (true) {
        bool advance; object yielded = null;
        try { advance = steps.MoveNext(); if (advance) yielded = steps.Current; }
        catch (System.Exception error) { report.Add("ERROR " + error); System.IO.File.WriteAllLines(path, report); UnityEngine.Debug.LogException(error); yield break; }
        if (!advance) yield break; yield return yielded;
    }
}
s.StartCoroutine(Guard());
return "S01 integration started";
