// Anim02 inside the team's S10 epilogue (ImPossible-Characters/docs/shots/anim02.md, user 2026-11-26: the whole S10
// picture, from the fade in to black, becomes our in-game animation; Worth Delivering 20 s, Later 26 s).
//
// Same method as InGameFlowBridge (V01, Anim01, V02): the team's S10 flow keeps running as it is and no team file is
// changed. This component listens to PostOfficeS10Controller's public events and shows ours on top (our own camera
// above the team's Main Camera) from the moment the flow starts its entry fade until it reports Completed. What the
// team's flow still does underneath, and what is heard and seen of it:
//   - its room tone, the clock's tick (and its rise at the end), the coworker with his walk, pose and footsteps, both
//     recorded lines and their captions (the caption canvas is lifted above our bars): all the team's, as they are
//   - its automatic letters and stamps are not drawn (Anim02Stage) and their desk sounds are muted: Bodhi's hands do
//     that work in our picture, with the sounds on our Timeline
//   - at Completed the team's own black cover and "Thank you for playing." take over; ours ends on black
// So that the team's flow reaches its beats when our Timeline does, a few of its public timing fields are set for the
// run (and put back afterwards):
//   - before its Start: the entry's three lengths and the time for the ordinary letters (PostOfficeS10Config)
//   - Later: the coworker's walking speed, set when he starts so that he arrives, and the question starts, at
//     dialogueAt on our Timeline; while the lines play, our Timeline follows the recording's own clock
//     (PostOfficeS10Response.RecordingTime) if it drifts more than a few frames
//   - at its Pullback: the pullback and fade lengths, so that its fade reaches black when our Timeline ends
// Switched off (or with no Timeline for the ending) the team's own S10 plays.
using System;
using System.Collections.Generic;
using ImPossible.PostOffice.H5;
using UnityEngine;
using UnityEngine.Playables;

// Before PostOfficeS10Controller (-180): its Start reads the config values set in ours.
[DisallowMultipleComponent, DefaultExecutionOrder(-200)]
public sealed class Anim02Bridge : MonoBehaviour
{
    [Serializable]
    public sealed class Ending
    {
        public PlayableDirector director;
        [Tooltip("The team's entry (fade, hold, return) and the time for its three ordinary letters, in seconds, for this run")]
        public float teamEntryFade = 3f, teamEntryHold = 2f, teamEntryReturn = 1.5f, teamSortingSeconds = 9f;
        [Tooltip("Later: our Timeline's time at which the coworker's question starts (below 0: no dialogue)")]
        public float dialogueAt = -1f;
    }

    [Header("The team's flow (scene objects; only public members are used)")]
    public PostOfficeS10Controller ending;

    [Header("Ours")]
    public GameObject root;
    public Camera viewCamera;
    public Canvas text;
    public Ending worth = new Ending(), later = new Ending();
    [Tooltip("Review labels (shot names, stand-in notes): shown only with showReviewLabels")]
    public GameObject[] reviewOnly = new GameObject[0];
    public bool replace = true;
    public bool showReviewLabels = true;
    [Tooltip("Our fade to black at the end; the team's fade is set to the same length")]
    public float fadeSeconds = 2f;
    [Tooltip("Where the reply starts in the team's second recording (PostOfficeS10Response.ReplyRecordingStart)")]
    public float replyRecordingStart = 3.3f;
    [Tooltip("Screen canvases of the team's that stay visible while ours plays (object names)")]
    public string[] keepCanvases = { "S10 Later Captions" };
    [Tooltip("The team's audio sources that stay silent while ours plays (the automatic letters' desk sounds)")]
    public string[] teamAudioOff = { "SFX Desk Interactions" };
    public bool logEvents = true;

    [Header("Review only (set in memory before a test Play, never saved)")]
    [Tooltip("Folder for Game view stills; empty = none")]
    public string captureFolder = "";
    [Tooltip("Our Timeline's seconds at which a still is saved, rising")]
    public float[] captureAt = new float[0];
    [Tooltip("Logs at the end which audio sources were heard while ours played (name / clip, first and last second)")]
    public bool logAudio;
    int captureNext;
    float nextAudio;
    readonly SortedDictionary<string, string> heard = new SortedDictionary<string, string>();

    public bool Playing { get { return playing != null; } }
    public double PlayingTime { get { return playing != null ? playing.director.time : -1.0; } }

    Ending playing;
    bool subscribed, armed, covering, endLogged, followDone;
    float began, lastRecording;
    float cameraDepth; bool cameraWasOn;
    float heldFade, heldHold, heldReturn, heldSorting, heldPullback, heldTeamFade, heldWalk;
    bool heldEnding, heldWalkSet;
    int corrections;
    readonly List<Canvas> hiddenCanvases = new List<Canvas>();
    readonly List<KeyValuePair<AudioSource, bool>> mutedAudio = new List<KeyValuePair<AudioSource, bool>>();
    readonly List<KeyValuePair<GameObject, bool>> reviewWas = new List<KeyValuePair<GameObject, bool>>();

    static bool Ready(Ending e) { return e != null && e.director != null && e.director.playableAsset != null; }

    Ending Chosen()
    {
        if (ending == null) return null;
        var e = ending.EndingVariant == PostOfficeS10EndingVariant.WorthDeliver ? worth : later;
        return Ready(e) && root != null ? e : null;
    }

    void OnEnable()
    {
        if (ending == null) { Debug.LogError("[Anim02] needs the team's S10 controller. The team's own S10 plays.", this); return; }
        ending.PhaseEntered += OnPhase;
        ending.FifthBasketLetterArrived += OnFifthBasket;
        ending.Completed += OnEnded;
        ending.Cancelled += OnEnded;
        subscribed = true;
    }

    void OnDisable()
    {
        if (!subscribed) return;
        subscribed = false;
        ending.PhaseEntered -= OnPhase;
        ending.FifthBasketLetterArrived -= OnFifthBasket;
        ending.Completed -= OnEnded;
        ending.Cancelled -= OnEnded;
        End();
        Disarm();
    }

    // The S10 controller is prepared in the chapter's Awake and begins in its own Start, where it reads its config.
    void Start()
    {
        if (!replace || ending == null || !ending.StartupPrepared || ending.config == null) return;
        var e = Chosen();
        if (e == null) return;
        var c = ending.config;
        heldFade = c.entryFadeSeconds; heldHold = c.basketIntroHoldSeconds; heldReturn = c.basketReturnSeconds; heldSorting = c.ordinarySortingSeconds;
        c.entryFadeSeconds = Mathf.Max(.1f, e.teamEntryFade);
        c.basketIntroHoldSeconds = Mathf.Max(0f, e.teamEntryHold);
        c.basketReturnSeconds = Mathf.Max(.1f, e.teamEntryReturn);
        c.ordinarySortingSeconds = Mathf.Max(.3f, e.teamSortingSeconds);
        armed = true;
        if (logEvents) Debug.Log("[Anim02] armed for " + ending.EndingVariant + ": team entry " + c.entryFadeSeconds + " + " + c.basketIntroHoldSeconds + " + " + c.basketReturnSeconds + " s, ordinary letters " + c.ordinarySortingSeconds + " s");
    }

    void Disarm()
    {
        if (armed && ending != null && ending.config != null)
        {
            var c = ending.config;
            c.entryFadeSeconds = heldFade; c.basketIntroHoldSeconds = heldHold; c.basketReturnSeconds = heldReturn; c.ordinarySortingSeconds = heldSorting;
        }
        armed = false;
        if (heldEnding && ending != null && ending.endingPresentation != null)
        { ending.endingPresentation.pullbackSeconds = heldPullback; ending.endingPresentation.fadeSeconds = heldTeamFade; }
        heldEnding = false;
        if (heldWalkSet && ending != null && ending.coworkerPresentation != null) ending.coworkerPresentation.walkMetresPerSecond = heldWalk;
        heldWalkSet = false;
    }

    void OnPhase(PostOfficeS10Controller.PhaseTicket ticket)
    {
        if (!ending.IsCurrent(ticket)) return;
        switch (ticket.Phase)
        {
            case PostOfficeS10Phase.EntryFade:
                if (armed) Begin(Chosen());
                break;
            case PostOfficeS10Phase.CoworkerIntro:
                if (playing == null || playing.dialogueAt < 0f) break;
                // the question starts on this frame: our Timeline stands on the cut into the coworker's shot
                Log("the question starts at " + playing.director.time.ToString("F3") + " s of ours (planned " + playing.dialogueAt.ToString("F3") + ")");
                if (Math.Abs(playing.director.time - playing.dialogueAt) < 1.0) Seek(playing.dialogueAt);
                break;
            case PostOfficeS10Phase.Pullback:
                if (playing == null || ending.endingPresentation == null) break;
                var p = ending.endingPresentation;
                if (!heldEnding) { heldPullback = p.pullbackSeconds; heldTeamFade = p.fadeSeconds; heldEnding = true; }
                p.fadeSeconds = Mathf.Max(.1f, fadeSeconds);
                p.pullbackSeconds = Mathf.Max(.1f, (float)(playing.director.duration - playing.director.time) - p.fadeSeconds);
                Log("the team's pullback starts at " + playing.director.time.ToString("F3") + " s of ours: its pullback " + p.pullbackSeconds.ToString("F2") + " s, fade " + p.fadeSeconds.ToString("F2") + " s");
                break;
        }
    }

    // Later: the coworker starts walking when the first letter lands in the fifth basket (the team's rule). His speed
    // is set so that he arrives, and so the question starts, when our Timeline reaches dialogueAt.
    void OnFifthBasket(int count)
    {
        if (count != 1 || playing == null || playing.dialogueAt < 0f) return;
        var cw = ending.coworkerPresentation; var sc = ending.scenePresentation;
        if (cw == null || sc == null || sc.approachRoute == null || sc.approachRoute.Length < 2) return;
        float length = 0f;
        for (int i = 1; i < sc.approachRoute.Length; i++)
            if (sc.approachRoute[i] != null && sc.approachRoute[i - 1] != null) length += Vector3.Distance(sc.approachRoute[i - 1].position, sc.approachRoute[i].position);
        float left = playing.dialogueAt - 0.05f - (float)playing.director.time;
        if (length <= .01f || left <= .3f) { Log("the coworker cannot be timed (route " + length.ToString("F2") + " m, " + left.ToString("F2") + " s left): the team's speed stays"); return; }
        if (!heldWalkSet) { heldWalk = cw.walkMetresPerSecond; heldWalkSet = true; }
        cw.walkMetresPerSecond = length / left;
        Log("the coworker starts at " + playing.director.time.ToString("F3") + " s of ours: " + length.ToString("F2") + " m in " + left.ToString("F2") + " s = " + cw.walkMetresPerSecond.ToString("F2") + " m/s (the team's " + heldWalk.ToString("F2") + ")");
    }

    void OnEnded(int generation)
    {
        if (playing != null) Log("the team's flow ended at " + playing.director.time.ToString("F3") + " s of ours (" + (Time.time - began).ToString("F3") + " s after the start)");
        End();
        Disarm();
    }

    void Begin(Ending e)
    {
        if (e == null || playing != null) return;
        playing = e; began = Time.time; corrections = 0; endLogged = false; followDone = false; lastRecording = 0f; captureNext = 0; nextAudio = 0f; heard.Clear();
        Cover();
        var team = Camera.main;
        if (viewCamera != null) { cameraDepth = viewCamera.depth; cameraWasOn = viewCamera.enabled; viewCamera.depth = (team != null ? team.depth : 0f) + 1f; viewCamera.enabled = true; }
        reviewWas.Clear();
        foreach (var g in reviewOnly) if (g != null) { reviewWas.Add(new KeyValuePair<GameObject, bool>(g, g.activeSelf)); g.SetActive(showReviewLabels); }
        root.SetActive(true);
        e.director.extrapolationMode = DirectorWrapMode.Hold;
        e.director.time = 0; e.director.Play(); e.director.Evaluate();
        Log("play " + ending.EndingVariant + " (" + e.director.duration.ToString("F2") + " s)");
    }

    void End()
    {
        if (playing == null) return;
        var e = playing; playing = null;
        if (e.director != null) e.director.Stop();
        if (root != null) root.SetActive(false);
        if (viewCamera != null) { viewCamera.depth = cameraDepth; viewCamera.enabled = cameraWasOn; }
        foreach (var w in reviewWas) if (w.Key != null) w.Key.SetActive(w.Value);
        reviewWas.Clear();
        Uncover();
        if (logAudio) { foreach (var h in heard) Log("heard " + h.Key + " " + h.Value + " s"); heard.Clear(); }
        Log("end (" + corrections + " time corrections)");
    }

    void Seek(double t)
    {
        playing.director.time = t;
        playing.director.Evaluate();
    }

    void Update()
    {
        if (playing == null || Time.timeScale <= 0f) return;
        var d = playing.director;
        if (d == null) { End(); return; }
        if (!endLogged && d.time >= d.duration - 0.0005) { endLogged = true; Log("our Timeline reached its end " + (Time.time - began).ToString("F3") + " s after the start; black holds until the team's flow completes"); }
        if (logAudio && Time.unscaledTime >= nextAudio)
        {
            nextAudio = Time.unscaledTime + 0.2f;
            string now = d.time.ToString("F1");
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (!a.isPlaying || a.mute || a.volume <= 0.0001f || a.clip == null) continue;
                string key = (IsOurs(a.transform) ? "ours: " : "team: ") + a.name + " / " + a.clip.name;
                string v;
                heard[key] = heard.TryGetValue(key, out v) ? v.Substring(0, v.IndexOf('~')) + "~" + now : now + "~" + now;
            }
        }
        if (!string.IsNullOrEmpty(captureFolder) && captureAt != null && captureNext < captureAt.Length && d.time >= captureAt[captureNext])
        {
            string name = ending.EndingVariant + "_" + Mathf.RoundToInt(captureAt[captureNext] * 100f).ToString("0000") + ".png";
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(captureFolder, name));
            captureNext++;
        }
        // Later, while the recorded lines play: the recording's own clock leads
        if (playing.dialogueAt < 0f || ending.Phase != PostOfficeS10Phase.CoworkerIntro) return;
        var r = ending.responsePresentation; var cw = ending.coworkerPresentation;
        if (r == null || cw == null || cw.firstVoice == null) return;
        if (followDone) return;
        float rt = r.RecordingTime;
        // the team's clock only runs forward through the two lines and falls back to 0 when the reply has ended (it then
        // waits for a letter in motion before its pullback): from there our Timeline runs on by itself
        if (rt + 0.001f < lastRecording)
        {
            followDone = true;
            Log("the recorded lines ended at " + d.time.ToString("F3") + " s of ours (" + corrections + " time corrections)");
            return;
        }
        lastRecording = rt;
        double target = rt < replyRecordingStart - 0.01f ? playing.dialogueAt + rt : playing.dialogueAt + cw.firstVoice.length + (rt - replyRecordingStart);
        if (Math.Abs(d.time - target) > 0.15 && target < d.duration) { Seek(target); corrections++; }
    }

    // The team's caption canvas is made when the question starts (by a listener that runs after ours, so it is looked
    // for every frame of the dialogue); its text stands in our bottom bar, over it.
    void LiftCaptions()
    {
        if (playing == null || playing.dialogueAt < 0f || ending.Phase != PostOfficeS10Phase.CoworkerIntro) return;
        var r = ending.responsePresentation;
        var canvas = r != null && r.Caption != null ? r.Caption.GetComponentInParent<Canvas>() : null;
        if (canvas != null && text != null) canvas.sortingOrder = text.sortingOrder + 10;
    }

    void Log(string s) { if (logEvents) Debug.Log("[Anim02] " + s); }

    // ------------------------------------------------------------------ the team's screen canvases and desk sounds
    void Cover() { covering = true; HideCanvases(); MuteTeamAudio(); }

    void Uncover()
    {
        covering = false;
        foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
        hiddenCanvases.Clear();
        foreach (var m in mutedAudio) if (m.Key != null) m.Key.mute = m.Value;
        mutedAudio.Clear();
    }

    void MuteTeamAudio()
    {
        if (mutedAudio.Count > 0 || teamAudioOff == null || teamAudioOff.Length == 0) return;
        foreach (var a in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (Array.IndexOf(teamAudioOff, a.name) < 0 || IsOurs(a.transform)) continue;
            mutedAudio.Add(new KeyValuePair<AudioSource, bool>(a, a.mute)); a.mute = true;
        }
        Log("the team's audio sources kept silent: " + mutedAudio.Count);
    }

    void HideCanvases()
    {
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!c.enabled || !c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
            if (IsOurs(c.transform) || Array.IndexOf(keepCanvases, c.name) >= 0) continue;
            c.enabled = false; hiddenCanvases.Add(c);
        }
    }

    bool IsOurs(Transform t) { return t.IsChildOf(transform) || (root != null && t.IsChildOf(root.transform)); }

    void LateUpdate()
    {
        if (!covering) return;
        LiftCaptions();
        // the team's pause menu is one of those canvases: while the game is paused they are drawn again
        if (Time.timeScale <= 0f) { foreach (var c in hiddenCanvases) if (c != null) c.enabled = true; hiddenCanvases.Clear(); }
        else HideCanvases();
    }
}
