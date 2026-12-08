// Chapter 3 note writing (the ferry cost note "Go to the island now" and the home note "Go home for today"):
// a left click anywhere while a bullet is still being written shows that whole bullet at once (user 2026-11-26).
// The next click goes on to the next bullet through the team's own input (its dialogue Next button, or a click
// outside the dialogue box), so quick clicks run through the bullets.
// - The team's Chapter3NoteView writes a bullet by raising its private visibleCharacters each frame; this sets it past
//   the end, and the view's own Update completes the bullet (writing sound stops, IsEntryWritten becomes true).
// - The click that reveals must not also advance: the team gate's ConsumeInput() is called on its press frame and on
//   its release frame (the dialogue's Next button and outside click act on release and check the gate). This runs
//   before the EventSystem (order -2000).
// - Added at run time to any loaded scene with a Chapter3NoteView (no scene file changes). No team file is changed.
using System.Reflection;
using ImPossible.Chapter3;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent, DefaultExecutionOrder(-2000)]
public sealed class Chapter3NoteClickReveal : MonoBehaviour
{
    public Chapter3NoteView view;
    public Chapter3Foundation chapter;

    static readonly FieldInfo WritingField = typeof(Chapter3NoteView).GetField("writing", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo VisibleField = typeof(Chapter3NoteView).GetField("visibleCharacters", BindingFlags.Instance | BindingFlags.NonPublic);

    bool swallowing;   // the press revealed a bullet: its release must not advance either

    bool Writing => view != null && view.isActiveAndEnabled && WritingField != null && (int)WritingField.GetValue(view) >= 0;

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || view == null) return;
        if (swallowing)
        {
            if (mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed) { Consume(); swallowing = false; }
            return;
        }
        if (!mouse.leftButton.wasPressedThisFrame) return;
        if (Time.timeScale <= 0f || chapter == null || chapter.IsPaused || !Writing || VisibleField == null) return;
        VisibleField.SetValue(view, 1e6f);
        Consume();
        swallowing = !mouse.leftButton.wasReleasedThisFrame;
    }

    void Consume()
    {
        var gate = chapter != null ? chapter.controlGate : null;
        if (gate != null) gate.ConsumeInput();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
        Add(SceneManager.GetActiveScene());
    }

    static void Loaded(Scene scene, LoadSceneMode mode) { Add(scene); }

    static void Add(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return;
        Chapter3NoteView view = null; Chapter3Foundation chapter = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<Chapter3NoteClickReveal>(true) != null) return;
            if (view == null) view = root.GetComponentInChildren<Chapter3NoteView>(true);
            if (chapter == null) chapter = root.GetComponentInChildren<Chapter3Foundation>(true);
        }
        if (view == null) return;
        var go = new GameObject("Ch3 Note Click Reveal (Runtime)");
        SceneManager.MoveGameObjectToScene(go, scene);
        var c = go.AddComponent<Chapter3NoteClickReveal>();
        c.view = view; c.chapter = chapter;
    }
}
