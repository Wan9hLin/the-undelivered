var p = UnityEngine.Object.FindFirstObjectByType<ImPossible.CompactDistrict.CompactDistrictTestPlayer>();
if (p == null || !UnityEditor.EditorApplication.isPlaying) throw new System.InvalidOperationException("Open CompactDistrict in Play first.");
var report = new System.Collections.Generic.List<string>(); string path = "Library/CodexH1Validation/k1-results.txt";
void Check(string label, bool passed) { report.Add((passed ? "PASS " : "FAIL ") + label); System.IO.File.WriteAllLines(path, report); if (!passed) throw new System.Exception(label); }
var originalInputs = UnityEngine.InputSystem.InputSystem.settings;
var probeInputs = UnityEngine.Object.Instantiate(originalInputs);
probeInputs.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
probeInputs.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
UnityEngine.InputSystem.InputSystem.settings = probeInputs;
void RestoreInputs() { if (originalInputs != null) UnityEngine.InputSystem.InputSystem.settings = originalInputs; UnityEngine.Object.Destroy(probeInputs); }
if (UnityEngine.InputSystem.Keyboard.current == null) UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
if (UnityEngine.InputSystem.Mouse.current == null) UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
void Keys(params UnityEngine.InputSystem.Key[] keys) => UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));
System.Collections.IEnumerator Steps() {
    UnityEngine.Application.runInBackground = true;
    var inspection = System.Linq.Enumerable.FirstOrDefault(UnityEngine.Object.FindObjectsByType<ImPossible.Shared.Interaction.ObjectInspectionPresenter>(UnityEngine.FindObjectsSortMode.None), x => x.IsOpen);
    if (inspection != null && inspection.IsOpen) { yield return new UnityEngine.WaitForSeconds(1.2f); inspection.RequestClose(); yield return null; }
    Check("Original street has no H1 sample drivers or player adapter", UnityEngine.Object.FindFirstObjectByType<ImPossible.Shared.Samples.H1SampleDriver>() == null && p.GetComponent<ImPossible.Shared.SharedPlayerAdapter>() == null);
    var spawn = UnityEngine.GameObject.Find("TestSpawnPoint"); Check("Original spawn anchor exists", spawn != null); p.ResetPose(spawn.transform); yield return null; var camera = p.GetComponentInChildren<UnityEngine.Camera>(); var start = p.transform.position; Keys(); yield return null;
    p.SetCursorLocked(true); Keys(UnityEngine.InputSystem.Key.W); yield return new UnityEngine.WaitForSeconds(.4f); Keys(); yield return null;
    report.Add("INFO walking " + start + " -> " + p.transform.position + " timeScale=" + UnityEngine.Time.timeScale); Check("Original walking responds", UnityEngine.Vector3.Distance(p.transform.position, start) > .2f);
    var fields = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    typeof(ImPossible.CompactDistrict.CompactDistrictTestPlayer).GetField("pitch", fields).SetValue(p, 20f); camera.transform.localRotation = UnityEngine.Quaternion.Euler(20f, 0f, 0f);
    var before = p.transform.rotation;
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState { delta = new UnityEngine.Vector2(30f, 0f) }); yield return null; yield return null;
    Check("Horizontal look remains level with nonzero pitch", UnityEngine.Quaternion.Angle(before, p.transform.rotation) > .1f && UnityEngine.Vector3.Dot(p.transform.up, UnityEngine.Vector3.up) > .999f);
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState { delta = new UnityEngine.Vector2(0f, -2000f) }); yield return null; yield return null;
    float pitch = UnityEngine.Mathf.DeltaAngle(0f, camera.transform.localEulerAngles.x); Check("Standing pitch clamps at 80 degrees", UnityEngine.Mathf.Abs(pitch - 80f) < .2f);
    Keys(UnityEngine.InputSystem.Key.Escape); yield return null; yield return null; Keys(); yield return null;
    Check("Original Escape releases cursor", !p.CursorLocked);
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left)); yield return null; yield return null;
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState()); yield return null;
    Check("Original click restores cursor", p.CursorLocked);
    var labels = UnityEngine.Object.FindObjectsByType<ImPossible.Localization.LocalizedTMPText>(UnityEngine.FindObjectsSortMode.None);
    ImPossible.Localization.LocalizationManager.SetLanguage("zh"); yield return null;
    Check("Original Chinese signs refresh", labels.Length > 0 && System.Linq.Enumerable.All(labels, l => l.GetComponent<TMPro.TMP_Text>().text == ImPossible.Localization.LocalizationManager.Get(l.Key)));
    ImPossible.Localization.LocalizationManager.SetLanguage("en"); yield return null;
    Check("Original English signs refresh", System.Linq.Enumerable.All(labels, l => l.GetComponent<TMPro.TMP_Text>().text == ImPossible.Localization.LocalizationManager.Get(l.Key)));
    Check("Original task doorway anchors preserved", UnityEngine.GameObject.Find("Task1_Apartment302_Doorway") != null && UnityEngine.GameObject.Find("Task2_Doorway") != null && UnityEngine.GameObject.Find("Task3_Doorway") != null);
    report.Add("COMPLETE K1 compatibility"); System.IO.File.WriteAllLines(path, report);
}
System.Collections.IEnumerator Guard() {
    var steps = Steps(); while (true) { bool advance; object yielded = null;
        try { advance = steps.MoveNext(); if (advance) yielded = steps.Current; }
        catch (System.Exception error) { report.Add("ERROR " + error); System.IO.File.WriteAllLines(path, report); UnityEngine.Debug.LogException(error); RestoreInputs(); yield break; }
        if (!advance) { RestoreInputs(); yield break; } yield return yielded;
    }
}
var runner = new UnityEngine.GameObject("K1 Validation Runner").AddComponent<ImPossible.Shared.Interaction.ObjectInspectionPresenter>(); runner.StartCoroutine(Guard());
return "K1 compatibility started";


