// SCENE 4 "Review Week": input, the letter, the stamps and the desk things. See WeekGame.cs.
// The handling values (0.36 m, 420 px per flip, basket arc) are the team's, read from
// Assets/Scripts/PostOffice/S1/S1OpeningController.cs, so the week feels like the opening sorting.
// The stamp does not move the team's way (up, across, down): it moves as a hand would (StampHandMotion.cs, user 2026-11-16).
using System;
using System.Collections;
using System.Collections.Generic;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed partial class WeekGame
{
    private const float InspectionDistance = 0.36f;
    private const float DragPixelsPerFlip = 420f;
    private const float SnapDuration = 0.36f;
    private const float MaxTurnDegreesPerSecond = 240f;
    // Where the category mark is printed, seen from the letter's own axes (metres from its centre).
    private static readonly Vector3 MarkOffsetOnLetter = new Vector3(-0.082f, 0f, 0.051f);

    private float yaw, pitch;
    private Vector3 letterHomePosition;
    private Quaternion letterHomeRotation, dragStartRotation;
    private float inspectTurn, dragStartTurn, dragAngle, dragStartX, dragPixels;
    private bool inspectDragging, outsidePressed, outsideDragged, flipSoundPlayed, sheetRead;
    // A click beside the letter while it is still coming up or turning over: it is put down as soon as it can be.
    private bool putDownQueued;
    [Tooltip("A click beside the held letter puts it down. The press may wander this far and still be a click, not a drag: a share of the screen's height, and never less than 20 pixels (user 2026-11-16; it was 5 pixels)")]
    public float outsideClickSlop = 0.025f;
    private Vector2 outsidePressPosition;
    private Coroutine stampReturnRoutine, lunchNoteRoutine;
    private bool napkinOnPile;

    // a desk thing held up to the eyes
    private Transform viewed;
    private Vector3 viewHomePosition, viewHomeScale;
    private Quaternion viewHomeRotation;
    private Func<IEnumerator> viewClosed;
    // The mode a closed view goes back to: the desk, or the end of a day when Emilia's note was read during it.
    private Mode afterView = Mode.Desk;
    // A solid thing (not paper) sways a little while it is held up, about its own middle.
    private const float ViewFill = 0.78f; // how much of the screen's height a held-up thing takes, unless it says otherwise
    private bool viewSways;
    private Vector3 viewCentre, viewMiddle;
    private Quaternion viewRotation;
    private float viewSince;
    // Post-its that have been read, in the order they were read: that order is their place in the pile.
    private readonly List<Transform> readNotes = new List<Transform>();
    private readonly Dictionary<Transform, Transform> noteParents = new Dictionary<Transform, Transform>();

    private readonly Dictionary<Transform, Pose> homes = new Dictionary<Transform, Pose>();
    private readonly Dictionary<Transform, Vector3> homeScales = new Dictionary<Transform, Vector3>();
    private Vector3 sheetScale;

    private bool Holding { get { return mode == Mode.Lifting || mode == Mode.Inspect || mode == Mode.Flipping || mode == Mode.Sheet; } }

    private void Update()
    {
        if (!running)
        {
            UpdateSeatedPropView();
            return;
        }
        if (leaving) return;
        SampleOriginalPresentation();
        AdvanceClock();
        var mouse = Mouse.current;
        var keys = Keyboard.current;
        bool canLook = gate == null || (gate.Allows(ControlChannels.Look) && !gate.InputConsumed);
        // The left button at the desk is two things: let go where it was pressed, a click; dragged, a look around.
        Vector2 clickAt;
        bool clicked = DeskPointer(mouse, canLook, out clickAt);
        UpdateWalkLine();
        if (mode == Mode.PropView && viewSways && viewed != null)
            SwayViewedObject(viewed, viewCamera.transform.up, viewSince, viewCentre, viewMiddle, viewRotation);
        if (Time.timeScale <= 0f) return;
        if (gate != null && (!gate.Allows(ControlChannels.Interact) || gate.InputConsumed)) return;
        bool escape = keys != null && keys.escapeKey.wasPressedThisFrame;
        bool pressed = mouse != null && mouse.leftButton.wasPressedThisFrame;
        switch (mode)
        {
            case Mode.Desk:
                DevKeys(keys);
                if (mode == Mode.Desk && clicked) ClickDesk(clickAt);
                else if (mode == Mode.Desk && canWalk && WalkKeyDown(keys)) StartCoroutine(StandUp());
                break;
            case Mode.Lifting:
            case Mode.Flipping:
                if (pressed && !OverUi() && !PointerOverLetter(mouse.position.ReadValue())) putDownQueued = true;
                break;
            case Mode.Walking:
                UpdateWalking(mouse);
                break;
            case Mode.Inspect:
                UpdateInspect(mouse, escape);
                break;
            case Mode.Sheet:
                if (pressed || escape) StartCoroutine(CloseSheet());
                break;
            case Mode.PropView:
                if (pressed || escape) StartCoroutine(CloseView());
                break;
            case Mode.End:
                if (keys != null && keys.rKey.wasPressedThisFrame) Restart(0);
                else if (Time.time - endShownAt >= endCardGuard && ((pressed && !OverUi()) || (keys != null &&
                    (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame))))
                    Continue();
                break;
        }
    }

    private void LateUpdate()
    {
        if (running && !leaving) ApplyClockHands();
    }

    /// <summary>For tests: the same as the click that puts down whatever is held up to the eyes.</summary>
    public void Dismiss()
    {
        if (!running) return;
        if (mode == Mode.PropView) StartCoroutine(CloseView());
        else if (mode == Mode.Sheet) StartCoroutine(CloseSheet());
        else if (mode == Mode.Inspect) PutDown();
    }

    private static bool OverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void DevKeys(Keyboard keys)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!devKeys || keys == null) return;
        int target = keys.digit1Key.wasPressedThisFrame ? 0 : keys.digit2Key.wasPressedThisFrame ? 1 :
            keys.digit3Key.wasPressedThisFrame ? 2 : keys.digit4Key.wasPressedThisFrame ? 3 :
            keys.digit5Key.wasPressedThisFrame ? 4 : -1;
        if (target < 0) return;
        JumpToDay(target);
#endif
    }

    /// <summary>Development: leave the current day unscored and start the given one (0 = Monday).</summary>
    public void JumpToDay(int target)
    {
        if (!running || mode != Mode.Desk) return;
        Log("development jump to day " + target);
        jumpToDay = Mathf.Clamp(target, 0, Days.Length - 1);
        mode = Mode.Cut;
        SetCover(1f);
        dayResolved = true;
    }

    private void ResetLook()
    {
        yaw = pitch = 0f;
        lookTarget = lookFollow = Vector2.zero;
        deskPressed = deskDragged = lookDragging = false;
        if (viewCamera != null) viewCamera.transform.SetPositionAndRotation(seatPosition, seatRotation);
    }

    private void ApplyLook()
    {
        viewCamera.transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * seatRotation * Quaternion.AngleAxis(pitch, Vector3.right);
    }

    // ---------------------------------------------------------------- clicks on the desk

    private void ClickDesk(Vector2 pointer)
    {
        var ray = viewCamera.ScreenPointToRay(pointer);
        var hits = Physics.RaycastAll(ray, 20f);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        // Emilia's note on the cup hangs in front of the cup, but the cup's click box is a box and its corner comes
        // through the note: where the pointer is on both, the note is meant (user 2026-11-16: it was hard to click).
        bool noteOnCup = false;
        foreach (var hit in hits)
        {
            var target = hit.collider.GetComponentInParent<WeekGameTarget>();
            if (target != null && target.kind == WeekTargetKind.CupNote && target.gameObject.activeInHierarchy &&
                !readNotes.Contains(target.transform)) noteOnCup = true;
        }
        foreach (var hit in hits)
        {
            var ours = hit.collider.GetComponentInParent<WeekGameTarget>();
            if (ours != null && ours.gameObject.activeInHierarchy)
            {
                if (noteOnCup && ours.kind == WeekTargetKind.Cup) continue;
                if (Click(ours.kind, ours.index)) return;
                continue;
            }
            var theirs = hit.collider.GetComponentInParent<S1WorldTarget>();
            if (theirs != null && theirs.kind == S1TargetKind.Stamp && theirs.gameObject.activeInHierarchy)
            {
                ClickStamp(theirs.category);
                return;
            }
        }
    }

    /// <summary>Also the entry for tests: the same as a left click on that thing.</summary>
    public bool Click(WeekTargetKind kind, int index = 0)
    {
        if (!running || mode != Mode.Desk) return false;
        switch (kind)
        {
            case WeekTargetKind.Letter:
                if (letterGone) return false;
                if (napkinOnPile) return Click(WeekTargetKind.Napkin);
                StartCoroutine(Lift());
                return true;
            case WeekTargetKind.Napkin:
                if (napkin == null || !napkin.gameObject.activeInHierarchy) return false;
                PlaySfx(sfxNapkin, 0.4f);
                if (napkinOnPile) StartCoroutine(ViewProp(napkin, 1.5f, NapkinToBasket));
                else StartCoroutine(ViewProp(napkin, 1.5f, null));
                return true;
            case WeekTargetKind.Memo:
                return View(memo, 1.9f);
            case WeekTargetKind.LunchNote:
                return ViewNote(lunchNote, 2.4f);
            case WeekTargetKind.CupNote:
                return ViewNote(cupNote, 2.4f);
            case WeekTargetKind.ColdNote:
                return ViewNote(coldNote, 2.4f);
            case WeekTargetKind.BasketNote:
                return ViewNote(basketNote, 2.4f);
            case WeekTargetKind.Cup:
                if (coffeeCup == null || !coffeeCup.activeInHierarchy) return false;
                StartCoroutine(Sip());
                Describe(cupLine, 4.5f);
                return true;
            case WeekTargetKind.Crane:
                if (paperCrane == null || !paperCrane.activeInHierarchy) return false;
                // Held up to the eyes like the other desk things, wherever it is, also in Emilia's basket (user
                // 2026-11-16: in the basket a click only showed its line). From Tuesday on, the first time it is put
                // down it goes into the basket instead of back on the desk.
                if (basketHere && !craneInBasket)
                    return ViewThing(paperCrane.transform, craneLine, CraneViewTilt, CraneViewTurn, CraneViewFill, CraneToBasket);
                return ViewThing(paperCrane.transform, craneInBasket ? craneFiledLine : craneLine, CraneViewTilt, CraneViewTurn, CraneViewFill);
            case WeekTargetKind.EncourageNote:
                if (index < 0 || index >= encourageNotes.Length) return false;
                return ViewNote(encourageNotes[index], 2.2f);
            case WeekTargetKind.DayProp:
                if (day < 0 || day >= dayProps.Length || dayProps[day] == null || !dayProps[day].activeInHierarchy) return false;
                return ViewThing(dayProps[day].transform, day < dayPropLines.Length ? dayPropLines[day] : null, -18f, 0f, ViewFill);
            case WeekTargetKind.Clock:
                return ViewThing(clockThing, clockLine, -6f, 0f, ViewFill);
            case WeekTargetKind.Pen:
                return ViewThing(penThing, penLine, -62f, 0f, 1f); // thin: it may come closer than the round things
            case WeekTargetKind.Counter:
                return ViewThing(counterThing, counterLine, -4f, 0f, 0.5f); // a flat plate: at the usual size it hid the four boxes
            case WeekTargetKind.Phone:
                // The phone only lies on the desk on Friday; its click box is there all week.
                if (teamPhone == null || !teamPhone.gameObject.activeInHierarchy) return false;
                if (!AnswerPhone() && !voicemailStarted) Describe(phoneLine, 4.5f);
                return true;
            case WeekTargetKind.Lamp:
                ToggleLamp();
                Describe(lampLine, 4.5f);
                return true;
        }
        return false;
    }

    /// <summary>A post-it: held up to be read, then it goes to the pile of read notes instead of back where it was
    /// (user 2026-11-16).</summary>
    private bool ViewNote(Transform note, float scale)
    {
        if (note == null || !note.gameObject.activeInHierarchy) return false;
        TeamCue(S1AudioCue.LetterPickup);
        StartCoroutine(ViewProp(note, scale, () => NoteToPile(note)));
        return true;
    }

    /// <summary>A solid desk thing: held up to the eyes with a line about it under it, then put back (or, with
    /// onClosed, taken to where that says).</summary>
    private bool ViewThing(Transform thing, string line, float tilt, float turn, float fill, Func<IEnumerator> onClosed = null)
    {
        if (thing == null || !thing.gameObject.activeInHierarchy) return false;
        TeamCue(S1AudioCue.LetterPickup);
        StartCoroutine(ViewObject(thing, line, tilt, turn, fill, onClosed));
        return true;
    }

    private bool View(Transform thing, float scale)
    {
        if (thing == null || !thing.gameObject.activeInHierarchy) return false;
        TeamCue(S1AudioCue.LetterPickup);
        StartCoroutine(ViewProp(thing, scale, null));
        return true;
    }

    /// <summary>Also the entry for tests: the same as a left click on that stamp.</summary>
    public void ClickStamp(MailCategory category)
    {
        if (!running || mode != Mode.Desk || letterGone) return;
        var d = Days[day];
        if (napkinOnPile) { Hint("Something is on the pile."); return; }
        if (d.needsInspection && !inspected) { Hint("Pick up and inspect the top letter first."); return; }
        if (stamps[(int)category] == null) return;
        StartCoroutine(StampRoutine(category));
    }

    // ---------------------------------------------------------------- the letter in the hand

    private IEnumerator Lift()
    {
        mode = Mode.Lifting;
        ClearHint();
        ClearDescription();
        letterHomePosition = letter.position;
        letterHomeRotation = letter.rotation;
        putDownQueued = false;
        TeamCue(S1AudioCue.LetterPickup);
        var view = viewCamera.transform;
        var flapSide = Quaternion.LookRotation(-view.up, -view.forward);
        // Turned about the envelope's screen-vertical axis so the address side comes up the right way round.
        var addressSide = flapSide * Quaternion.AngleAxis(180f, Vector3.forward);
        yield return Move(letter, letterHomePosition, view.position + view.forward * InspectionDistance,
            letterHomeRotation, addressSide, 0.3f);
        inspectTurn = dragAngle = 0f;
        inspectDragging = outsidePressed = outsideDragged = false;
        if (!inspected)
        {
            inspected = true;
            firstLiftTime = Time.time;
        }
        mode = Mode.Inspect;
        if (Days[day].hasSheet && !sheetRead) Hint("Drag to turn the letter. On the flap side, click it to look inside.");
        else if (day == 0) Hint("Drag left or right to turn the letter, or click outside the letter to put it down.");
    }

    /// <summary>The letter in the hand. A click anywhere beside it puts it down (user 2026-11-16: it sometimes did and
    /// sometimes did not). What used to get in the way: the press counted as a drag after 5 pixels of movement, the
    /// release also had to be beside the letter, and clicks while the letter was still coming up or turning over
    /// were lost. Now the press alone decides, it may wander 20 pixels, and an early click is kept.</summary>
    private void UpdateInspect(Mouse mouse, bool escape)
    {
        if (putDownQueued && !inspectDragging) { PutDown(); return; }
        if (escape) { if (!inspectDragging) PutDown(); return; }
        if (mouse == null) return;
        var pointer = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame)
        {
            outsidePressed = outsideDragged = false;
            if (OverUi()) return;
            if (!PointerOverLetter(pointer))
            {
                outsidePressed = true;
                outsidePressPosition = pointer;
            }
            else
            {
                inspectDragging = true;
                dragStartTurn = inspectTurn;
                dragStartRotation = letter.rotation;
                dragAngle = 0f;
                dragStartX = pointer.x;
                dragPixels = 0f;
                flipSoundPlayed = false;
            }
        }
        bool released = mouse.leftButton.wasReleasedThisFrame ||
            (!mouse.leftButton.isPressed && !mouse.leftButton.wasPressedThisFrame);
        if (outsidePressed)
        {
            float slop = Mathf.Max(20f, outsideClickSlop * Screen.height);
            if ((pointer - outsidePressPosition).sqrMagnitude > slop * slop) outsideDragged = true;
            if (released)
            {
                bool close = !outsideDragged;
                outsidePressed = outsideDragged = false;
                if (close) PutDown();
            }
            return;
        }
        if (!inspectDragging) return;
        dragPixels = pointer.x - dragStartX;
        if (!released)
        {
            float target = Mathf.Clamp(dragPixels / DragPixelsPerFlip, -1f, 1f) * 180f;
            dragAngle = Mathf.MoveTowards(dragAngle, target, MaxTurnDegreesPerSecond * Time.deltaTime);
            ApplyInspectRotation();
            return;
        }
        inspectDragging = false;
        // A click without a drag on the flap side of Monday's envelope opens it.
        if (Mathf.Abs(dragPixels) < 6f && Mathf.Abs(dragAngle) < 4f && Days[day].hasSheet && inspectTurn > 0.5f && sheet != null)
        {
            dragAngle = 0f;
            ApplyInspectRotation();
            StartCoroutine(OpenSheet());
            return;
        }
        float snap = Mathf.Abs(dragPixels) >= DragPixelsPerFlip * 0.5f ? 180f * Mathf.Sign(dragPixels) : 0f;
        mode = Mode.Flipping;
        StartCoroutine(SnapLetter(snap));
    }

    private void ApplyInspectRotation()
    {
        if (!flipSoundPlayed && Mathf.Abs(dragAngle) >= 12f)
        {
            flipSoundPlayed = true;
            TeamCue(S1AudioCue.LetterFlip);
        }
        letter.rotation = dragStartRotation * Quaternion.AngleAxis(dragAngle, Vector3.forward);
    }

    private IEnumerator SnapLetter(float targetAngle)
    {
        float start = dragAngle, elapsed = 0f;
        while (elapsed < SnapDuration || dragAngle != targetAngle)
        {
            elapsed += Time.deltaTime;
            float eased = Mathf.Lerp(start, targetAngle, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / SnapDuration)));
            dragAngle = Mathf.MoveTowards(dragAngle, eased, MaxTurnDegreesPerSecond * Time.deltaTime);
            ApplyInspectRotation();
            yield return null;
        }
        dragAngle = targetAngle;
        ApplyInspectRotation();
        inspectTurn = Mathf.Abs(targetAngle) > 90f ? 1f - dragStartTurn : dragStartTurn;
        mode = Mode.Inspect;
        if (Days[day].hasSheet && !sheetRead && inspectTurn > 0.5f) Hint("Click the envelope to look inside.");
    }

    private bool PointerOverLetter(Vector2 pointer)
    {
        if (letter == null) return false;
        var ray = viewCamera.ScreenPointToRay(pointer);
        foreach (var renderer in letter.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled) continue;
            var local = new Ray(renderer.transform.InverseTransformPoint(ray.origin),
                renderer.transform.InverseTransformVector(ray.direction));
            if (renderer.localBounds.IntersectRay(local)) return true;
        }
        return false;
    }

    private void PutDown()
    {
        putDownQueued = false;
        if (mode != Mode.Inspect) return;
        mode = Mode.Returning;
        ClearHint();
        StartCoroutine(ReturnLetter());
    }

    private IEnumerator ReturnLetter()
    {
        yield return Move(letter, letter.position, letterHomePosition, letter.rotation, letterHomeRotation, 0.22f);
        TeamCue(S1AudioCue.LetterDrop);
        Physics.SyncTransforms();
        mode = Mode.Desk;
    }

    private IEnumerator OpenSheet()
    {
        mode = Mode.Busy;
        ClearHint();
        PlaySfx(sfxEnvelopeOpen, 0.45f);
        var view = viewCamera.transform;
        var facing = Quaternion.LookRotation(-view.up, -view.forward);
        var from = letter.position;
        var to = view.position + view.forward * (InspectionDistance - 0.03f);
        var letterFrom = letter.position;
        var letterTo = letterFrom - view.up * 0.17f;
        sheet.gameObject.SetActive(true);
        sheet.SetPositionAndRotation(from, facing);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.38f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            sheet.position = Vector3.Lerp(from, to, e);
            sheet.localScale = Vector3.Lerp(sheetScale * 0.5f, sheetScale, e);
            letter.position = Vector3.Lerp(letterFrom, letterTo, e);
            yield return null;
        }
        sheet.position = to;
        sheet.localScale = sheetScale;
        letter.position = letterTo;
        sheetRead = true;
        mode = Mode.Sheet;
        Hint("Click to put it back.");
    }

    private IEnumerator CloseSheet()
    {
        mode = Mode.Busy;
        ClearHint();
        PlaySfx(sfxPaperSlide, 0.4f);
        var view = viewCamera.transform;
        var from = sheet.position;
        var letterFrom = letter.position;
        var letterTo = view.position + view.forward * InspectionDistance;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.26f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            sheet.position = Vector3.Lerp(from, letterTo, e);
            sheet.localScale = Vector3.Lerp(sheetScale, sheetScale * 0.5f, e);
            letter.position = Vector3.Lerp(letterFrom, letterTo, e);
            yield return null;
        }
        letter.position = letterTo;
        sheet.gameObject.SetActive(false);
        mode = Mode.Inspect;
    }

    // ---------------------------------------------------------------- the stamp

    private IEnumerator StampRoutine(MailCategory category)
    {
        mode = Mode.Stamping;
        ClearHint();
        ClearDescription();
        int index = (int)category;
        var stamp = stamps[index];
        var home = stampHomes[index];
        var homeRotation = stampHomeRotations[index];
        if (day == 3 && category == MailCategory.Close && !lunchNoteFallen && !readNotes.Contains(lunchNote))
            lunchNoteRoutine = StartCoroutine(DropLunchNote());

        var paper = ActiveLetterRenderer();
        var stampRenderer = stamp.GetComponentInChildren<Renderer>();
        var paperPoint = (paper != null ? paper.bounds.center : letter.position) + letter.rotation * MarkOffsetOnLetter;
        float paperTop = paper != null ? paper.bounds.max.y : letter.position.y;
        var stampOffset = stamp.position - home;
        var stampCentre = stampRenderer != null ? stampRenderer.bounds.center - stampOffset : home;
        float stampBottom = stampRenderer != null ? stampRenderer.bounds.min.y - stampOffset.y : home.y - 0.075f;
        var contact = home + new Vector3(paperPoint.x - stampCentre.x, paperTop - stampBottom + 0.003f, paperPoint.z - stampCentre.z);
        // The hand that is not drawn comes from the seat, and holds the handle: the stamp turns about that point.
        var towardHand = seatPosition - home;
        towardHand.y = 0f;
        float stampHeight = stampRenderer != null ? stampRenderer.bounds.size.y : 0.1f;
        var grip = Quaternion.Inverse(homeRotation) * (new Vector3(stampCentre.x, stampBottom + stampHeight * 0.62f, stampCentre.z) - home);

        Vector3 position;
        Quaternion rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / StampHandMotion.ApproachSeconds)
        {
            StampHandMotion.Approach(t, home, homeRotation, contact, towardHand, out position, out rotation);
            stamp.SetPositionAndRotation(StampHandMotion.AboutGrip(position, rotation, home, homeRotation, grip), rotation);
            yield return null;
        }
        stamp.SetPositionAndRotation(contact, homeRotation);

        Imprint(category);
        TeamCue(S1AudioCue.StampImpact);
        float stampedAt = Time.time;
        stampReturnRoutine = StartCoroutine(ReturnStamp(stamp, contact, home, homeRotation, towardHand, grip));
        yield return Resolve(category, stampedAt);
    }

    private IEnumerator ReturnStamp(Transform stamp, Vector3 contact, Vector3 home, Quaternion homeRotation, Vector3 towardHand, Vector3 grip)
    {
        Vector3 position;
        Quaternion rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / StampHandMotion.PressSeconds)
        {
            StampHandMotion.Press(t, home, homeRotation, contact, out position, out rotation);
            stamp.SetPositionAndRotation(StampHandMotion.AboutGrip(position, rotation, home, homeRotation, grip), rotation);
            yield return null;
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / StampHandMotion.LeaveSeconds)
        {
            StampHandMotion.Leave(t, home, homeRotation, contact, towardHand, out position, out rotation);
            stamp.SetPositionAndRotation(StampHandMotion.AboutGrip(position, rotation, home, homeRotation, grip), rotation);
            yield return null;
        }
        stamp.SetPositionAndRotation(home, homeRotation);
        Physics.SyncTransforms();
        stampReturnRoutine = null;
    }

    private void ReturnStampsHome()
    {
        if (stampReturnRoutine != null) StopCoroutine(stampReturnRoutine);
        stampReturnRoutine = null;
        if (!tookOver) return;
        for (int i = 0; i < stamps.Length; i++)
            if (stamps[i] != null) stamps[i].SetPositionAndRotation(stampHomes[i], stampHomeRotations[i]);
        Physics.SyncTransforms();
    }

    /// <summary>What a stamp does to the day: the right one takes a chunk off the pile, the wrong one is logged. Then the cut.</summary>
    private IEnumerator Resolve(MailCategory category, float stampedAt)
    {
        mode = Mode.Resolving;
        var d = Days[day];
        bool correct = category == d.answer;
        float read = firstLiftTime >= 0f ? stampedAt - firstLiftTime : 0f;
        int change;
        if (!correct) change = penalty;
        else if (d.fixedReduction > 0) change = -d.fixedReduction;
        else change = -(read <= fastSeconds ? fastReduction : read <= mediumSeconds ? mediumReduction : slowReduction);
        int target = Mathf.Max(0, remaining + change);
        if (day >= 0 && day < dayResults.Length) dayResults[day] = correct ? 1 : -1;
        records.Add(new DayRecord
        {
            day = d.caption.TrimEnd('.'), stamped = category.ToString(), correct = correct,
            seconds = stampedAt - dayStartTime, readSeconds = read, change = change, lettersLeft = target
        });
        Log(d.caption + " " + category + (correct ? " right" : " WRONG (answer " + d.answer + ")") + ", read " +
            read.ToString("F1") + " s, day " + (stampedAt - dayStartTime).ToString("F1") + " s, " + remaining + " -> " + target);

        if (d.quickCut && correct)
        {
            yield return MarkPop(day, true);
            yield return new WaitForSeconds(0.12f);
        }
        else if (correct)
        {
            yield return new WaitForSeconds(0.28f);
            var face = StartCoroutine(MarkPop(day, true));
            var roll = StartCoroutine(RollCounter(remaining, target, 0.85f));
            yield return FlyToBasket(letter, baskets[(int)category]);
            HideLetter();
            yield return roll;
            yield return face;
            yield return new WaitForSeconds(0.15f);
        }
        else
        {
            yield return new WaitForSeconds(0.3f);
            ImprintVoid();
            if (sfxStampVoid != null) PlaySfx(sfxStampVoid, 1f); else TeamCue(S1AudioCue.StampWrong);
            StartCoroutine(Shake(letter, 0.22f));
            yield return new WaitForSeconds(0.6f);
            errors++;
            yield return MarkPop(day, false);
            AddMemoTick(errors);
            PlaySfx(sfxPenTick, 0.6f);
            var roll = StartCoroutine(RollCounter(remaining, target, 0.6f));
            yield return FlyToBasket(letter, baskets[(int)MailCategory.Close]);
            HideLetter();
            yield return roll;
            yield return new WaitForSeconds(0.25f);
            yield return GiveEncouragement(errors);
            yield return new WaitForSeconds(0.2f);
        }
        remaining = target;
        dayResolved = true;
    }

    private IEnumerator RollCounter(int from, int to, float duration)
    {
        // Down: the easy letters go by themselves (a riffle and the counter spinning). Up: single hard clicks.
        bool down = to < from;
        if (down) { PlaySfx(sfxLetterRiffle, 0.5f); PlaySfx(sfxCounterRoll, 0.8f); }
        int shown = from;
        float lastTick = -1f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            int value = Mathf.RoundToInt(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
            if (value != shown)
            {
                shown = value;
                SetCounter(value);
                SetPile(value, false);
                if ((!down || sfxCounterRoll == null) && Time.time - lastTick > 0.05f) { lastTick = Time.time; Tick(); }
            }
            yield return null;
        }
        SetCounter(to);
        SetPile(to, false);
    }

    private int tickTurn;

    private void Tick()
    {
        if (sfxCounterTicks == null || sfxCounterTicks.Length == 0) return;
        PlaySfx(sfxCounterTicks[tickTurn++ % sfxCounterTicks.Length], 0.8f);
    }

    private IEnumerator FlyToBasket(Transform thing, Collider basket)
    {
        if (basket == null) yield break;
        var landing = basket.bounds.center;
        var mouth = landing + Vector3.up * (basket.bounds.extents.y + 0.04f);
        var start = thing.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            thing.position = Vector3.LerpUnclamped(start, mouth, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 0.18f);
            yield return null;
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.16f)
        {
            thing.position = Vector3.LerpUnclamped(mouth, landing, t * t);
            yield return null;
        }
        thing.position = landing;
        TeamCue(S1AudioCue.BasketDrop);
    }

    /// <summary>A wrong stamp: Emilia's next note lands on the pile of read notes and is held up to be read once.
    /// The day goes on when it is put down (user 2026-11-16).</summary>
    private IEnumerator GiveEncouragement(int count)
    {
        int i = Mathf.Min(count, encourageNotes.Length) - 1;
        if (i < 0 || encourageNotes[i] == null) yield break;
        var note = encourageNotes[i];
        PlaceInPile(note);
        Physics.SyncTransforms();
        PlaySfx(sfxNoteFall, 0.5f);
        Log("Emilia's note " + (i + 1) + " of " + encourageNotes.Length);
        yield return new WaitForSeconds(0.35f);
        afterView = Mode.Resolving;
        yield return ViewProp(note, 2.2f, () => NoteToPile(note));
        Hint("A note from Emilia. Click to keep it.");
        while (viewed != null) yield return null;
    }

    // ---------------------------------------------------------------- the pile of read notes (user 2026-11-16)

    /// <summary>Where the n-th read note lies: two loose rows at the front left corner of the desk. Each note is half a
    /// note along from the one before and in the other row, a little askew, and lies on top of the earlier ones. Every
    /// note keeps more than half of itself uncovered, so each can be found and clicked again.</summary>
    private void PilePose(int slot, out Vector3 position, out Quaternion rotation)
    {
        var origin = readPile != null ? readPile.position : pileRoot != null ? pileRoot.position + new Vector3(1.14f, 0f, 0.15f) : Vector3.zero;
        bool front = (slot & 1) == 1;
        float n = slot + 1;
        position = origin + new Vector3(-readPileStep.x * slot + Mathf.Sin(n * 4.7f) * 0.005f, readPileStep.y * slot,
            (front ? readPileStep.z : 0f) + Mathf.Sin(n * 9.1f) * 0.004f);
        rotation = Quaternion.Euler(0f, noteTurn + Mathf.Sin(n * 12.9898f) * 8f, 0f);
    }

    /// <summary>Puts a note on the pile at once (a new note from Emilia, or the start of a day).</summary>
    private void PlaceInPile(Transform note)
    {
        if (note == null) return;
        int slot = readNotes.IndexOf(note);
        if (slot < 0) { slot = readNotes.Count; readNotes.Add(note); }
        if (propsRoot != null && note.parent != propsRoot.transform) note.SetParent(propsRoot.transform, true);
        Vector3 position;
        Quaternion rotation;
        PilePose(slot, out position, out rotation);
        note.SetPositionAndRotation(position, rotation);
        note.localScale = Vector3.one;
        note.gameObject.SetActive(true);
    }

    /// <summary>A note that was held up goes down to its place in the pile.</summary>
    private IEnumerator NoteToPile(Transform note)
    {
        int slot = readNotes.IndexOf(note);
        if (slot < 0) { slot = readNotes.Count; readNotes.Add(note); }
        if (propsRoot != null && note.parent != propsRoot.transform) note.SetParent(propsRoot.transform, true);
        Vector3 to;
        Quaternion toRotation;
        PilePose(slot, out to, out toRotation);
        var from = note.position;
        var fromRotation = note.rotation;
        var fromScale = note.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.34f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            note.position = Vector3.Lerp(from, to, e) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 0.03f);
            note.rotation = Quaternion.Slerp(fromRotation, toRotation, e);
            note.localScale = Vector3.Lerp(fromScale, Vector3.one, e);
            yield return null;
        }
        note.SetPositionAndRotation(to, toRotation);
        note.localScale = Vector3.one;
        PlaySfx(sfxNoteFall, 0.35f);
    }

    private void HideLetter()
    {
        letterGone = true;
        if (letter != null) letter.gameObject.SetActive(false);
    }

    private static IEnumerator Shake(Transform thing, float seconds)
    {
        var rotation = thing.rotation;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float fade = 1f - t / seconds;
            thing.rotation = rotation * Quaternion.Euler(0f, Mathf.Sin(t * 90f) * 2.2f * fade, 0f);
            yield return null;
        }
        thing.rotation = rotation;
    }

    private static IEnumerator Move(Transform thing, Vector3 from, Vector3 to, Quaternion fromRotation, Quaternion toRotation, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            thing.position = Vector3.LerpUnclamped(from, to, t);
            thing.rotation = Quaternion.SlerpUnclamped(fromRotation, toRotation, t);
            yield return null;
        }
        thing.position = to;
        thing.rotation = toRotation;
    }

    // ---------------------------------------------------------------- the pile

    private readonly List<GameObject> pileLayers = new List<GameObject>();
    private int pileShown = -1;

    private int LayersFor(int count)
    {
        return Mathf.Max(0, Mathf.CeilToInt(count / (float)Mathf.Max(1, lettersPerLayer)) - 1);
    }

    /// <summary>The pile under the day's letter: one envelope per few letters, so the number is also a height.</summary>
    private void SetPile(int count, bool rebuild)
    {
        if (pileRoot == null || pileLayerTemplate == null) return;
        int wanted = LayersFor(count);
        int most = LayersFor(quota + penalty * Days.Length);
        while (pileLayers.Count < most)
        {
            int i = pileLayers.Count;
            var layer = Instantiate(pileLayerTemplate, pileRoot);
            layer.name = "Pile Layer " + i;
            // A stack squared by hand: every envelope a little off the one below.
            float turn = Mathf.Sin(i * 12.9898f) * 3.2f, slideX = Mathf.Sin(i * 78.233f) * 0.006f, slideZ = Mathf.Sin(i * 37.719f) * 0.005f;
            layer.transform.localPosition = new Vector3(slideX, i * layerStep, slideZ);
            layer.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            layer.SetActive(false);
            pileLayers.Add(layer);
        }
        if (!rebuild && wanted == pileShown) return;
        pileShown = wanted;
        for (int i = 0; i < pileLayers.Count; i++) pileLayers[i].SetActive(i < wanted);
    }

    private void PlaceLetterOnPile()
    {
        if (letter == null || pileRoot == null) return;
        letter.gameObject.SetActive(true);
        letter.SetPositionAndRotation(pileRoot.position + Vector3.up * (LayersFor(remaining) * layerStep), pileRoot.rotation);
        letter.localScale = Vector3.one;
        Physics.SyncTransforms();
    }

    // ---------------------------------------------------------------- desk things

    private void CaptureHomes()
    {
        if (homes.Count > 0) return;
        foreach (var thing in new[] { memo, emiliaBasket, basketNote, napkin, lunchNote, cupNote, coldNote, sheet })
        {
            if (thing == null) continue;
            homes[thing] = new Pose(thing.position, thing.rotation);
            homeScales[thing] = thing.localScale;
            noteParents[thing] = thing.parent;
        }
        if (sheet != null) sheetScale = sheet.localScale;
    }

    private void Home(Transform thing)
    {
        Pose pose;
        if (thing == null || !homes.TryGetValue(thing, out pose)) return;
        thing.SetPositionAndRotation(pose.position, pose.rotation);
        thing.localScale = homeScales[thing];
    }

    private void ResetDeskThings()
    {
        CaptureHomes();
        // A new week: the read notes go back to where Emilia left them.
        foreach (var note in readNotes)
        {
            Transform parent;
            if (note != null && noteParents.TryGetValue(note, out parent) && note.parent != parent) note.SetParent(parent, true);
        }
        readNotes.Clear();
        foreach (var thing in homes.Keys) Home(thing);
        sheetRead = false;
        napkinOnPile = false;
        ResetMemo();
        if (paperCrane != null) paperCrane.transform.SetPositionAndRotation(craneHome, craneHomeRotation);
        if (coffeeCup != null) coffeeCup.transform.SetPositionAndRotation(cupHome, cupHomeRotation);
    }

    /// <summary>What lies on the desk on a given morning (docs/27 section 3.6).</summary>
    private void SetDeskThings(int index)
    {
        if (sheet != null) sheet.gameObject.SetActive(false);
        if (memo != null) { Home(memo); memo.gameObject.SetActive(true); }
        // The coffee Emilia brought is Monday's: drunk and gone by Tuesday. Every day has its own small thing instead.
        var cupPlace = cupSpot != null ? new Vector3(cupSpot.position.x, cupHome.y, cupSpot.position.z) : cupHome;
        if (coffeeCup != null)
        {
            coffeeCup.transform.SetPositionAndRotation(cupPlace, cupHomeRotation);
            coffeeCup.SetActive(index == 0);
        }
        for (int i = 0; i < dayProps.Length; i++)
            if (dayProps[i] != null) dayProps[i].SetActive(i == index);
        // Emilia's post-its. One that has been read lies in the pile of read notes (placed at the end) and is left alone here.
        var toSeat = seatPosition - cupPlace;
        toSeat.y = 0f;
        toSeat = toSeat.sqrMagnitude > 0.0001f ? toSeat.normalized : Vector3.forward;
        var noteFacing = Quaternion.LookRotation(toSeat);
        if (cupNote != null && !readNotes.Contains(cupNote))
        {
            // Monday: her I.O.U. on the cup. Unread, it goes with the cup. It hangs by its top edge, 3 mm off the
            // cup's wall under the lid, the rest standing away from the cup (it was 6 mm inside the wall: the cup
            // had been made bigger and the note had stayed, user 2026-11-16).
            Home(cupNote);
            cupNote.SetPositionAndRotation(cupPlace + Vector3.up * cupNoteOffset.y + toSeat * cupNoteOffset.z, noteFacing * Quaternion.Euler(cupNoteTilt, 0f, 0f));
            cupNote.gameObject.SetActive(index == 0);
        }
        if (coldNote != null && !readNotes.Contains(coldNote))
        {
            // Tuesday, only if Monday's coffee was left to go cold: lying in front of the bagel. 21 cm towards the seat
            // clears the bagel's napkin (at 10 cm only a corner of the note showed, Play test 2026-11-16).
            Home(coldNote);
            coldNote.SetPositionAndRotation(new Vector3(cupPlace.x, pileRoot != null ? pileRoot.position.y - 0.002f : cupPlace.y, cupPlace.z) +
                toSeat * 0.21f + noteFacing * new Vector3(-0.03f, 0f, 0f), noteFacing * Quaternion.Euler(0f, 7f, 0f));
            coldNote.gameObject.SetActive(index == 1 && !sippedMonday);
        }
        for (int i = 0; i < encourageNotes.Length; i++)
        {
            if (encourageNotes[i] == null) continue;
            if (i < errors) { if (!readNotes.Contains(encourageNotes[i])) readNotes.Add(encourageNotes[i]); }
            else if (!readNotes.Contains(encourageNotes[i])) encourageNotes[i].gameObject.SetActive(false);
        }
        basketHere = index >= 1;
        if (emiliaBasket != null)
        {
            Home(emiliaBasket);
            emiliaBasket.gameObject.SetActive(basketHere);
        }
        foreach (var thing in hideWithBasket)
        {
            if (thing == null) continue;
            // How the team left it is remembered once; from then on it follows the basket every morning. (Hide() alone
            // did nothing the second time round, so after "play again" or a jump back to Monday the team's letters
            // stuck out from under the basket: user 2026-11-16.)
            if (!hidden.ContainsKey(thing)) hidden.Add(thing, thing.activeSelf);
            thing.SetActive(!basketHere && hidden[thing]);
        }
        if (paperCrane != null)
        {
            paperCrane.SetActive(true);
            if (craneInBasket && basketHere) paperCrane.transform.SetPositionAndRotation(BasketSpot(0), Quaternion.Euler(0f, 205f, 0f));
            else { craneInBasket = false; paperCrane.transform.SetPositionAndRotation(craneHome, craneHomeRotation); }
        }
        if (napkin != null)
        {
            napkinOnPile = index == 2;
            napkin.localScale = homeScales.ContainsKey(napkin) ? homeScales[napkin] : napkin.localScale;
            if (index == 2)
            {
                napkin.gameObject.SetActive(true);
                napkin.SetPositionAndRotation(letter.position + Vector3.up * 0.013f, Quaternion.Euler(0f, 11f, 0f));
            }
            else if (index > 2)
            {
                napkin.gameObject.SetActive(true);
                napkin.SetPositionAndRotation(BasketSpot(1), Quaternion.Euler(0f, 24f, 0f));
            }
            else napkin.gameObject.SetActive(false);
        }
        if (lunchNote != null && !readNotes.Contains(lunchNote))
        {
            lunchNote.localScale = homeScales.ContainsKey(lunchNote) ? homeScales[lunchNote] : lunchNote.localScale;
            if (index == 3)
            {
                lunchNoteFallen = false;
                Home(lunchNote);
                lunchNote.gameObject.SetActive(true);
            }
            else if (index > 3)
            {
                lunchNote.gameObject.SetActive(true);
                lunchNote.SetPositionAndRotation(BasketSpot(2), Quaternion.Euler(0f, -17f, 0f));
            }
            else lunchNote.gameObject.SetActive(false);
        }
        if (teamPhone != null)
        {
            teamPhone.gameObject.SetActive(index == 4);
            if (phoneSpot != null) teamPhone.SetPositionAndRotation(phoneSpot.position, phoneSpot.rotation);
            phoneRestPosition = teamPhone.position;
        }
        phoneRinging = phoneRang = voicemailStarted = false;
        SetLamp(index == 4, sound: false);
        if (hitCup != null && coffeeCup != null)
        {
            hitCup.position = cupPlace + Vector3.up * 0.1f;
            hitCup.gameObject.SetActive(index == 0);
        }
        PlaceCraneBox();
        foreach (var note in readNotes.ToArray()) PlaceInPile(note);
        Physics.SyncTransforms();
    }

    private Vector3 BasketSpot(int slot)
    {
        var centre = basketDropPoint != null ? basketDropPoint.position : emiliaBasket != null ? emiliaBasket.position : Vector3.zero;
        switch (slot)
        {
            case 0: return centre + new Vector3(0.11f, 0.03f, -0.08f) * basketContentScale;
            case 1: return centre + new Vector3(-0.09f, 0.006f, 0.04f) * basketContentScale;
            default: return centre + new Vector3(0.05f, 0.012f, 0.13f) * basketContentScale;
        }
    }

    private IEnumerator ViewProp(Transform thing, float scale, Func<IEnumerator> onClosed)
    {
        mode = Mode.Busy;
        ClearHint();
        ClearDescription();
        viewSways = false;
        viewed = thing;
        viewHomePosition = thing.position;
        viewHomeRotation = thing.rotation;
        viewHomeScale = thing.localScale;
        viewClosed = onClosed;
        var view = viewCamera.transform;
        var to = view.position + view.forward * InspectionDistance;
        var facing = Quaternion.LookRotation(-view.up, -view.forward);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            thing.position = Vector3.Lerp(viewHomePosition, to, e);
            thing.rotation = Quaternion.Slerp(viewHomeRotation, facing, e);
            thing.localScale = Vector3.Lerp(viewHomeScale, viewHomeScale * scale, e);
            yield return null;
        }
        thing.SetPositionAndRotation(to, facing);
        thing.localScale = viewHomeScale * scale;
        mode = Mode.PropView;
    }

    /// <summary>A solid thing held up to the eyes (user 2026-11-16): the side that looks at the seat is turned to the
    /// eyes, far enough away to be seen whole, with a line about it under it. It sways slowly, so it reads as a thing
    /// and not as a picture. tilt: degrees about the view's right axis (negative = its top leans towards the eyes, so
    /// more of its top is seen). turn: degrees about its own up axis. fill: how much of the screen's height the
    /// ball around it takes.</summary>
    private IEnumerator ViewObject(Transform thing, string line, float tilt, float turn, float fill, Func<IEnumerator> onClosed = null)
    {
        mode = Mode.Busy;
        ClearHint();
        ClearDescription();
        viewSways = false;
        viewed = thing;
        viewHomePosition = thing.position;
        viewHomeRotation = thing.rotation;
        viewHomeScale = thing.localScale;
        viewClosed = onClosed;
        GetObjectBounds(thing, false, out var bounds);
        FrameViewedObject(new Pose(viewHomePosition, viewHomeRotation), bounds, viewCamera, seatPosition, tilt, turn, fill,
            out viewCentre, out viewMiddle, out viewRotation);
        var to = new Pose(viewCentre - viewRotation * viewMiddle, viewRotation);
        yield return AnimateViewedObject(thing, to, viewHomeScale, 0.34f);
        viewSince = Time.time;
        viewSways = true;
        mode = Mode.PropView;
        DescribeViewedObject(line);
    }

    private IEnumerator CloseView()
    {
        if (viewed == null) { mode = afterView; afterView = Mode.Desk; yield break; }
        mode = Mode.Busy;
        viewSways = false;
        ClearHint();
        ClearDescription();
        var thing = viewed;
        if (viewClosed != null)
        {
            var after = viewClosed;
            viewClosed = null;
            yield return after();
        }
        else
        {
            yield return AnimateViewedObject(thing, new Pose(viewHomePosition, viewHomeRotation), viewHomeScale, 0.22f);
            TeamCue(S1AudioCue.LetterDrop);
        }
        viewed = null;
        PlaceCraneBox();
        Physics.SyncTransforms();
        mode = afterView;
        afterView = Mode.Desk;
    }

    private static bool GetObjectBounds(Transform thing, bool visibleOnly, out Bounds bounds, int cameraMask = -1)
    {
        bounds = new Bounds(thing.position, Vector3.zero);
        bool any = false;
        foreach (var renderer in thing.GetComponentsInChildren<Renderer>())
        {
            if (visibleOnly && (!renderer.enabled || renderer.forceRenderingOff ||
                (cameraMask & (1 << renderer.gameObject.layer)) == 0)) continue;
            if (any) bounds.Encapsulate(renderer.bounds);
            else bounds = renderer.bounds;
            any = true;
        }
        return any;
    }

    private static void FrameViewedObject(Pose home, Bounds bounds, Camera camera, Vector3 seat, float tilt, float turn,
        float fill, out Vector3 centre, out Vector3 middle, out Quaternion rotation)
    {
        var view = camera.transform;
        float radius = Mathf.Max(0.05f, bounds.extents.magnitude);
        float distance = Mathf.Clamp(radius / (Mathf.Max(0.2f, fill) * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad)), 0.2f, 0.62f);
        var front = seat - bounds.center;
        front.y = 0f;
        var homeBasis = Quaternion.LookRotation(front.sqrMagnitude > 0.0001f ? front.normalized : Vector3.forward, Vector3.up);
        var eyesBasis = Quaternion.AngleAxis(tilt, view.right) * Quaternion.LookRotation(-view.forward, view.up) * Quaternion.Euler(0f, turn, 0f);
        rotation = eyesBasis * Quaternion.Inverse(homeBasis) * home.rotation;
        middle = Quaternion.Inverse(home.rotation) * (bounds.center - home.position);
        centre = view.position + view.forward * distance + view.up * (distance * 0.08f);
    }

    private static IEnumerator AnimateViewedObject(Transform thing, Pose to, Vector3 scale, float duration)
    {
        if (thing == null) yield break;
        var from = new Pose(thing.position, thing.rotation);
        var fromScale = thing.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            if (thing == null) yield break;
            float eased = Mathf.SmoothStep(0f, 1f, t);
            thing.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, eased), Quaternion.Slerp(from.rotation, to.rotation, eased));
            thing.localScale = Vector3.Lerp(fromScale, scale, eased);
            yield return null;
        }
        if (thing == null) yield break;
        thing.SetPositionAndRotation(to.position, to.rotation);
        thing.localScale = scale;
    }

    private static void SwayViewedObject(Transform thing, Vector3 up, float since, Vector3 centre, Vector3 middle, Quaternion rotation)
    {
        var sway = Quaternion.AngleAxis(Mathf.Sin((Time.time - since) * 1.1f) * 16f, up) * rotation;
        thing.SetPositionAndRotation(centre - sway * middle, sway);
    }

    /// <summary>The crane's click box is ours and not part of the team's crane: it goes where the crane has gone.</summary>
    private void PlaceCraneBox()
    {
        if (hitCrane != null && paperCrane != null) hitCrane.position = paperCrane.transform.position + Vector3.up * 0.06f;
    }

    /// <summary>Under the cover: nothing may stay in the air.</summary>
    private void CloseAnyView()
    {
        if (viewed != null)
        {
            viewed.SetPositionAndRotation(viewHomePosition, viewHomeRotation);
            viewed.localScale = viewHomeScale;
        }
        viewed = null;
        viewClosed = null;
        viewSways = false;
        ClearDescription();
        afterView = Mode.Desk;
        inspectDragging = outsidePressed = outsideDragged = putDownQueued = false;
        if (lunchNoteRoutine != null) StopCoroutine(lunchNoteRoutine);
        lunchNoteRoutine = null;
    }

    private IEnumerator NapkinToBasket()
    {
        napkinOnPile = false;
        napkinInBasket = true;
        var from = napkin.position;
        var fromRotation = napkin.rotation;
        var fromScale = napkin.localScale;
        var to = basketHere ? BasketSpot(1) : viewHomePosition + new Vector3(-0.42f, -0.02f, 0.1f);
        var toRotation = Quaternion.Euler(0f, 24f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            napkin.position = Vector3.Lerp(from, to, e) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 0.05f);
            napkin.rotation = Quaternion.Slerp(fromRotation, toRotation, e);
            napkin.localScale = Vector3.Lerp(fromScale, viewHomeScale, e);
            yield return null;
        }
        napkin.SetPositionAndRotation(to, toRotation);
        napkin.localScale = viewHomeScale;
        PlaySfx(sfxBasketDropLight, 0.5f);
    }

    private IEnumerator DropLunchNote()
    {
        lunchNoteFallen = true;
        if (lunchNote == null) yield break;
        var from = lunchNote.position;
        var fromRotation = lunchNote.rotation;
        var to = new Vector3(from.x + 0.03f, pileRoot != null ? pileRoot.position.y - 0.002f : from.y - 0.1f, from.z + 0.17f);
        var toRotation = Quaternion.Euler(0f, 28f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            float e = t * t;
            lunchNote.position = Vector3.Lerp(from, to, e) + new Vector3(Mathf.Sin(t * 9f) * 0.02f * (1f - t), 0f, 0f);
            lunchNote.rotation = Quaternion.Slerp(fromRotation, toRotation, Mathf.SmoothStep(0f, 1f, t)) *
                Quaternion.Euler(Mathf.Sin(t * 11f) * 25f * (1f - t), 0f, 0f);
            yield return null;
        }
        lunchNote.SetPositionAndRotation(to, toRotation);
        PlaySfx(sfxNoteFall, 0.4f);
        lunchNoteRoutine = null;
    }

    private IEnumerator Sip()
    {
        mode = Mode.Busy;
        var cup = coffeeCup.transform;
        var from = new Pose(cup.position, cup.rotation);
        var noteLocal = cupNote != null ? cup.InverseTransformPoint(cupNote.position) : Vector3.zero;
        var noteRotation = cupNote != null ? Quaternion.Inverse(cup.rotation) * cupNote.rotation : Quaternion.identity;
        Action carry = () =>
        {
            if (cupNote != null && cupNote.gameObject.activeSelf && !readNotes.Contains(cupNote))
                cupNote.SetPositionAndRotation(cup.TransformPoint(noteLocal), cup.rotation * noteRotation);
        };
        yield return AnimateSip(cup, viewCamera.transform, from, carry, () => PlaySfx(sfxCupSip, 0.5f));
        if (day == 0) sippedMonday = true;
        mode = Mode.Desk;
    }

    private IEnumerator AnimateSip(Transform cup, Transform view, Pose from, Action carry, Action playSound)
    {
        var to = view.position + view.forward * 0.34f - view.up * 0.17f + view.right * 0.05f;
        // The lid's drinking hole (the dark mark) comes round to the mouth while the cup is lifted, and that side
        // goes down as the cup is tipped (user 2026-11-16: it was tipped as it stood, the hole wherever it was).
        var toMouth = view.position - to;
        toMouth.y = 0f;
        toMouth = toMouth.sqrMagnitude > 0.0001f ? toMouth.normalized : -view.forward;
        var hole = from.rotation * cupMouthLocal;
        hole.y = 0f;
        float turn = hole.sqrMagnitude > 0.0001f ? Vector3.SignedAngle(hole, toMouth, Vector3.up) : 0f;
        var heldRotation = Quaternion.AngleAxis(turn, Vector3.up) * from.rotation;
        var tip = Quaternion.AngleAxis(sipTilt, Vector3.Cross(Vector3.up, toMouth));
        if (Vector3.Dot(tip * Vector3.up, toMouth) < 0f) tip = Quaternion.Inverse(tip);
        var toRotation = tip * heldRotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            if (cup == null) yield break;
            float e = Mathf.SmoothStep(0f, 1f, t);
            cup.SetPositionAndRotation(Vector3.Lerp(from.position, to, e), Quaternion.Slerp(from.rotation, heldRotation, e));
            carry?.Invoke();
            yield return null;
        }
        playSound?.Invoke();
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
        {
            if (cup == null) yield break;
            // Tipped towards the mouth and held there for a moment, then set upright again.
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(Mathf.PI * t) * 1.35f));
            cup.SetPositionAndRotation(to + toMouth * (0.03f * e), Quaternion.Slerp(heldRotation, toRotation, e));
            carry?.Invoke();
            yield return null;
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            if (cup == null) yield break;
            float e = Mathf.SmoothStep(0f, 1f, t);
            cup.SetPositionAndRotation(Vector3.Lerp(to, from.position, e), Quaternion.Slerp(heldRotation, from.rotation, e));
            carry?.Invoke();
            yield return null;
        }
        if (cup == null) yield break;
        cup.SetPositionAndRotation(from.position, from.rotation);
        carry?.Invoke();
    }

    // How the crane is turned when it is held up: its top a little towards the eyes, and a quarter turn so the neck
    // and the tail are both seen (it is shown turned 30 degrees in the cutscenes too). Its wings make the ball around
    // it wide, so it may come closer than the round things (at the usual 0.78 it was small in the picture).
    private const float CraneViewTilt = -14f, CraneViewTurn = 30f, CraneViewFill = 1f;

    /// <summary>The crane, put down after it was looked at: from Tuesday on its place is Emilia's basket.</summary>
    private IEnumerator CraneToBasket()
    {
        var crane = paperCrane.transform;
        var from = crane.position;
        var fromRotation = crane.rotation;
        var to = BasketSpot(0);
        var toRotation = Quaternion.Euler(0f, 205f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            crane.position = Vector3.Lerp(from, to, e) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 0.05f);
            crane.rotation = Quaternion.Slerp(fromRotation, toRotation, e);
            yield return null;
        }
        crane.SetPositionAndRotation(to, toRotation);
        craneInBasket = true;
        PlaySfx(sfxBasketDropLight, 0.5f);
        Describe(craneFiledLine, 4.5f);
    }

    // ---------------------------------------------------------------- the days' own events

    private IEnumerator OverheardRoutine(int index)
    {
        bool first = true;
        foreach (var line in overheard)
        {
            if (line == null || line.day != index) continue;
            yield return new WaitForSeconds(first ? Mathf.Max(0.2f, line.delay) : line.delay);
            first = false;
            float length = line.clip != null ? line.clip.length : Mathf.Max(1.3f, line.text.Length * 0.062f);
            if (line.clip != null && voiceSource != null) voiceSource.PlayOneShot(line.clip);
            ShowOverheard(line.text, line.speaker, length + 0.35f);
            yield return new WaitForSeconds(length);
        }
    }

    private const string FridayVoicemail = "Bodhi, I met the strangest person today. I'll tell you later. " +
        "No, not later. Today. I'll forget otherwise.";
    private bool phoneRinging, phoneRang, voicemailStarted;
    private Vector3 phoneRestPosition;

    private IEnumerator FridayPhone()
    {
        phoneRinging = phoneRang = true;
        if (buzzSource != null && teamAudio != null && teamAudio.phoneVibration != null)
        {
            buzzSource.clip = teamAudio.phoneVibration;
            buzzSource.loop = true;
            if (originalEventAudio != null) buzzSource.volume = teamAudio.vibrationVolume;
            buzzSource.Play();
        }
        Say("[Phone buzzing]", 2.5f);
        float until = originalEventAudio != null ? float.PositiveInfinity : Time.time + 9f;
        while (phoneRinging && Time.time < until)
        {
            if (teamPhone != null)
                teamPhone.position = phoneRestPosition + new Vector3(0.006f * Mathf.Sin(Time.time * 70f), 0f, 0.004f * Mathf.Sin(Time.time * 91f));
            yield return null;
        }
        if (phoneRinging) StopBuzz();
    }

    private void StopBuzz()
    {
        phoneRinging = false;
        if (buzzSource != null) buzzSource.Stop();
        if (teamPhone != null && tookOver) teamPhone.position = phoneRestPosition;
    }

    private bool AnswerPhone()
    {
        if (day != 4 || !phoneRang || voicemailStarted) return false;
        var reader = teamWeek != null ? teamWeek.phoneMessage : null;
        if (reader == null || reader.phone != teamPhone ||
            !reader.TryOpenReviewMessage(ticket, phoneRestPosition, FridayVoicemail, MarkVoicemailRead,
                () => TeamCue(S1AudioCue.PhoneSetDown))) return false;
        voicemailStarted = true;
        StopBuzz();
        ClearDescription();
        ClearSubtitles();
        if (teamAudio != null && teamAudio.phonePickup != null)
            PlaySfx(teamAudio.phonePickup, originalEventAudio != null ? teamAudio.pickupVolume : 0.9f);
        return true;
    }

    private void MarkVoicemailRead()
    {
        voicemailHeard = true;
        SharedGameSession.Ensure().State.TrySetBool("FLAG_S04_HEARD_VOICEMAIL", true);
    }

    private IEnumerator FridayLeaving()
    {
        yield return new WaitForSeconds(2.5f);
        if (ambOfficeLeaving != null && loopSource != null) { loopSource.volume = 1f; loopSource.PlayOneShot(ambOfficeLeaving, 1f); }
    }

    private void ToggleLamp()
    {
        SetLamp(!lampOn, true);
    }

    private void SetLamp(bool on, bool sound)
    {
        lampOn = on;
        if (sound) PlaySfx(sfxLampSwitch, 0.8f);
        if (lampLight != null) lampLight.enabled = on;
        if (readingLight != null) readingLight.enabled = on;
        if (lampBulbLight != null) lampBulbLight.enabled = on;
        // The bulb is a sphere of its own (user 2026-11-16): dull glass when off, glowing when on.
        var glass = on ? lampBulbOn : lampBulbOff;
        if (lampBulb != null && glass != null) lampBulb.sharedMaterial = glass;
    }
}
