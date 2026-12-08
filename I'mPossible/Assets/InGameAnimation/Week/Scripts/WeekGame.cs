// SCENE 4 "Review Week": the Monday to Friday week as gameplay (ImPossible-Characters/docs/27_week_gameplay.md).
//
// The team's flow keeps running and no team file is changed. When the chapter enters S04Week this component switches the
// team's automatic week off (PostOfficeWeekController.enabled = false, which runs the team's own clean-up) and plays ours
// on the same desk with the same controls as the opening sorting:
//   left click the top letter = pick it up, drag = turn it, click outside or Esc = put it down,
//   click a stamp = imprint.
// Looking around is not the opening's right mouse button (user 2026-11-16): the left button, held and dragged more
// than 20 pixels, turns the head (let go sooner and it is a click), and W/A/S/D stands up to walk the room with the
// team's own standing player (WeekGame.Look.cs).
// Rules (docs/27 section 3):
//   1. The stamp is the clock. A day ends only when its letter is stamped.
//   2. The week card (the planner, on the screen only): a happy face for a right stamp, a sad face for a wrong one, so
//      the end of the week shows how many were right (user 2026-11-16). The pile and the desk counter still go down and
//      up with it, but only as things in the room. A wrong stamp stays, gets VOID, goes to the Undeliverable box, is
//      logged on the memo, and Emilia leaves a note: five notes, each a little more worried.
//      Every post-it that has been read (hers on the desk, and those five) goes to one loose pile at the front left
//      corner of the desk, where each can be clicked again.
//   3. One new thing a day: Mon an envelope to open, Tue Emilia's basket, Wed a napkin map on the pile,
//      Thu a day that is one click long, Fri the phone and the lamp. And one small thing on the desk that is only there
//      that day (Mon the coffee, Tue a bagel, Wed a book, Thu an apple, Fri noodles), so the days are seen to pass.
//   4. The things on the desk can be looked at (user 2026-11-16): a click holds the clock, the pen, the counter or
//      the day's thing up to the eyes, with a line about it under it. So is the paper crane, on the desk and in
//      Emilia's basket; from Tuesday on it is put down in the basket. Things that already do something (cup, lamp,
//      phone) play their own events. Friday's call opens the shared-style phone reader.
// Everything changed on team objects at run time (light, phone, hidden props, look ownership) is put back in Restore().
// This file: fields, day content, the week's flow. WeekGame.Desk.cs: input, letter, stamps, desk things.
// WeekGame.Look.cs: looking around from the seat, standing up to walk.
// WeekGame.Show.cs: screen text, the week card, sound, light, textures, records. StampHandMotion.cs: how a stamp moves.
using System;
using System.Collections;
using System.Collections.Generic;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(900)]
public sealed partial class WeekGame : MonoBehaviour
{
    // Walking: on his feet in the room (the team's standing player has the camera and the pointer).
    public enum Mode { Off, Cut, Desk, Lifting, Inspect, Flipping, Returning, Sheet, PropView, Stamping, Resolving, Busy, End, Walking }

    [Serializable]
    public sealed class OverheardLine
    {
        public int day;
        [Tooltip("0 = coworker A, 1 = coworker B")] public int speaker;
        public string text;
        public AudioClip clip;
        [Tooltip("Seconds after the day starts (first line) or after the line before")] public float delay = 0.4f;
    }

    private sealed class Day
    {
        public string caption;
        public MailCategory answer;
        public int startMinutes;
        public bool rain, dark, needsInspection = true, hasSheet, quickCut;
        public int fixedReduction;
    }

    // docs/27 section 3.2 and 3.3. Clock times are only what the desk clock shows.
    private static readonly Day[] Days =
    {
        new Day { caption = "Monday", answer = MailCategory.Deliver, startMinutes = 9 * 60 + 2, hasSheet = true },
        new Day { caption = "Tuesday", answer = MailCategory.Hold, startMinutes = 9 * 60 + 14 },
        new Day { caption = "Wednesday", answer = MailCategory.Return, startMinutes = 10 * 60 + 5, rain = true },
        new Day { caption = "Thursday", answer = MailCategory.Close, startMinutes = 15 * 60 + 10, needsInspection = false,
            quickCut = true, fixedReduction = 20 },
        new Day { caption = "Friday", answer = MailCategory.Close, startMinutes = 16 * 60 + 52, dark = true },
    };

    [Header("The team's scene (only public members are used)")]
    public PostOfficeChapterOneController chapter;
    public S1OpeningController opening;
    public PostOfficeWeekController teamWeek;
    [Tooltip("Connects Review Week to the final office's original coworker and door audio.")]
    public PostOfficeS04EventAudio originalEventAudio;
    public PostOfficeWeekEnvironment environment;
    public PostOfficeChapterOneAudio teamAudio;
    public S1TimePassage clock;
    public Camera viewCamera;
    [Tooltip("Deliver, Hold, Return, Close")] public Transform[] stamps = new Transform[4];
    [Tooltip("Deliver, Hold, Return, Close")] public Collider[] baskets = new Collider[4];
    public Transform teamPhone;
    public GameObject windowRain;
    public GameObject coffeeCup, paperCrane;
    [Tooltip("Team things that are not drawn while our week plays (put back afterwards)")]
    public GameObject[] hideDuringWeek = new GameObject[0];

    [Header("Ours (built by WeekGameSetup)")]
    public GameObject propsRoot;
    public Transform letter;
    public Transform pileRoot;
    public GameObject pileLayerTemplate;
    public TMP_Text counterText;
    public Transform memo, emiliaBasket, basketNote, basketDropPoint, napkin, lunchNote, cupNote, sheet;
    [Tooltip("Tuesday, only when Monday's coffee was left to go cold: \"Cold again, wasn't it.\" by the bagel")] public Transform coldNote;
    public Transform phoneSpot;
    [Tooltip("Where the team's coffee cup stands on Monday: to the side, so it hides no stamp")] public Transform cupSpot;
    [Tooltip("One thing a day that is only there that day: none (Monday is the coffee), bagel, book, apple, noodles")]
    public GameObject[] dayProps = new GameObject[5];
    [Tooltip("Emilia's encouragement notes, one per wrong stamp, in this order")] public Transform[] encourageNotes = new Transform[5];
    [Tooltip("The first place of the pile of post-its that have been read: the front left corner of the desk")] public Transform readPile;
    [Tooltip("From one read note to the next: x = along the desk's front edge (to the right on the screen), y = up, z = how far the second row lies in front of the first")]
    public Vector3 readPileStep = new Vector3(0.046f, 0.0012f, 0.05f);
    [Tooltip("Emilia's basket is a smaller copy of the epilogue's: the places of the things in it shrink with it")] public float basketContentScale = 1f;
    [Tooltip("Team things that lie where the basket goes: not drawn from Tuesday on, put back afterwards")]
    public GameObject[] hideWithBasket = new GameObject[0];
    [Tooltip("Read notes: how far each one is turned towards the seat, degrees about the up axis")] public float noteTurn;
    [Tooltip("Click boxes for the team's cup and crane: moved to where those really are when the week starts")]
    public Transform hitCup, hitCrane;
    // Measured on the cup's mesh (docs/checks/ingame/week_r5_1116.json): no face of the cup cuts the note, its top
    // edge is 3 mm off the wall. With the old 0.085 and 0.058 six faces of the cup came through it.
    [Tooltip("Emilia's note on the cup, from the cup's own position: y = how high its middle is, z = how far its middle is from the cup's axis, towards the seat")]
    public Vector3 cupNoteOffset = new Vector3(0f, 0.098f, 0.076f);
    [Tooltip("How upright the note on the cup stands, degrees: 90 = upright, less = its top leans back against the cup")]
    public float cupNoteTilt = 80f;
    [Tooltip("The side of the cup its lid's drinking hole is on, in the cup's own axes (WeekGameSetup reads it from the mesh)")]
    public Vector3 cupMouthLocal = Vector3.forward;
    [Tooltip("How far the cup is tipped for a sip, degrees")] public float sipTilt = 50f;
    public Light lampLight, readingLight;
    [Tooltip("The bulb in the team's lamp: a sphere of ours (Blender, tools/week/wk_lamp_bulb.py) that lights up")] public Renderer lampBulb;
    public Material lampBulbOff, lampBulbOn;
    [Tooltip("A small light at the bulb, so the inside of the shade is lit too")] public Light lampBulbLight;
    [Tooltip("Team things that can be held up and looked at: the red clock, the pen (moved only while they are looked at)")]
    public Transform clockThing, penThing;
    public Transform counterThing;

    [Header("A line about each thing on the desk (English; user 2026-11-16: about Emilia, or about who Bodhi is)")]
    [TextArea] public string clockLine = "A gift from Emilia. \"So you remember to go home.\"\nThe alarm has never been set.";
    [TextArea] public string penLine = "Taken from Emilia's desk. She keeps asking for it back.\nHe keeps saying later.";
    [TextArea] public string counterLine = "Letters left. The only number he checks.";
    [TextArea] public string cupLine = "Emilia's order, not his. Cold by ten, every time.";
    [TextArea] public string craneLine = "Emilia's paper crane. It has no place on the desk yet.";
    [TextArea] public string craneFiledLine = "Filed. Under everything that isn't a letter.";
    [TextArea] public string lampLine = "The last lamp on in the office, most evenings.";
    [TextArea] public string phoneLine = "His phone. If it rings, it is probably Emilia.";
    [Tooltip("Monday (not used: the cup), Tuesday bagel, Wednesday book, Thursday apple, Friday noodles")]
    public string[] dayPropLines =
    {
        "",
        "Breakfast, bought at seven. Still untouched.",
        "Lunch-break reading. The bookmark has been on page 12 for months.",
        "Emilia's rule: one thing a day that isn't coffee.",
        "Dinner. The lid says three minutes. It has been twenty.",
    };

    [Header("Pictures (docs/27 section 5.1; letters, memo, calendar and marks must be readable)")]
    [Tooltip("Mon, Tue, Wed, Thu, Fri")] public Texture2D[] letterTextures = new Texture2D[5];
    public Texture2D pileTexture;
    [Tooltip("Deliver, Hold, Return, Close")] public Texture2D[] markTextures = new Texture2D[4];
    public Texture2D voidMark, tickMark, crossMark;
    [Tooltip("Planner marks: a right stamp and a wrong stamp")] public Texture2D happyMark, sadMark;
    public Texture2D memoTexture, calendarTexture;
    // Placement numbers: Characters/prop/week/images/final/marks.json and layout.json (measured on the team's stamped letters).
    [Tooltip("Where each category mark is printed on the 2048 atlas (pixels from the top left): Deliver, Hold, Return, Close")]
    public Vector2[] markCentres = { new Vector2(1474f, 1776f), new Vector2(1480f, 1784f), new Vector2(1474f, 1755f), new Vector2(1507f, 1757f) };
    public Vector2[] markSizes = { new Vector2(737f, 368f), new Vector2(706f, 353f), new Vector2(765f, 382f), new Vector2(770f, 385f) };
    [Tooltip("VOID goes over the wrong mark")] public Vector2 voidCentre = new Vector2(1470f, 1750f);
    public Vector2 voidSize = new Vector2(800f, 400f);
    [Tooltip("Memo ticks: first tick centre, step and size, as fractions of the memo picture (from the top left)")]
    public Vector2 memoTickStart = new Vector2(0.194f, 0.781f), memoTickStep = new Vector2(0.153f, 0f);
    public float memoTickSize = 0.14f;
    [Tooltip("Planner: centre of the Monday box, step to the next day and mark size, as fractions of the picture")]
    public Vector2 calendarFirstBox = new Vector2(0.095f, 0.633f), calendarStep = new Vector2(0.1353f, 0f);
    public float calendarMarkSize = 0.112f;
    [Tooltip("Planner: the day column (left, top, width, height of Monday's box as fractions of the picture, from the top left)")]
    public Rect calendarDayBox = new Rect(0.0342f, 0.3238f, 0.1216f, 0.6183f);

    [Header("Sound (ours; the team's desk cues play through S1AudioFeedback)")]
    public AudioSource sfxSource;
    public AudioSource voiceSource, loopSource, buzzSource;
    public AudioClip sfxEnvelopeOpen, sfxPaperSlide, sfxStampVoid, sfxCounterRoll, sfxLetterRiffle, sfxPenCross, sfxPenTick,
        sfxNoteFall, sfxLampSwitch, sfxNapkin, sfxBasketMetal, sfxBasketDropLight, sfxCupSip, ambOfficeLeaving;
    [Tooltip("Single counter clicks, played in turn")] public AudioClip[] sfxCounterTicks = new AudioClip[0];
    public OverheardLine[] overheard = new OverheardLine[0];

    [Header("Rules (docs/27 section 3.4)")]
    public int quota = 120;
    public int fastReduction = 25, mediumReduction = 22, slowReduction = 19, penalty = 10;
    public float fastSeconds = 10f, mediumSeconds = 20f;
    public int lettersPerLayer = 5;
    public float layerStep = 0.008f;
    [Tooltip("Black between two days, seconds")] public float cutBlackSeconds = 0.12f;
    [SerializeField, Min(0f)] private float dayFadeToBlackSeconds;
    [SerializeField, Min(0f)] private float dayFadeFromBlackSeconds;
    public float captionSeconds = 1.5f;
    [Tooltip("Desk clock: minutes per second on the desk, and while a letter is in the hand")]
    public float clockMinutesPerSecond = 1.5f, clockMinutesPerSecondHolding = 9f;

    [Header("Development")]
    [Tooltip("After Friday: go straight on to Saturday evening and the team's V05, without the end card")] public bool continueToV05;
    [Tooltip("Extra seconds the words \"Saturday evening\" stay on black before the team's own timing goes on")] public float saturdayLabelHold = 1.2f;
    [Tooltip("Seconds the end card ignores a click or Enter, so the last stamp's click does not skip it")] public float endCardGuard = 0.8f;
    [Tooltip("1 to 5 = jump to that day (Editor and development builds)")] public bool devKeys = true;
    public bool logEvents = true;

    public Mode CurrentMode { get { return mode; } }
    public int Remaining { get { return remaining; } }
    public int DayIndex { get { return day; } }
    public int Errors { get { return errors; } }
    public bool Running { get { return running; } }
    /// <summary>For tests: how many post-its lie in the pile of read notes, and the line about a thing now on the screen.</summary>
    public int ReadNotes { get { return readNotes.Count; } }
    public string Description { get { return descriptionText != null ? descriptionText.text : string.Empty; } }

    private Mode mode = Mode.Off;
    private bool running, tookOver, leaving;
    private int originalPresentationDay = -1;
    private float originalPresentationStarted;
    private PostOfficeSaturdayTransition activeSaturday;

    public bool OriginalPresentationActive => isActiveAndEnabled && tookOver && running && !leaving &&
        originalPresentationDay >= 0 && chapter != null && chapter.IsCurrent(ticket);
    public bool AuthoredVoicePlaying => voiceSource != null && voiceSource.isPlaying;
    private float endShownAt;
    private int day, remaining, errors, jumpToDay = -1;
    private bool dayResolved;
    private float weekStartTime, dayStartTime, firstLiftTime;
    private bool inspected, letterGone;
    private PostOfficeChapterOneController.PhaseTicket ticket;
    private Coroutine weekRoutine;
    private readonly List<Coroutine> dayRoutines = new List<Coroutine>();
    private readonly List<DayRecord> records = new List<DayRecord>();
    private PlayerControlGate gate;

    // 0 = not stamped yet, 1 = right, -1 = wrong: what the week card shows
    private readonly int[] dayResults = new int[5];

    // desk things that carry over the week
    private bool sippedMonday, basketHere, craneInBasket, napkinInBasket, lunchNoteFallen, lampOn, voicemailHeard;

    private void OnEnable()
    {
        if (chapter == null) return;
        chapter.PhaseEntered += OnPhase;
        chapter.ChapterCancelled += OnCancelled;
    }

    private void OnDisable()
    {
        if (chapter != null) { chapter.PhaseEntered -= OnPhase; chapter.ChapterCancelled -= OnCancelled; }
        ClearSeatedProps();
        StopWeek();
    }

    private void Start()
    {
        if (propsRoot != null && !running) propsRoot.SetActive(false);
        if (chapter != null && chapter.IsActive && chapter.Phase == PostOfficeChapterPhase.S04Week) OnPhase(chapter.CurrentTicket);
    }

    private void OnPhase(PostOfficeChapterOneController.PhaseTicket next)
    {
        if (!isActiveAndEnabled || chapter == null || !chapter.IsCurrent(next)) return;
        if (next.Phase == PostOfficeChapterPhase.S04Week)
        {
            if (running) return;
            ClearSeatedProps();
            ticket = next;
            running = true;
            weekRoutine = StartCoroutine(RunWeek(true));
        }
        else if (running) StopWeek();
    }

    private void OnCancelled(int generation)
    {
        ClearSeatedProps();
        StopWeek();
    }

    private void StopWeek()
    {
        if (!running && !tookOver) return;
        if (weekRoutine != null) StopCoroutine(weekRoutine);
        weekRoutine = null;
        StopDayRoutines();
        StopAllCoroutines();
        if (originalEventAudio != null && (tookOver || leaving))
            opening?.audioFeedback?.SetOfficeActive(false);
        if (!tookOver)
        {
            ClearUi();
            ShowWeekCard(false);
        }
        running = leaving = false;
        mode = Mode.Off;
        if (activeSaturday != null) activeSaturday.Clear();
        activeSaturday = null;
        Restore();
    }

    private IEnumerator RunWeek(bool firstTime)
    {
        mode = Mode.Cut;
        EnsureUi();
        ShowWeekCard(true);
        SetCover(1f);
        if (firstTime)
        {
            // The team's own S04 handlers run on this same event; let them finish, then switch their week off.
            yield return null;
            yield return null;
            TakeOver();
        }
        remaining = quota;
        errors = 0;
        Array.Clear(dayResults, 0, dayResults.Length);
        afterView = Mode.Desk;
        sippedMonday = basketHere = craneInBasket = napkinInBasket = lunchNoteFallen = lampOn = voicemailHeard = false;
        records.Clear();
        if (originalEventAudio != null)
        {
            SharedGameSession.Ensure().State.TrySetBool("FLAG_S04_HEARD_VOICEMAIL", false);
            teamWeek?.coworkers?.ResetPresentation();
            teamWeek?.coworkers?.BeginWeek();
        }
        ResetDeskThings();
        weekStartTime = Time.time;
        int first = Mathf.Clamp(jumpToDay, 0, Days.Length - 1);
        if (jumpToDay < 0) first = 0;
        jumpToDay = -1;
        for (day = first; day < Days.Length; day++)
        {
            yield return PlayDay(day, day == first);
            if (jumpToDay >= 0) { day = jumpToDay - 1; jumpToDay = -1; }
        }
        yield return EndWeek();
    }

    private IEnumerator PlayDay(int index, bool firstOfRun)
    {
        var d = Days[index];
        mode = Mode.Cut;
        SetCover(1f);
        SetupDay(index);
        if (originalEventAudio != null)
        {
            originalPresentationDay = index;
            originalPresentationStarted = Time.time;
            SampleOriginalPresentation();
        }
        yield return new WaitForSeconds(firstOfRun ? 0.5f : cutBlackSeconds);
        float revealSeconds = firstOfRun ? 0.8f : dayFadeFromBlackSeconds;
        if (revealSeconds > 0f) yield return FadeCover(1f, 0f, revealSeconds);
        else SetCover(0f);
        dayStartTime = Time.time;
        firstLiftTime = -1f;
        dayResolved = false;
        ShowCaption(d.caption);
        dayRoutines.Add(StartCoroutine(OverheardRoutine(index)));
        if (index == 4) dayRoutines.Add(StartCoroutine(FridayPhone()));
        if (index == 4) dayRoutines.Add(StartCoroutine(FridayLeaving()));
        mode = Mode.Desk;
        // This scene starts at the week, so nobody has been taught the desk yet.
        if (index == 0 && firstOfRun) Hint("Click the top letter to pick it up. Click a stamp to file it.");
        Log("day " + index + " starts, letters left " + remaining + (gate == null ? ", no input gate" :
            ", gate look " + gate.Allows(ControlChannels.Look) + " interact " + gate.Allows(ControlChannels.Interact)) +
            ", pointer " + Cursor.lockState + (Cursor.visible ? " visible" : " hidden"));
        while (!dayResolved) yield return null;

        mode = Mode.Cut;
        if (index < Days.Length - 1 && jumpToDay < 0 && dayFadeToBlackSeconds > 0f)
            yield return FadeCover(0f, 1f, dayFadeToBlackSeconds);
        else
            SetCover(1f);

        StopDayRoutines();
        HideCaption();
        ClearHint();
    }

    private void SampleOriginalPresentation()
    {
        if (!OriginalPresentationActive || teamWeek == null || teamWeek.timeline == null || teamWeek.coworkers == null) return;
        var window = teamWeek.timeline.days[originalPresentationDay];
        float until = Mathf.Max(window.start, window.end - .001f);
        teamWeek.coworkers.ApplyTime(Mathf.Min(until, window.start + Mathf.Max(0f, Time.time - originalPresentationStarted)));
    }

    private void StopDayRoutines()
    {
        teamWeek?.phoneMessage?.CancelReviewMessage();
        originalPresentationDay = -1;
        foreach (var routine in dayRoutines) if (routine != null) StopCoroutine(routine);
        dayRoutines.Clear();
        StopDaySound();
        ClearSubtitles();
    }

    /// <summary>Under the black cover: everything the next day shows.</summary>
    private void SetupDay(int index)
    {
        var d = Days[index];
        ReturnStampsHome();
        CloseAnyView();
        ApplyLight(index);
        clockMinutes = d.startMinutes;
        inspected = false;
        letterGone = false;
        PrepareLetter(index);
        SetPile(remaining, true);
        PlaceLetterOnPile();
        SetCounter(remaining);
        DrawCalendar();
        SetToday(index);
        SetDeskThings(index);
        ResetLook();
    }

    private IEnumerator EndWeek()
    {
        mode = Mode.Cut;
        SetCover(1f);
        HideCaption();
        float total = Time.time - weekStartTime;
        Log("week ends: " + total.ToString("F1") + " s, letters left " + remaining + ", errors " + errors);
        if (originalEventAudio == null) WritePlayRecord(total);
        if (continueToV05)
        {
            yield return new WaitForSeconds(0.6f);
            yield return LeaveWeek();
            yield break;
        }
        yield return new WaitForSeconds(0.8f);
        ShowEndCard(total);
        endShownAt = Time.time;
        mode = Mode.End;
    }

    /// <summary>The end card is up. (Also for tests.)</summary>
    public bool AtEndCard { get { return running && mode == Mode.End; } }
    /// <summary>The week is over and Saturday evening is on its way to the team's V05. (For tests.)</summary>
    public bool Leaving { get { return leaving; } }

    /// <summary>A click or Enter on the end card: on to Saturday evening and the rest of the chapter.</summary>
    public void Continue()
    {
        if (!running || leaving || mode != Mode.End || Time.timeScale <= 0f) return;
        mode = Mode.Cut;
        HideEndCard();
        weekRoutine = StartCoroutine(LeaveWeek());
    }

    /// <summary>
    /// Out of the week the team's own way: their Saturday transition (black, "Saturday evening", the evening desk,
    /// the turn to the door) and then their V05. Only their public calls are used; their week controller, which
    /// normally drives that transition, was switched off for our week, so we drive it for these few seconds.
    /// </summary>
    private IEnumerator LeaveWeek()
    {
        leaving = true;
        mode = Mode.Cut;
        SetCover(1f);
        var saturday = teamWeek != null ? teamWeek.saturdayTransition : null;
        Restore(); // the desk back as the team left it; this also takes our black cover away, so the next lines are in the same frame
        bool began = saturday != null && chapter != null && chapter.IsCurrent(ticket) && saturday.Begin(ticket);
        if (began)
        {
            activeSaturday = saturday;
            saturday.Advance(saturday.fadeToBlackSeconds); // we come from black: their fade to black is already done
            float held = 0f;
            while (held < saturdayLabelHold && saturday.IsActive && chapter.IsCurrent(ticket))
            {
                held += Time.deltaTime;
                yield return null;
            }
            while (saturday.IsActive && chapter.IsCurrent(ticket) && !saturday.Advance(Time.deltaTime)) yield return null;
        }
        else Log("no Saturday transition in this scene: straight on to V05");
        running = leaving = false;
        mode = Mode.Off;
        weekRoutine = null;
        if (originalEventAudio != null) opening?.audioFeedback?.SetOfficeActive(false);
        activeSaturday = null; // The existing video controller now owns the Saturday cover.
        Log("week handed over to V05" + (began ? " after Saturday evening" : ""));
        if (chapter != null && chapter.IsCurrent(ticket)) chapter.TryCompletePhase(ticket);
    }

    /// <summary>R on the end card: the same week again, without leaving Play.</summary>
    private void Restart(int fromDay)
    {
        if (!running || leaving) return;
        if (weekRoutine != null) StopCoroutine(weekRoutine);
        StopDayRoutines();
        HideEndCard();
        jumpToDay = fromDay;
        weekRoutine = StartCoroutine(RunWeek(false));
    }

    private void TakeOver()
    {
        if (tookOver) return;
        tookOver = true;
        // The team's one input gate: we obey it like every other part of the chapter (pause menu, playtest exit...).
        gate = chapter != null && chapter.controlGate != null ? chapter.controlGate
            : teamWeek != null && teamWeek.controlGate != null ? teamWeek.controlGate
            : opening != null ? opening.GetComponent<PlayerControlGate>() : null;
        if (teamWeek != null && teamWeek.enabled) { teamWeekWasEnabled = true; teamWeek.enabled = false; }
        if (originalEventAudio != null) originalEventAudio.SetReviewWeek(this);
        if (opening != null) opening.SetDeskLookOwnership(false);
        hidden.Clear();
        foreach (var thing in hideDuringWeek) Hide(thing);
        if (opening != null && opening.letterPile != null)
            foreach (Transform child in opening.letterPile) Hide(child.gameObject);
        if (teamPhone != null)
        {
            phoneHomePosition = teamPhone.position;
            phoneHomeRotation = teamPhone.rotation;
            phoneWasActive = teamPhone.gameObject.activeSelf;
        }
        if (coffeeCup != null) { cupWasActive = coffeeCup.activeSelf; cupHome = coffeeCup.transform.position; cupHomeRotation = coffeeCup.transform.rotation; }
        if (paperCrane != null)
        {
            craneWasActive = paperCrane.activeSelf;
            craneHome = paperCrane.transform.position;
            craneHomeRotation = paperCrane.transform.rotation;
        }
        for (int i = 0; i < stamps.Length; i++)
            if (stamps[i] != null) { stampHomes[i] = stamps[i].position; stampHomeRotations[i] = stamps[i].rotation; }
        if (viewCamera != null)
        {
            seatPosition = chapter != null && chapter.seatPose != null ? chapter.seatPose.position : viewCamera.transform.position;
            seatRotation = opening != null ? opening.OpeningDeskRotation : viewCamera.transform.rotation;
        }
        BeginLight();
        RouteSound();
        if (opening != null && opening.audioFeedback != null)
        {
            var officeAudio = opening.audioFeedback;
            officeAudio.SetOfficeActive(true);
            if (originalEventAudio != null)
            {
                officeAudio.SetRoomVolumeMultiplier(1f);
                officeAudio.SetVideoPaused(false);
                officeAudio.SetFootstepsEnabled(false);
            }
        }
        if (propsRoot != null) propsRoot.SetActive(true);
        // The team's flow may have left the pointer hidden or the stamps unclickable for its own automatic week.
        // The pointer is asked for the team's way (a lease on the gate), so the gate does not take it back every frame.
        if (gate != null) cursorLease = gate.Acquire(ControlChannels.None, SharedCursorPolicy.Free);
        else
        {
            cursorLock = Cursor.lockState;
            cursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        stampColliders.Clear();
        foreach (var stamp in stamps)
        {
            if (stamp == null) continue;
            foreach (var collider in stamp.GetComponentsInChildren<Collider>(true))
            {
                stampColliders.Add(collider, collider.enabled);
                collider.enabled = true;
            }
        }
        Log("took over the week from the team's automatic one");
    }

    private void Restore()
    {
        if (!tookOver) return;
        tookOver = false;
        LeaveWalking(); // the team's standing player gives the camera back before it is put on the seat
        HideWalkLine();
        CloseAnyView(); // a team thing held up to the eyes goes back to its place
        StopDaySound();
        if (originalEventAudio != null)
        {
            originalEventAudio.ClearReviewWeek(this);
            teamWeek?.coworkers?.ResetPresentation();
        }
        ClearUi();
        ShowWeekCard(false);
        EndLight();
        ReturnStampsHome();
        if (propsRoot != null) propsRoot.SetActive(false);
        foreach (var pair in hidden) if (pair.Key != null) pair.Key.SetActive(pair.Value);
        hidden.Clear();
        if (teamPhone != null)
        {
            teamPhone.SetPositionAndRotation(phoneHomePosition, phoneHomeRotation);
            teamPhone.gameObject.SetActive(phoneWasActive);
        }
        if (coffeeCup != null) { coffeeCup.transform.SetPositionAndRotation(cupHome, cupHomeRotation); coffeeCup.SetActive(cupWasActive); }
        if (paperCrane != null)
        {
            paperCrane.transform.SetPositionAndRotation(craneHome, craneHomeRotation);
            paperCrane.SetActive(craneWasActive);
        }
        if (viewCamera != null) viewCamera.transform.SetPositionAndRotation(seatPosition, seatRotation);
        foreach (var pair in stampColliders) if (pair.Key != null) pair.Key.enabled = pair.Value;
        stampColliders.Clear();
        if (cursorLease != null) { cursorLease.Dispose(); cursorLease = null; }
        else if (gate == null) { Cursor.lockState = cursorLock; Cursor.visible = cursorVisible; }
        if (opening != null) opening.SetDeskLookOwnership(true, false);
        if (teamWeek != null && teamWeekWasEnabled) teamWeek.enabled = true;
        teamWeekWasEnabled = false;
        Log("gave the desk back to the team's flow");
    }

    private void Hide(GameObject thing)
    {
        if (thing == null || hidden.ContainsKey(thing)) return;
        hidden.Add(thing, thing.activeSelf);
        thing.SetActive(false);
    }

    private void Log(string message)
    {
        if (logEvents) Debug.Log("[WeekGame] " + message, this);
    }

    private readonly Dictionary<GameObject, bool> hidden = new Dictionary<GameObject, bool>();
    private readonly Dictionary<Collider, bool> stampColliders = new Dictionary<Collider, bool>();
    private PlayerControlGate.Lease cursorLease;
    private CursorLockMode cursorLock;
    private bool cursorVisible;
    private bool teamWeekWasEnabled, phoneWasActive, cupWasActive, craneWasActive;
    private Vector3 phoneHomePosition, cupHome, craneHome, seatPosition;
    private Quaternion phoneHomeRotation, cupHomeRotation, craneHomeRotation, seatRotation;
    private readonly Vector3[] stampHomes = new Vector3[4];
    private readonly Quaternion[] stampHomeRotations = new Quaternion[4];

    [Serializable]
    private sealed class DayRecord
    {
        public string day;
        public string stamped;
        public bool correct;
        public float seconds, readSeconds;
        public int change, lettersLeft;
    }
}
