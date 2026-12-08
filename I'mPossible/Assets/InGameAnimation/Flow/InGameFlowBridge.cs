// Our in-game animation inside the team's Chapter 1 flow (ImPossible-Characters/docs/26_chapter1_build_plan.md,
// "팀 코드 연결"; user 2026-11-14: one scene, PostOffice_animate4, that joins everything made so far, to see the flow).
//
// The team's flow keeps running as it is and no team file is changed. This component listens to its public events and,
// where the flow shows one of three things, shows ours on top instead (our own camera above the team's Main Camera):
//
//   the team's flow                                              ours
//   V01 video slot (crane video)                                 V01 Timeline
//   automatic letters 9:16, 10:48, 12:03 + the 5:47 PM desk      Anim01 Timeline (it has all four time cards)
//   V02 slot (storyboard stills)                                 V02 Timeline
//
// How each one is joined (everything below is undone when this component is switched off: then the team's own flow plays):
// - V01: S1OpeningController.video01Clip is taken away for the run, so the team plays its timed placeholder slot. When
//   that slot starts (VideoStarted "V01") its panel is hidden, its length is set to ours, and our Timeline plays. At our
//   end the slot is closed at once, which runs the team's own "prepare the automatic desk" step. The team's falling crane
//   before the slot is not shown (craneOnTable is held back from TutorialCompleted to the slot's start): V01 has its own.
//   The slot's length is a field of the team's runtime definition object, read through reflection (the only such place).
// - Anim01: starts on the frame V01 ends. The team's three automatic letters run underneath, unseen; through the
//   team's own hook S1OpeningController.AutomaticLetterOverride the last letter waits so that the opening completes when
//   Anim01 ends. The 5:47 PM desk that follows is passed over one frame after it starts (Anim01 already shows it).
// - V02: PostOfficeS02Controller.video02 is swapped for a runtime definition as long as our Timeline, without the
//   storyboard and captions. When the slot starts its panel is hidden and our Timeline plays; at our end the slot is
//   closed at once, which runs the team's own step (door open, seat at the door view, the waiting desk) into the choice.
// - While ours plays, the team's screen canvases are not drawn (bars, time cards, prompts, the placeholder panel).
// - F9 (Editor and development builds) skips the one of ours that is playing. The team's DEV Skip button also works.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Video;

[DisallowMultipleComponent, DefaultExecutionOrder(1000)]
public sealed class InGameFlowBridge : MonoBehaviour
{
    [Serializable]
    public sealed class Sequence
    {
        public string id;
        public PlayableDirector director;
        [Tooltip("Everything of this sequence (off outside it)")] public GameObject root;
        [Tooltip("Its bars and subtitles, when they are not under the root")] public GameObject text;
        public Camera camera;
        [Tooltip("Optional Premiere music source routed to the chapter MUSIC bus.")] public AudioSource premiereMusic;
        [Tooltip("Review labels (shot names, stage directions): shown only with showReviewLabels")] public GameObject[] reviewOnly;
    }

    [Header("The team's flow (scene objects; only public members are used)")]
    public S1OpeningController opening;
    public PostOfficeChapterOneController chapter;
    public PostOfficeS02Controller evening;
    [SerializeField] PostOfficeAmbientWorkers seatedWorkers;
    [Tooltip("The desk clock's hands: kept as V02 leaves them (5:48) for the choice scene")] public Transform[] clockHands = new Transform[0];

    [Header("Ours")]
    public Sequence v01 = new Sequence { id = "V01" };
    public Sequence anim01 = new Sequence { id = "Anim01" };
    public Sequence v02 = new Sequence { id = "V02" };
    public bool replaceV01 = true, replaceTimePassage = true, replaceV02 = true;
    public bool showReviewLabels;
    [Tooltip("Screen canvases of the team's that stay visible while ours plays (object names)")]
    public string[] keepCanvases = new string[0];
    [Tooltip("Things on the desk that our sequences bring themselves (the desk's coffee cup, the team's paper crane): not drawn while one of ours plays")]
    public GameObject[] deskProps = new GameObject[0];
    [Tooltip("The team's audio sources that stay silent while one of ours plays: our Timelines carry the room tone, the stamp, the steps and the clock themselves (Ch1Sound)")]
    public string[] teamAudioOff = { "AMBIENT Office Room", "AMBIENT Distant Footsteps", "SFX Desk Interactions", "SFX Clock Hands" };
    public bool developmentSkipKey = true;
    public bool logEvents = true;

    public string Playing { get { return playing != null ? playing.id : null; } }
    public double PlayingTime { get { return playing != null ? playing.director.time : -1.0; } }
    public event Action<string> Started, Ended;

    const float SeatedWorkersLeaveMinute = 17 * 60 + 47;
    const float Slack = 1f;            // the team's slot is this much longer than ours, so ours always ends it
    const float TeamTail = 2f;         // S1OpeningController.AutomaticSorting: the time card's fade after the last letter
    const float TeamLetters = 8.6f;    // ... and its waits up to the last letter (3 x 1.7 s + 2 x 1.65 s, rounded up)

    static readonly FieldInfo DefinitionField =
        typeof(SharedSequencePresenter).GetField("definition", BindingFlags.Instance | BindingFlags.NonPublic);

    Sequence playing;
    bool covering;
    SharedAudioRouter premiereMusicRouter;
    bool premiereMusicWasMuted;
    SharedAudioManager premiereMusicManager;
    bool managerMusicWasMuted;
    float cameraDepth; bool cameraWasOn;
    readonly List<Canvas> hiddenCanvases = new List<Canvas>();
    readonly List<KeyValuePair<AudioSource, bool>> mutedAudio = new List<KeyValuePair<AudioSource, bool>>();
    readonly List<KeyValuePair<GameObject, bool>> reviewWas = new List<KeyValuePair<GameObject, bool>>();
    readonly Dictionary<Renderer, bool> seatedRendererStates = new Dictionary<Renderer, bool>();
    Anim01Look passageLook;

    SharedSequencePresenter slotPresenter;          // the team's V01 slot while ours plays
    SharedSequenceDefinition slotDefinition;
    GameObject heldCrane;
    VideoClip heldClip; bool clipHeld;

    SharedSequenceDefinition teamV02, ourV02;
    PostOfficeCaptionTimeline teamCaptions, ourCaptions;
    PostOfficeStoryboardTimeline teamStoryboard;
    bool v02Swapped;

    Func<S1OpeningController, int, int, Transform, IEnumerator> heldOverride; bool lettersTaken;
    bool lastLetter; float passageStarted;
    Coroutine eveningPass;
    bool subscribed;

    static bool Ready(Sequence s) { return s != null && s.director != null && s.director.playableAsset != null && s.root != null; }

    void OnEnable()
    {
        if (opening == null || chapter == null || evening == null)
        {
            Debug.LogError("[InGameFlow] needs the team's opening, chapter and evening controllers. The team's own flow plays.", this);
            return;
        }
        opening.TutorialCompleted += OnTutorialCompleted;
        opening.VideoStarted += OnVideoStarted;
        opening.VideoCompleted += OnVideoCompleted;
        opening.OpeningCompleted += OnOpeningCompleted;
        chapter.PhaseEntered += OnPhaseEntered;
        chapter.ChapterCancelled += OnChapterCancelled;
        if (evening.presenter != null)
        {
            evening.presenter.Started += OnPresenterStarted;
            evening.presenter.Completed += OnPresenterEnded;
            evening.presenter.Cancelled += OnPresenterEnded;
        }
        subscribed = true;
        if (replaceV01 && Ready(v01)) { heldClip = opening.video01Clip; opening.video01Clip = null; clipHeld = true; }
        if (replaceV02 && Ready(v02)) SwapV02(true);
    }

    void OnDisable()
    {
        if (!subscribed) return;
        subscribed = false;
        opening.TutorialCompleted -= OnTutorialCompleted;
        opening.VideoStarted -= OnVideoStarted;
        opening.VideoCompleted -= OnVideoCompleted;
        opening.OpeningCompleted -= OnOpeningCompleted;
        chapter.PhaseEntered -= OnPhaseEntered;
        chapter.ChapterCancelled -= OnChapterCancelled;
        if (evening.presenter != null)
        {
            evening.presenter.Started -= OnPresenterStarted;
            evening.presenter.Completed -= OnPresenterEnded;
            evening.presenter.Cancelled -= OnPresenterEnded;
        }
        StopAll();
        if (clipHeld) { opening.video01Clip = heldClip; heldClip = null; clipHeld = false; }
        SwapV02(false);
    }

    // ------------------------------------------------------------------ V01
    void OnTutorialCompleted()
    {
        if (!replaceV01 || !Ready(v01) || opening.craneOnTable == null) return;
        // the team's crane fall (and its landing sound) before the V01 slot: V01 has its own landing
        heldCrane = opening.craneOnTable; opening.craneOnTable = null;
    }

    void RestoreCrane()
    {
        if (heldCrane == null) return;
        if (opening.craneOnTable == null) opening.craneOnTable = heldCrane;
        heldCrane = null;
    }

    void OnVideoStarted(string id)
    {
        if (id != "V01") return;
        RestoreCrane();
        if (!replaceV01 || !Ready(v01)) return;
        var presenter = opening.GetComponent<SharedSequencePresenter>();
        var definition = presenter != null && DefinitionField != null ? DefinitionField.GetValue(presenter) as SharedSequenceDefinition : null;
        if (definition == null)
        {
            Debug.LogError("[InGameFlow] the team's V01 slot could not be read (SharedSequencePresenter.definition). The team's placeholder plays.", this);
            return;
        }
        definition.duration = (float)v01.director.duration + Slack;
        definition.fadeOutSeconds = 0f;
        if (presenter.panel != null) presenter.panel.SetActive(false);
        slotPresenter = presenter; slotDefinition = definition;
        Begin(v01);
    }

    // Our V01 reached its end: close the team's slot on this frame and cut to what follows.
    void EndV01()
    {
        var presenter = slotPresenter; var definition = slotDefinition;
        slotPresenter = null; slotDefinition = null;
        Stop(v01);
        if (presenter != null && definition != null && presenter.IsPlaying)
        {
            // the slot's reveal step sets the automatic desk (crane home, cup, letters); it completes on the next frame
            definition.fadeOutSeconds = 0f;
            definition.duration = Mathf.Max(.01f, presenter.Elapsed);
            presenter.AdvanceClock(0f);
        }
        if (replaceTimePassage && Ready(anim01)) BeginPassage(); else Uncover();
    }

    void OnVideoCompleted(string id)
    {
        if (id != "V01") return;
        RestoreCrane();
        if (playing == v01) { slotPresenter = null; slotDefinition = null; Stop(v01); }   // the slot was skipped under us
        if (replaceTimePassage && Ready(anim01)) { BeginPassage(); TakeLetters(); }
        else Uncover();
    }

    // ------------------------------------------------------------------ Anim01
    void BeginPassage()
    {
        if (playing == anim01) return;
        lastLetter = false; passageStarted = Time.time;
        if (seatedWorkers != null) passageLook = anim01.root.GetComponentInChildren<Anim01Look>(true);
        Begin(anim01);
    }

    void TakeLetters()
    {
        if (lettersTaken) return;
        heldOverride = S1OpeningController.AutomaticLetterOverride;
        S1OpeningController.AutomaticLetterOverride = PassageLetter;
        lettersTaken = true;
    }

    void ReleaseLetters()
    {
        if (!lettersTaken) return;
        if (S1OpeningController.AutomaticLetterOverride == (Func<S1OpeningController, int, int, Transform, IEnumerator>)PassageLetter)
            S1OpeningController.AutomaticLetterOverride = heldOverride;
        heldOverride = null; lettersTaken = false;
    }

    // The team asks this for each automatic letter. Unseen under Anim01, a letter is only a wait; the team's code still
    // stamps the texture, completes the letter and moves its clock.
    IEnumerator PassageLetter(S1OpeningController owner, int index, int count, Transform letter)
    {
        if (playing != anim01) return heldOverride != null ? heldOverride(owner, index, count, letter) : null;
        return WaitLetter(index, count);
    }

    IEnumerator WaitLetter(int index, int count)
    {
        if (index < count - 1) { yield return null; yield break; }
        lastLetter = true;
        while (playing == anim01 && anim01.director.time < anim01.director.duration - TeamTail) yield return null;
        lastLetter = false;
    }

    void OnOpeningCompleted() { ReleaseLetters(); }

    void OnPhaseEntered(PostOfficeChapterOneController.PhaseTicket ticket)
    {
        if (ticket.Phase != PostOfficeChapterPhase.S02Evening && ticket.Phase != PostOfficeChapterPhase.V02 &&
            ticket.Phase != PostOfficeChapterPhase.Choice)
            RestoreSeatedWorkers();
        if (ticket.Phase != PostOfficeChapterPhase.S02Evening || playing != anim01) return;
        if (eveningPass != null) StopCoroutine(eveningPass);
        eveningPass = StartCoroutine(PassEvening(ticket));
    }

    // One frame later, so every listener of the team's has seen the evening phase before it is completed.
    IEnumerator PassEvening(PostOfficeChapterOneController.PhaseTicket ticket)
    {
        yield return null;
        while (Time.timeScale <= 0f && playing == anim01 && chapter.IsCurrent(ticket)) yield return null;
        eveningPass = null;
        if (playing == anim01 && chapter.IsCurrent(ticket)) chapter.TryCompletePhase(ticket);
    }

    // ------------------------------------------------------------------ V02
    void SwapV02(bool on)
    {
        if (on == v02Swapped) return;
        if (on)
        {
            teamV02 = evening.video02; teamCaptions = evening.video02Captions; teamStoryboard = evening.video02Storyboard;
            ourV02 = ScriptableObject.CreateInstance<SharedSequenceDefinition>();
            ourV02.name = "V02 (in-game animation)";
            ourV02.sequenceId = teamV02 != null ? teamV02.sequenceId : "V02";
            ourV02.titleText = ""; ourV02.fadeOutSeconds = 0f;
            ourV02.duration = (float)v02.director.duration + Slack;
            ourCaptions = ScriptableObject.CreateInstance<PostOfficeCaptionTimeline>();
            ourCaptions.name = "V02 (no captions)"; ourCaptions.sequenceId = ourV02.sequenceId;
            evening.video02 = ourV02; evening.video02Captions = ourCaptions; evening.video02Storyboard = null;
        }
        else
        {
            if (evening != null) { evening.video02 = teamV02; evening.video02Captions = teamCaptions; evening.video02Storyboard = teamStoryboard; }
            if (ourV02 != null) Destroy(ourV02);
            if (ourCaptions != null) Destroy(ourCaptions);
            ourV02 = null; ourCaptions = null; teamV02 = null; teamCaptions = null; teamStoryboard = null;
        }
        v02Swapped = on;
    }

    bool IsV02(string id) { return evening.video02 != null && id == evening.video02.sequenceId; }

    void OnPresenterStarted(string id)
    {
        if (!IsV02(id)) return;
        if (playing != null && playing != v02)
        {
            SampleSeatedWorkers();
            Stop(playing); // Anim01 held its last frame until here
        }
        if (v02Swapped && Ready(v02))
        {
            ourV02.duration = (float)v02.director.duration + Slack;
            if (evening.presenter.panel != null) evening.presenter.panel.SetActive(false);
            Begin(v02);
        }
        else Uncover();
    }

    // Our V02 reached its end: close the team's slot on this frame (door open, seat at the door view, the choice).
    void EndV02()
    {
        var presenter = evening.presenter;
        FinishV02();
        if (presenter != null && presenter.IsPlaying && ourV02 != null)
        {
            ourV02.duration = Mathf.Max(.01f, presenter.Elapsed);
            presenter.AdvanceClock(0f);
            ourV02.duration = (float)v02.director.duration + Slack;
        }
    }

    // V02's root goes off and puts the room back as the scene file has it (day light, door shut, clock). The team's
    // choice scene expects its evening state: the 5:47 light preset, the clock as V02 left it, and the door open.
    void FinishV02()
    {
        if (playing != v02) return;
        var rotations = new Quaternion[clockHands.Length];
        for (int i = 0; i < clockHands.Length; i++) if (clockHands[i] != null) rotations[i] = clockHands[i].localRotation;
        Stop(v02); Uncover();
        evening.ApplyEveningLighting();
        for (int i = 0; i < clockHands.Length; i++) if (clockHands[i] != null) clockHands[i].localRotation = rotations[i];
        if (chapter.Phase == PostOfficeChapterPhase.Choice && evening.door != null) evening.door.Open();
    }

    void OnPresenterEnded(string id) { if (playing == v02 && IsV02(id)) FinishV02(); }   // skipped or cancelled under us

    // ------------------------------------------------------------------ shared
    void OnChapterCancelled(int generation) { StopAll(); }

    void StopAll()
    {
        if (eveningPass != null) { StopCoroutine(eveningPass); eveningPass = null; }
        slotPresenter = null; slotDefinition = null;
        if (playing != null) Stop(playing);
        RestoreSeatedWorkers();
        RestoreCrane(); ReleaseLetters(); Uncover();
    }

    void Begin(Sequence s)
    {
        if (playing != null) Stop(playing);
        playing = s; Cover(); DrawDeskProps(false);
        var team = Camera.main;
        // our cameras are saved switched off (the builds leave them so): on only while the sequence plays
        if (s.camera != null) { cameraDepth = s.camera.depth; cameraWasOn = s.camera.enabled; s.camera.depth = (team != null ? team.depth : 0f) + 1f; s.camera.enabled = true; }
        reviewWas.Clear();
        if (s.reviewOnly != null)
            foreach (var g in s.reviewOnly)
                if (g != null) { reviewWas.Add(new KeyValuePair<GameObject, bool>(g, g.activeSelf)); g.SetActive(showReviewLabels); }
        if (s.text != null) s.text.SetActive(true);
        s.root.SetActive(true);
        s.director.extrapolationMode = DirectorWrapMode.Hold;
        EnablePremiereMusic(s);
        s.director.time = 0; s.director.Play(); s.director.Evaluate();
        if (logEvents) Debug.Log("[InGameFlow] play " + s.id + " (" + s.director.duration.ToString("F2") + " s)");
        if (Started != null) Started(s.id);
    }

    void Stop(Sequence s)
    {
        if (s == null) return;
        if (s.director != null) s.director.Stop();
        if (s.root != null) s.root.SetActive(false);
        if (s.text != null) s.text.SetActive(false);
        if (playing == s)
        {
            if (s.camera != null) { s.camera.depth = cameraDepth; s.camera.enabled = cameraWasOn; }
            foreach (var w in reviewWas) if (w.Key != null) w.Key.SetActive(w.Value);
            reviewWas.Clear();
            RestorePremiereMusic();
            DrawDeskProps(true);
            if (s == anim01) passageLook = null;
            playing = null;
            if (logEvents) Debug.Log("[InGameFlow] end " + s.id);
            if (Ended != null) Ended(s.id);
        }
    }

    // The team's flow switches these on and off itself (SetActive); ours only keeps them from being drawn, so their
    // state is the team's when the sequence ends.
    void DrawDeskProps(bool on)
    {
        if (deskProps == null) return;
        foreach (var go in deskProps)
            if (go != null) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !on;
    }

    void SampleSeatedWorkers()
    {
        if (playing != anim01 || passageLook == null || seatedWorkers == null || seatedRendererStates.Count != 0 ||
            passageLook.clockMinutes < SeatedWorkersLeaveMinute) return;

        foreach (var worker in seatedWorkers.workers)
        {
            if (worker == null || worker.character == null) continue;
            foreach (var renderer in worker.character.GetComponentsInChildren<Renderer>(true))
            {
                if (seatedRendererStates.ContainsKey(renderer)) continue;
                seatedRendererStates.Add(renderer, renderer.forceRenderingOff);
                renderer.forceRenderingOff = true;
            }
        }
    }

    void RestoreSeatedWorkers()
    {
        foreach (var saved in seatedRendererStates)
            if (saved.Key != null) saved.Key.forceRenderingOff = saved.Value;
        seatedRendererStates.Clear();
    }

    /// <summary>Skips the one of ours that is playing (development).</summary>
    public void Skip()
    {
        if (Time.timeScale <= 0f) return;
        if (playing == v01) EndV01();
        else if (playing == v02) EndV02();
        else if (playing == anim01)
        {
            // the team's letters underneath keep their own waits: jump to where the rest of Anim01 is as long as they need
            double left = TeamTail + (lastLetter ? 0f : Mathf.Max(0f, TeamLetters - (Time.time - passageStarted)));
            var d = anim01.director;
            if (d.duration - d.time > left)
            {
                d.time = d.duration - left;
                d.Evaluate();
                SampleSeatedWorkers();
            }
        }
    }

    void Update()
    {
        if (playing == null || Time.timeScale <= 0f) return;
        if (developmentSkipKey && SkipPressed()) { Skip(); if (playing == null) return; }
        var d = playing.director;
        // the director is gone (seen 11-16 in PostOffice_gameOnly after the team's chapter was cancelled: an exception every frame)
        if (d == null) { RestorePremiereMusic(); playing = null; return; }
        if (d.time < d.duration - 0.0005 && d.state == PlayState.Playing) return;
        if (playing == v01) EndV01();
        else if (playing == v02) EndV02();
        // Anim01 holds its last frame until the team's flow starts the V02 slot (a frame or two)
    }

    static bool SkipPressed()
    {
#if ENABLE_INPUT_SYSTEM && (UNITY_EDITOR || DEVELOPMENT_BUILD)
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        return keyboard != null && keyboard.f9Key.wasPressedThisFrame;
#else
        return false;
#endif
    }

    // ------------------------------------------------------------------ the team's screen canvases
    void Cover() { covering = true; HideCanvases(); MuteTeamAudio(); }

    void Uncover()
    {
        covering = false;
        ShowCanvases(); UnmuteTeamAudio(); RestorePremiereMusic();
    }

    void EnablePremiereMusic(Sequence sequence)
    {
        if ((sequence != v01 && sequence != anim01) || sequence.premiereMusic == null || opening.audioFeedback == null)
            return;
        var router = opening.audioFeedback.router;
        if (router == null || !router.IsConfigured ||
            sequence.premiereMusic.outputAudioMixerGroup != router.Group(SharedAudioBus.MUSIC))
            return;

        premiereMusicRouter = router;
        premiereMusicWasMuted = router.IsMuted(SharedAudioBus.MUSIC);
        // The shared manager reapplies its bus levels each frame, even while PostOffice owns its sources.
        var manager = FindFirstObjectByType<SharedAudioManager>();
        if (manager != null && manager.profile != null && manager.profile.mixer == router.mixer)
        {
            premiereMusicManager = manager;
            managerMusicWasMuted = manager.IsMuted("MUSIC");
            if (managerMusicWasMuted) manager.SetMuted("MUSIC", false);
        }
        if (premiereMusicWasMuted) router.SetMuted(SharedAudioBus.MUSIC, false);
    }

    void RestorePremiereMusic()
    {
        var manager = premiereMusicManager;
        premiereMusicManager = null;
        if (manager != null && manager.IsMuted("MUSIC") != managerMusicWasMuted)
            manager.SetMuted("MUSIC", managerMusicWasMuted);
        var router = premiereMusicRouter;
        premiereMusicRouter = null;
        if (router != null && router.IsMuted(SharedAudioBus.MUSIC) != premiereMusicWasMuted)
            router.SetMuted(SharedAudioBus.MUSIC, premiereMusicWasMuted);
    }

    // The team's sources keep their own state (playing, paused, volume): only mute is set, and put back as it was.
    void MuteTeamAudio()
    {
        if (mutedAudio.Count > 0 || teamAudioOff == null || teamAudioOff.Length == 0) return;
        foreach (var a in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (Array.IndexOf(teamAudioOff, a.name) < 0 || IsOurs(a.transform)) continue;
            mutedAudio.Add(new KeyValuePair<AudioSource, bool>(a, a.mute)); a.mute = true;
        }
    }

    void UnmuteTeamAudio()
    {
        foreach (var m in mutedAudio) if (m.Key != null) m.Key.mute = m.Value;
        mutedAudio.Clear();
    }

    void ShowCanvases()
    {
        foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
        hiddenCanvases.Clear();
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

    bool IsOurs(Transform t)
    {
        if (t.IsChildOf(transform)) return true;
        foreach (var s in new[] { v01, anim01, v02 })
        {
            if (s == null) continue;
            if (s.root != null && t.IsChildOf(s.root.transform)) return true;
            if (s.text != null && t.IsChildOf(s.text.transform)) return true;
        }
        return false;
    }

    void LateUpdate()
    {
        // Sample after Timeline evaluation so the workers leave on the same frame as the clock reaches 5:47.
        SampleSeatedWorkers();
        if (!covering) return;
        // the team's pause menu is one of those canvases: while the game is paused they are drawn again
        if (Time.timeScale <= 0f) ShowCanvases(); else HideCanvases();
    }
}
