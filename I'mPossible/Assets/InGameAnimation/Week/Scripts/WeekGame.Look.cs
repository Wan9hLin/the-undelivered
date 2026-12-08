// SCENE 4 "Review Week": looking around from the seat, and getting up to walk the room (user 2026-11-16). See WeekGame.cs.
//
// Looking. Hold and drag the left mouse button to turn the head. A press becomes a look once the pointer moves
// beyond lookDragStart pixels from where it went down. Releasing before that clicks the object under the press.
// The turn is the opening's own: 0.12 degrees a pixel, mouse right = look right, mouse up = look up. Before
// each limit the head gives way less and less. The limits are a seated person's neck: to each side, up, and down
// only as far as the missing body stays out of sight.
//
// Walking. W, A, S or D stands up. From there on it is the team's own standing player (PostOfficePlayerModeAdapter and
// CompactDistrictTestPlayer, the ones the evening choice uses): mouse to look, W/A/S/D to walk, Shift to hurry. Only
// their public calls are used and nothing of theirs is changed. Looking at the desk and clicking sits down again.
// There is nothing new to find out there: it is a small freedom, not a task.
using System.Collections;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class WeekGame
{
    [Header("Looking around from the seat: hold the left button and drag (user 2026-11-16)")]
    [Tooltip("Pixels the pointer has to move with the button held before the press is a look and no longer a click (the user's first number, to be tuned by hand)")]
    public float lookDragStart = 20f;
    [Tooltip("Degrees the head turns for every pixel dragged")]
    public float lookDragSpeed = SeatedLookMotion.DegreesPerPixel;
    [Tooltip("Not ticked: the head follows the mouse (drag right to look right), as in the opening sorting. Ticked: the picture follows the pointer (drag left to look right), like dragging a photo")]
    public bool lookDragGrab;
    [Tooltip("Seconds the head takes to catch up with the hand: 0 follows it exactly, more is softer")]
    public float lookDragSmooth = SeatedLookMotion.SmoothSeconds;
    // Limits (Play test 2026-11-16, pictures docs/status_shots/unity/WK-19): a neck turns about 70 to 80 degrees to a
    // side and tips back comfortably about 30. Down, a neck could go to 45 or more, but from 34 below the horizon
    // the floor under the desk fills the bottom of the picture and from 38 the empty chair shows: there is no body.
    [Tooltip("How far the head turns, in degrees: to each side, above the horizon, below the horizon. Down stops early: there is no body to see (the seat's own view already looks 26 down)")]
    public float lookSideLimit = 70f, lookUpLimit = 32f, lookDownLimit = 31f;
    [Tooltip("Over this many degrees before a limit the head gives way less and less to the drag")] public float lookSoftStop = 10f;
    // Bodhi's own chair back stands just behind the camera, a little to the right. Turned right, its top corner comes
    // up into the bottom of the picture: from 32 below the horizon at 50 right, 28.5 at 60, 26 (the seat's own view)
    // at 70 (measured on the chair's mesh, docs/checks/ingame/week_r4_1116.json). So past chairFromYaw the down limit
    // rises in a straight line, and at the side limit it is chairRaise degrees above the seat's own view.
    [Tooltip("Turned right past the first angle the down limit rises, so the chair's back stays out of the picture; at the side limit it is this many degrees above the seat's own view")]
    public float chairFromYaw = 45f, chairRaise = 1.5f;

    [Header("Getting up to walk: the team's standing player (user 2026-11-16)")]
    public bool canWalk = true;
    public string walkOffer = "Press W/A/S/D to stand up and walk around.";
    [Tooltip("The line above is shown while the view is dragged, and for this many seconds after the button is let go")]
    public float walkOfferStay = 1.5f;
    public string walkingLine = "W/A/S/D to walk.  Look at your desk and click to sit back down.";
    public string sitLine = "Click to sit down and return to work.";
    [Tooltip("The desk top, in the room: looking at it while standing offers to sit down")]
    public Bounds workArea = new Bounds(new Vector3(-1.46f, 0.9f, 2.71f), new Vector3(3.36f, 0.5f, 1.3f));
    [Tooltip("Metres: how far away the desk may be for the click that sits down")] public float sitReach = 3.5f;

    /// <summary>For tests: how far the head is turned from the seat's own view (x = to the right, y = down, degrees).</summary>
    public Vector2 LookAngles { get { return new Vector2(yaw, pitch); } }
    /// <summary>For tests: the line at the bottom of the screen about walking, as it is drawn now.</summary>
    public string WalkLine { get { return walkText != null && walkText.alpha > 0.05f ? walkText.text : string.Empty; } }

    /// <summary>For tests: the held left button has become a look (it has moved more than lookDragStart pixels).</summary>
    public bool LookDragging { get { return lookDragging; } }

    // The left button at the desk: pressed there, where, moved too far to be a click, turning the head.
    private bool deskPressed, deskDragged, lookDragging;
    private Vector2 deskPressPosition, lookDragLast;
    private Vector2 lookTarget, lookFollow; // degrees, x to the right and y down: where the drag has the head, and how fast it follows
    private float walkOfferUntil = -1f;
    private bool sitArmed, walkLockedBefore;
    private TextMeshProUGUI walkText;
    private TextMeshProUGUI crosshair;

    /// <summary>For tests: the same as pressing W, A, S or D at the desk, and as the click that sits down again.</summary>
    public bool TestStand()
    {
        if (!running || mode != Mode.Desk || !canWalk) return false;
        StartCoroutine(StandUp());
        return true;
    }

    public bool TestSit()
    {
        if (!running || mode != Mode.Walking) return false;
        StartCoroutine(SitDown());
        return true;
    }

    // ---------------------------------------------------------------- looking around from the seat

    /// <summary>The left button at the desk, every frame. A press that is let go where it went down is a click on the
    /// thing under it: true, and where. A press that has moved more than lookDragStart pixels turns the head instead,
    /// for as long as the button is held.</summary>
    private bool DeskPointer(Mouse mouse, bool canLook, out Vector2 clickAt)
    {
        clickAt = Vector2.zero;
        if (mode != Mode.Desk || mouse == null || Time.timeScale <= 0f ||
            (gate != null && (!gate.Allows(ControlChannels.Interact) || gate.InputConsumed)) ||
            (lookDragging && !canLook))
        {
            // Something is in the hand, a day is ending, or the player is on his feet: no press is carried over, and
            // the head stays where it is (a letter is lifted to where the eyes are at that moment).
            ClearLookInput();
            return false;
        }
        var pointer = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame)
        {
            deskPressed = !OverUi();
            deskDragged = lookDragging = false;
            deskPressPosition = pointer;
        }
        bool clicked = false;
        if (deskPressed)
        {
            if (lookDragging)
            {
                if (Time.timeScale > 0f) TurnBy(pointer - lookDragLast);
                lookDragLast = pointer;
            }
            else if (!deskDragged && (pointer - deskPressPosition).sqrMagnitude > lookDragStart * lookDragStart)
            {
                // No longer a click. If looking is allowed it is a look from here on, and it starts where the pointer
                // is now, so the view does not jump by the pixels already moved.
                deskDragged = true;
                lookDragging = canLook;
                lookDragLast = pointer;
            }
            // While the view is dragged, the player is told he may also get up (user 2026-11-16).
            if (lookDragging && canWalk) walkOfferUntil = Time.time + Mathf.Max(0.7f, walkOfferStay);
            if (mouse.leftButton.wasReleasedThisFrame || (!mouse.leftButton.isPressed && !mouse.leftButton.wasPressedThisFrame))
            {
                clicked = !deskDragged;
                clickAt = deskPressPosition;
                deskPressed = deskDragged = lookDragging = false;
            }
        }
        FollowLook();
        return clicked;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) ClearLookInput();
    }

    private void ClearLookInput()
    {
        deskPressed = deskDragged = lookDragging = false;
        lookTarget = new Vector2(yaw, pitch);
        lookFollow = Vector2.zero;
    }

    /// <summary>The drag, in pixels since the last frame, moves where the head is wanted.</summary>
    private void TurnBy(Vector2 pixels)
    {
        // x to the right, y down (the screen's own y grows upwards).
        var turn = new Vector2(pixels.x, -pixels.y) * (lookDragGrab ? -lookDragSpeed : lookDragSpeed);
        var motion = new SeatedLookMotion(lookSideLimit, lookUpLimit, lookDownLimit, lookSoftStop, chairFromYaw, chairRaise);
        lookTarget = motion.DragTarget(lookTarget, turn, seatRotation);
    }

    /// <summary>The head goes to where the drag wants it, a little behind the hand so it is not jerky.</summary>
    private void FollowLook()
    {
        var now = new Vector2(yaw, pitch);
        var next = SeatedLookMotion.Follow(now, lookTarget, ref lookFollow, lookDragSmooth, Time.deltaTime);
        if (next.Equals(now)) return;
        yaw = next.x;
        pitch = next.y;
        ApplyLook();
    }

    // ---------------------------------------------------------------- the line about walking, and the dot to aim with

    private void BuildLookUi(TMP_Text template)
    {
        walkText = Text("Walk Line", new Vector2(0f, -338f), new Vector2(1060f, 34f), 20f, template);
        if (opening != null) opening.ApplyChapterPromptStyle(walkText);
        walkText.alpha = 0f;
        crosshair = PostOfficeS02Choice.CreateStandingCrosshair(canvasObject.transform, opening, 1f);
        crosshair.gameObject.SetActive(false);
    }

    private void HideWalkLine()
    {
        walkOfferUntil = -1f;
        if (walkText != null) { walkText.text = string.Empty; walkText.alpha = 0f; }
        if (crosshair != null) crosshair.gameObject.SetActive(false);
    }

    private void UpdateWalkLine()
    {
        if (walkText == null) return;
        string line = null;
        float alpha = 0f;
        bool dot = false;
        if (mode == Mode.Walking)
        {
            var modes = chapter != null ? chapter.playerModes : null;
            bool locked = modes != null && modes.standingPlayer != null && modes.standingPlayer.CursorLocked;
            line = !locked ? "Click to look around again." : AimedAtDesk() ? sitLine : walkingLine;
            alpha = 1f;
            dot = locked;
        }
        else if (mode == Mode.Desk && canWalk && Time.time < walkOfferUntil)
        {
            line = walkOffer;
            alpha = Mathf.Clamp01((walkOfferUntil - Time.time) / 0.6f);
        }
        if (crosshair != null && crosshair.gameObject.activeSelf != dot) crosshair.gameObject.SetActive(dot);
        if (line == null)
        {
            if (walkText.text.Length > 0) { walkText.text = string.Empty; walkText.alpha = 0f; }
            return;
        }
        if (walkText.text != line) walkText.text = line;
        walkText.alpha = Mathf.MoveTowards(walkText.alpha, alpha, Time.deltaTime * 4f);
    }

    // ---------------------------------------------------------------- on his feet

    private static bool WalkKeyDown(Keyboard keys)
    {
        return keys != null && (keys.wKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame ||
            keys.sKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame);
    }

    private bool AimedAtDesk()
    {
        if (viewCamera == null) return false;
        var view = viewCamera.transform;
        float distance;
        return workArea.IntersectRay(new Ray(view.position, view.forward), out distance) && distance > 0f && distance <= sitReach;
    }

    private IEnumerator StandUp()
    {
        var modes = chapter != null ? chapter.playerModes : null;
        if (modes == null || !modes.isActiveAndEnabled)
        {
            Log("cannot stand up: the team's player modes are missing or switched off");
            yield break;
        }
        if (gate != null && !gate.Allows(ControlChannels.Move | ControlChannels.Look))
        {
            Log("cannot stand up: the team's input gate does not allow moving now");
            yield break;
        }
        mode = Mode.Busy;
        ClearHint();
        ClearDescription();
        HideWalkLine();
        yield return FadeCover(0f, 1f, 0.14f);
        // The standing player locks the pointer for itself: our lease on a free pointer has to go first, or the gate
        // would free it again every frame and keep the standing player switched off.
        if (cursorLease != null) { cursorLease.Dispose(); cursorLease = null; }
        bool wasStanding = modes.IsStanding;
        modes.SetChoiceMovement(true);
        for (int i = 0; i < 10 && !modes.IsStanding; i++)
            if (!modes.Stand()) yield return null; // the gate may have swallowed this frame's input
        if (!modes.IsStanding)
        {
            Log("could not stand up: the team's player modes refused");
            modes.SetChoiceMovement(false);
            Seated();
            yield return FadeCover(1f, 0f, 0.2f);
            mode = Mode.Desk;
            yield break;
        }
        if (!wasStanding) TeamCue(S1AudioCue.ChairRise);
        sitArmed = walkLockedBefore = false;
        mode = Mode.Walking;
        Log("stood up to walk (pointer owner " + (gate != null && gate.HasCursorOwner) + ", move allowed " +
            (gate == null || gate.Allows(ControlChannels.Move)) + ")");
        yield return FadeCover(1f, 0f, 0.22f);
    }

    private void UpdateWalking(Mouse mouse)
    {
        var modes = chapter != null ? chapter.playerModes : null;
        if (modes == null || !modes.IsStanding)
        {
            // The team's flow sat the player down by itself.
            Seated();
            mode = Mode.Desk;
            return;
        }
        bool locked = modes.standingPlayer != null && modes.standingPlayer.CursorLocked;
        bool aimed = locked && AimedAtDesk();
        if (mouse != null)
        {
            // A click that only takes the pointer back after Esc must not also sit down (the team's rule in the choice).
            if (mouse.leftButton.wasPressedThisFrame) sitArmed = aimed && walkLockedBefore;
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                bool sit = sitArmed && aimed;
                sitArmed = false;
                if (sit) StartCoroutine(SitDown());
            }
        }
        walkLockedBefore = locked;
    }

    private IEnumerator SitDown()
    {
        mode = Mode.Busy;
        HideWalkLine();
        yield return FadeCover(0f, 1f, 0.14f);
        var modes = chapter != null ? chapter.playerModes : null;
        bool wasStanding = modes != null && modes.IsStanding;
        LeaveWalking();
        Seated();
        if (wasStanding && !modes.IsStanding) TeamCue(S1AudioCue.ChairSit);
        Log("sat down again");
        yield return FadeCover(1f, 0f, 0.22f);
        mode = Mode.Desk;
    }

    /// <summary>Back on the chair, the team's way. Safe to call when the player is not standing.</summary>
    private void LeaveWalking()
    {
        var modes = chapter != null ? chapter.playerModes : null;
        if (modes == null) return;
        if (modes.IsStanding) modes.Sit(chapter.seatPose, false);
        else if (modes.ChoiceMovementEnabled) modes.SetChoiceMovement(false);
    }

    /// <summary>The desk is ours again: the team's seated look stays off, the pointer is free, the head faces the desk.</summary>
    private void Seated()
    {
        if (opening != null) opening.SetDeskLookOwnership(false);
        if (gate != null && cursorLease == null) cursorLease = gate.Acquire(ControlChannels.None, SharedCursorPolicy.Free);
        ResetLook();
        Physics.SyncTransforms();
    }
}
