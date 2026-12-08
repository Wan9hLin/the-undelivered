// Bodhi's hands in the automatic stamping after V01 (ImPossible-Characters/docs/24_postoffice_ingame.md §6 "자동 도장",
// 2026-11-13, quick version A). On BodhiArms in Prefabs/InGameAnimation.prefab (BodhiFPSetup.Nest adds it).
// - S1OpeningController.AutomaticSorting asks S1OpeningController.AutomaticLetterOverride for each automatic letter.
//   This plays the arms' work clips (A, B, A) from the seated work camera instead of the team's flying stamp and
//   letter. The team code still imprints the letter, completes it and shows the time cards.
// - Quick version: the hands always stamp with the Return stamp and throw into the Return (A) or Hold (B) basket,
//   whatever the letter's category is. The game state is still right (the team code records it).
// - First letter: the camera moves to the work camera and the hands come up into it (Enter, 2026-11-13: they start
//   out of the picture and end in the work pose). Between letters the hands hold the loop's start pose. Last letter: Stop (the stamp set down), the arms hide and the camera moves back.
// - The thrown letter stays where it landed (2026-11-14, user request). The work clips take the hand letter back to
//   the pile at the start of the next loop, so from the clip's BasketDrop event this follows the hand letter, and on the
//   frame it leaves the basket a copy is left where it lay: one per basket (Work_A = Return, Work_B = Hold; a clip
//   always lands on the same spot, so the newer copy replaces the older). The copies stay after the run, until the next
//   run starts or this component goes away. keepLandedLetters off: the letter goes back to the pile as before.
// - useHands off (or no arms): the team's own automatic stamping plays.
using System.Collections;
using System.Collections.Generic;
using ImPossible.PostOffice.S1;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class BodhiAutoStamp : MonoBehaviour
{
    public BodhiFPArms arms;
    public bool useHands = true;
    [Tooltip("Seated work camera (docs/24 stage 0, fp0_layout.json)")]
    public Vector3 workCameraPosition = new Vector3(-1.42f, 1.5141f, 3.185f);
    public Vector3 workCameraEuler = new Vector3(56.5f, 180f, 0f);
    public float cameraMoveSeconds = 0.8f;
    [Tooltip("Seconds into the camera move when Enter starts (the hands show from about 0.3 s into Enter)")]
    public float enterDelay = 0.3f;
    [Tooltip("The thrown letter stays in its basket (a copy where the hand letter landed) instead of going back to the pile with the next loop")]
    public bool keepLandedLetters = true;

    readonly List<Renderer> hiddenLetter = new List<Renderer>();
    Vector3 savedPosition;
    Quaternion savedRotation;
    bool cameraMoved;

    // the letters left in the baskets: one copy per work state (= basket)
    const float LeaveDistance = 0.01f;     // the hand letter moved 1 cm in one frame: it left the basket
    readonly Dictionary<string, GameObject> landedCopies = new Dictionary<string, GameObject>();
    GameObject landedRoot;
    string playingWork;                    // the work state Run is playing
    string landedWork;                     // from the BasketDrop event until the hand letter leaves the basket
    bool landedSeen;
    Vector3 landedPosition;
    Quaternion landedRotation;

    void OnEnable()
    {
        S1OpeningController.AutomaticLetterOverride = Play;
        if (arms) arms.HandCue += OnArmsCue;
    }

    void OnDisable()
    {
        if (S1OpeningController.AutomaticLetterOverride == (System.Func<S1OpeningController, int, int, Transform, IEnumerator>)Play)
            S1OpeningController.AutomaticLetterOverride = null;
        if (arms) arms.HandCue -= OnArmsCue;
        landedWork = null;
        ShowLetter();
    }

    void OnDestroy()
    {
        ClearLandedLetters();
        if (landedRoot) Destroy(landedRoot);
    }

    IEnumerator Play(S1OpeningController owner, int index, int count, Transform letter)
    {
        if (!useHands || arms == null || owner == null || owner.deskCamera == null) return null;
        return Run(owner, index, count, letter);
    }

    IEnumerator Run(S1OpeningController owner, int index, int count, Transform letter)
    {
        var animator = arms.GetComponent<Animator>();
        if (index == 0) ClearLandedLetters();   // a new run: the baskets as the team left them
        if (index == 0 || !arms.gameObject.activeInHierarchy)
        {
            // the camera bends down to the work camera; while it is nearly there the hands come up (Enter)
            var cam = owner.deskCamera.transform;
            savedPosition = cam.position;
            savedRotation = cam.rotation;
            cameraMoved = true;
            StartCoroutine(MoveCamera(owner, cam.position, cam.rotation, workCameraPosition, Quaternion.Euler(workCameraEuler)));
            yield return new WaitForSeconds(enterDelay);
            HideLetter(letter);     // the hands hold a copy of the letter: the team's letter on the pile does not render meanwhile
            arms.Enter();
            yield return WaitState(animator, "Enter");
        }

        HideLetter(letter);
        string state = index % 2 == 0 ? "Work_A" : "Work_B";
        playingWork = state;
        yield return PlayState(animator, state);
        playingWork = null;

        if (index < count - 1)
        {
            // hold the loop's start pose (= its end pose) until the next letter
            animator.Play(state, 0, 0f);
            animator.speed = 0f;
        }
        else
        {
            yield return PlayState(animator, "Stop");
            arms.Hide();
            if (cameraMoved)
            {
                var cam = owner.deskCamera.transform;
                yield return MoveCamera(owner, cam.position, cam.rotation, savedPosition, savedRotation);
                cameraMoved = false;
            }
        }
        ShowLetter();
    }

    // try-out in Play mode (right-click the component): skips the tutorial and V01 and starts the automatic stamping
    [ContextMenu("Try now: automatic stamping (Play mode)")]
    public void TryNow()
    {
        if (!Application.isPlaying) { Debug.LogWarning("[BodhiAutoStamp] press Play first", this); return; }
        var owner = FindFirstObjectByType<S1OpeningController>();
        if (owner == null) { Debug.LogWarning("[BodhiAutoStamp] no S1OpeningController", this); return; }
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        ClearLandedLetters();
        owner.StopAllCoroutines();
        if (arms) arms.Hide();
        // the five manual letters count as done (only for this try-out; the automatic phase needs the tutorial complete)
        var run = typeof(S1OpeningController).GetField("run", F).GetValue(owner);
        run.GetType().GetField("<CompletedCount>k__BackingField", F).SetValue(run, S1RunState.AuthoredCount);
        typeof(S1OpeningController).GetMethod("PrepareAutoSortDesk", F).Invoke(owner, null);
        typeof(S1OpeningController).GetMethod("StartAutoSort", F).Invoke(owner, null);
    }

    static IEnumerator PlayState(Animator animator, string state)
    {
        animator.speed = 1f;
        animator.Play(state, 0, 0f);
        return WaitState(animator, state);
    }

    // waits for one play of the state the animator was just told to play
    static IEnumerator WaitState(Animator animator, string state)
    {
        animator.Update(0f);
        float length = animator.GetCurrentAnimatorStateInfo(0).length;
        for (float t = 0f; t < length; t += Time.deltaTime) yield return null;
    }

    IEnumerator MoveCamera(S1OpeningController owner, Vector3 fromPosition, Quaternion fromRotation,
        Vector3 toPosition, Quaternion toRotation)
    {
        float seconds = Mathf.Max(0.01f, cameraMoveSeconds);
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            owner.SetDeskViewPose(Vector3.Lerp(fromPosition, toPosition, k), Quaternion.Slerp(fromRotation, toRotation, k));
            yield return null;
        }
        owner.SetDeskViewPose(toPosition, toRotation);
    }

    // BodhiFPArms passes on the work clips' events: at BasketDrop the hand letter has landed in the basket
    void OnArmsCue(string cue)
    {
        if (cue != "BasketDrop" || !keepLandedLetters || playingWork == null) return;
        landedWork = playingWork;
        landedSeen = false;
    }

    // after the animators: follow the landed hand letter; on the frame it leaves the basket (the next loop takes it
    // back to the pile, or the arms hide) a copy is left where it lay, so the basket is never empty and never shows two
    void LateUpdate()
    {
        if (landedWork == null) return;
        var handLetter = arms ? arms.transform.Find("HandLetter") : null;
        if (handLetter == null) { landedWork = null; return; }
        bool gone = !handLetter.gameObject.activeInHierarchy;
        if (!gone && (!landedSeen || (handLetter.position - landedPosition).sqrMagnitude <= LeaveDistance * LeaveDistance))
        {
            landedPosition = handLetter.position;
            landedRotation = handLetter.rotation;
            landedSeen = true;
            return;
        }
        if (landedSeen) LeaveLetter(handLetter, landedWork, landedPosition, landedRotation);
        landedWork = null;
    }

    void LeaveLetter(Transform handLetter, string work, Vector3 position, Quaternion rotation)
    {
        GameObject old;
        if (landedCopies.TryGetValue(work, out old) && old) { old.SetActive(false); Destroy(old); }
        if (landedRoot == null)
        {
            landedRoot = new GameObject("BodhiLandedLetters");
            var scene = gameObject.scene;
            if (scene.IsValid() && scene.isLoaded && landedRoot.scene != scene) SceneManager.MoveGameObjectToScene(landedRoot, scene);
        }
        var copy = Instantiate(handLetter.gameObject, position, rotation, landedRoot.transform);
        copy.name = "LandedLetter_" + work;
        copy.transform.localScale = handLetter.lossyScale;
        landedCopies[work] = copy;
    }

    void ClearLandedLetters()
    {
        foreach (var copy in landedCopies.Values) if (copy) Destroy(copy);
        landedCopies.Clear();
        landedWork = null;
        playingWork = null;
    }

    void HideLetter(Transform letter)
    {
        ShowLetter();
        if (letter == null) return;
        foreach (var r in letter.GetComponentsInChildren<Renderer>())
            if (!r.forceRenderingOff) { r.forceRenderingOff = true; hiddenLetter.Add(r); }
    }

    void ShowLetter()
    {
        foreach (var r in hiddenLetter) if (r) r.forceRenderingOff = false;
        hiddenLetter.Clear();
    }
}
