// Bodhi's first-person arms (ImPossible-Characters/docs/24_postoffice_ingame.md §4.6, 2026-11-12). On the root of
// PF_Bodhi_FPArms, beside its Animator (BodhiFPSetup builds both).
// - While the arms show, the team's real top letter and the whole Return stamp (base, ink pad, neck, handle and the
//   "Return" label, as the team's S1OpeningController moves it) do not render: the hands hold copies (HandLetter, moved
//   by the clips; HandStamp, on the right hand bone). They render again when the arms hide. Only
//   Renderer.forceRenderingOff is touched, so the team's objects, colliders and scripts keep working underneath.
//   The stamp's renderers (paths containing stampPathPart) follow the hand stamp every frame: while a clip turns
//   HandStamp off (Halt, the empty hand, 2026-11-13 night) the team's Return stamp shows where it stands.
// - The work clips' events play the team's sounds through S1AudioFeedback (StampImpact, LetterPickup, BasketDrop).
//   Each event is passed on first (HandCue): BodhiAutoStamp keeps the thrown letter where it landed (2026-11-14).
// - InGameSequencePlayer shows and hides the arms (activeDuring) and a Timeline plays the clips. Without a Timeline,
//   Enter / Work / Stop / Rest / Halt drive the controller AC_Bodhi_FP (Enter -> Work_A <-> Work_B; Stop waits for the end of
//   the loop; Halt, V01 shot 02, holds its last frame).
using System;
using System.Collections.Generic;
using ImPossible.PostOffice.S1;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class BodhiFPArms : MonoBehaviour
{
    [Tooltip("Scene paths (from the scene root) of the team's renderers the hands replace while they show")]
    public string[] hideWhileShown =
    {
        "S1 Opening/Letter Pile/Letter 1/letternew",
        "S1 Opening/ReturnStamp/Stamp_Set/Stamp_Set_Model/Stamp_Set_ROOT/Stamp_Base",
        "S1 Opening/ReturnStamp/Stamp_Set/Stamp_Set_Model/Stamp_Set_ROOT/Ink_Pad",
        "S1 Opening/ReturnStamp/Stamp_Set/Stamp_Set_Model/Stamp_Set_ROOT/Stamp_Neck",
        "S1 Opening/ReturnStamp/Stamp_Set/Stamp_Set_Model/Stamp_Set_ROOT/Stamp_Handle",
        "S1 Opening/ReturnStamp/Stamp Label RETURN",
    };
    [Tooltip("Of hideWhileShown, the paths with this part are the stamp's: hidden only while the hand stamp (HandStamp) is on")]
    public string stampPathPart = "/ReturnStamp/";
    public bool playSounds = true;

    // every work-clip event, before its sound (the cue's name)
    public event Action<string> HandCue;

    static readonly int StopId = Animator.StringToHash("Stop");
    readonly List<Renderer> hidden = new List<Renderer>();
    readonly List<Renderer> stampHidden = new List<Renderer>();
    Animator animator;
    Transform handStamp;
    S1AudioFeedback audioFeedback;
    bool audioSearched;

    void Awake() { animator = GetComponent<Animator>(); }

    void OnEnable()
    {
        hidden.Clear();
        stampHidden.Clear();
        foreach (var path in hideWhileShown)
        {
            var t = FindInScenes(path);
            if (t == null) { Debug.LogWarning("[BodhiFPArms] not in the scene: " + path, this); continue; }
            bool stampPart = !string.IsNullOrEmpty(stampPathPart) && path.Contains(stampPathPart);
            foreach (var r in t.GetComponents<Renderer>())
                if (!r.forceRenderingOff) { r.forceRenderingOff = true; (stampPart ? stampHidden : hidden).Add(r); }
        }
        if (handStamp == null) handStamp = FindDeep(transform, "HandStamp");
        SyncStamp();
    }

    // the team's stamp renders while the hand stamp is off (the hand empty), and not while the hand holds the copy
    void LateUpdate() { SyncStamp(); }

    void SyncStamp()
    {
        bool inHand = handStamp == null || handStamp.gameObject.activeSelf;
        foreach (var r in stampHidden) if (r) r.forceRenderingOff = inHand;
    }

    void OnDisable()
    {
        foreach (var r in hidden) if (r) r.forceRenderingOff = false;
        foreach (var r in stampHidden) if (r) r.forceRenderingOff = false;
        hidden.Clear();
        stampHidden.Clear();
    }

    public void Show() { gameObject.SetActive(true); }

    // show the arms and play Enter (the hands come up from out of the work camera), then the work loop
    public void Enter()
    {
        Show();
        if (!animator) animator = GetComponent<Animator>();
        animator.SetBool(StopId, false);
        animator.Play("Enter", 0, 0f);
    }
    public void Hide() { gameObject.SetActive(false); }

    // back to the work loop; from Stop or Rest it starts at the work pose (there is no rest -> work clip yet)
    public void Work()
    {
        if (!animator) return;
        animator.SetBool(StopId, false);
        var st = animator.GetCurrentAnimatorStateInfo(0);
        if (st.IsName("Stop") || st.IsName("Rest")) animator.Play("Work_A", 0, 0f);
    }

    // at the end of the current work loop: Stop (the stamp set down), then Rest
    public void Stop() { if (animator) animator.SetBool(StopId, true); }

    public void Rest()
    {
        if (!animator) return;
        animator.SetBool(StopId, true);
        animator.Play("Rest", 0, 0f);
    }

    // V01 shots 02-03 (2026-11-13 night, the script's empty hand): the right hand reaches for the next letter, the paper
    // crane (HandCrane: from 11-13 22:40 the user's new crane, 19.4 cm across the wings, where V01 leaves it on the pile,
    // yaw 40) lands on it at frame 39 (1.3 s), the hand stops short of it (at least 48.5 mm from the paper), holds,
    // twitches, and draws back to the desk; the left hand rests on the desk and the Return stamp stays at home (HandStamp
    // off, the team's shows). It holds its last frame (4.6 s).
    public void Halt()
    {
        if (!animator) return;
        animator.SetBool(StopId, false);
        animator.Play("Halt", 0, 0f);
    }

    // animation events of A_Bodhi_FP_Work_A / _B (BodhiFPSetup): the name of an S1AudioCue
    public void OnHandCue(string cue)
    {
        var listeners = HandCue;
        if (listeners != null) listeners(cue);
        if (!playSounds) return;
        S1AudioCue c;
        if (!Enum.TryParse(cue, out c)) return;
        if (!audioSearched) { audioFeedback = FindFirstObjectByType<S1AudioFeedback>(FindObjectsInactive.Include); audioSearched = true; }
        if (audioFeedback) audioFeedback.Play(c);
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = FindDeep(c, name); if (f) return f; }
        return null;
    }

    // "Root/Child/..." in any loaded scene; the first part is a root object's name (inactive objects are found too)
    static Transform FindInScenes(string path)
    {
        int cut = path.IndexOf('/');
        string first = cut < 0 ? path : path.Substring(0, cut), rest = cut < 0 ? null : path.Substring(cut + 1);
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != first) continue;
                var t = rest == null ? root.transform : root.transform.Find(rest);
                if (t) return t;
            }
        }
        return null;
    }
}
