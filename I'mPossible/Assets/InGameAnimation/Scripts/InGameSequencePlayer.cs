// In-game animation sequences for Chapter 1 (ImPossible-Characters/docs/26_chapter1_build_plan.md, 2026-11-12).
// One player on the InGameAnimation root. The team's flow calls Play("V01", onDone) where a video or storyboard used to
// play; the player shows our own camera (Cinemachine + Timeline), keeps Bodhi's ears on the eye rig, and when the Timeline
// ends it hands the camera pose back to the team's Main Camera and calls onDone.
//
// The team's Main Camera is not changed: our SequenceCamera (Camera + CinemachineBrain, untagged) is switched on above
// it for the length of a sequence, so Camera.main and the team's camera code keep working underneath.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

public class InGameSequencePlayer : MonoBehaviour
{
    [Serializable]
    public class Sequence
    {
        public string id;                    // "V01", "V02", "V05", "S06", ...
        public PlayableDirector director;
        public GameObject[] activeDuring;    // Emilia, Bodhi's arms, our props: shown only while this sequence plays
        public bool handBackPose = true;     // copy our last camera pose to the team's Main Camera at the end
    }

    public Sequence[] sequences = new Sequence[0];
    public Camera sequenceCamera;            // our camera, inactive outside sequences
    public AudioListener eyeListener;        // on EyeRig: sound stays in Bodhi's ears through every cut (docs/25 rule 3)
    public bool logEvents = true;

    public static InGameSequencePlayer Instance { get; private set; }
    public bool IsPlaying { get { return current != null; } }
    public string CurrentId { get { return current != null ? current.id : null; } }
    public event Action<string> Started, Finished, Cancelled;

    Sequence current; Action onDone; Coroutine routine;
    Camera teamCamera; AudioListener teamListener; bool teamListenerWasOn;

    void Awake()
    {
        Instance = this;
        if (sequenceCamera) sequenceCamera.gameObject.SetActive(false);
        if (eyeListener) eyeListener.enabled = false;
        foreach (var s in sequences) Show(s, false);
    }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public bool Has(string id) { return Find(id) != null; }

    Sequence Find(string id)
    {
        foreach (var s in sequences) if (s != null && s.id == id && s.director && s.director.playableAsset) return s;
        return null;
    }

    // Returns false when there is no such sequence, so the caller can fall back to the team's video.
    public bool Play(string id, Action onComplete)
    {
        var s = Find(id);
        if (s == null || !isActiveAndEnabled) return false;
        if (current != null) Cancel();
        current = s; onDone = onComplete;
        teamCamera = Camera.main;
        teamListener = teamCamera ? teamCamera.GetComponent<AudioListener>() : null;
        teamListenerWasOn = teamListener && teamListener.enabled;
        if (eyeListener) { if (teamListener) teamListener.enabled = false; eyeListener.enabled = true; }
        Show(s, true);
        if (sequenceCamera)
        {
            if (teamCamera) sequenceCamera.depth = teamCamera.depth + 1f;
            sequenceCamera.gameObject.SetActive(true);
        }
        s.director.extrapolationMode = DirectorWrapMode.Hold;
        s.director.time = 0; s.director.Play(); s.director.Evaluate();
        routine = StartCoroutine(Run(s));
        if (logEvents) Debug.Log("[InGameSequence] play " + id + " (" + s.director.duration.ToString("F2") + " s)");
        if (Started != null) Started(id);
        return true;
    }

    IEnumerator Run(Sequence s)
    {
        while (s.director.time < s.director.duration - 0.0005 && s.director.state == PlayState.Playing) yield return null;
        End(true);
    }

    // The team's skip key: jump to the last frame so the end state is the same as after watching.
    public void Skip()
    {
        if (current == null) return;
        current.director.time = current.director.duration; current.director.Evaluate();
        End(true);
    }

    // Leave without the end callback (scene reset, chapter cancelled).
    public void Cancel() { if (current != null) End(false); }

    void End(bool completed)
    {
        var s = current; var done = onDone; current = null; onDone = null;
        if (routine != null) { StopCoroutine(routine); routine = null; }
        if (completed && s.handBackPose && sequenceCamera && teamCamera)
        {
            teamCamera.transform.SetPositionAndRotation(sequenceCamera.transform.position, sequenceCamera.transform.rotation);
            teamCamera.fieldOfView = sequenceCamera.fieldOfView;
        }
        s.director.Stop();
        if (sequenceCamera) sequenceCamera.gameObject.SetActive(false);
        if (eyeListener) eyeListener.enabled = false;
        if (teamListener) teamListener.enabled = teamListenerWasOn;
        Show(s, false);
        if (logEvents) Debug.Log("[InGameSequence] " + (completed ? "end " : "cancel ") + s.id);
        if (completed) { if (Finished != null) Finished(s.id); if (done != null) done(); }
        else if (Cancelled != null) Cancelled(s.id);
    }

    static void Show(Sequence s, bool on)
    {
        if (s == null || s.activeDuring == null) return;
        foreach (var g in s.activeDuring) if (g) g.SetActive(on);
    }
}
