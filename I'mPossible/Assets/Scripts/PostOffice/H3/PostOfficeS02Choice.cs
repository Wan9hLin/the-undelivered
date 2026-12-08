using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Office choice hints and physical targets share one atomic phase owner.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class PostOfficeS02Choice : MonoBehaviour
    {
        public PostOfficeChapterOneController chapter;
        public PostOfficePlayerModeAdapter modes;
        public PlayerControlGate controlGate;
        public InteractionZone doorZone;
        public SphereCollider doorTrigger;
        public Collider chairCollider;
        [Tooltip("Optional query-only region covering the chair and central desk workspace.")]
        public Collider returnWorkArea;
        public Transform doorApproach, chairTarget;
        [Min(.1f)] public float doorMetres = 2f;
        [Min(.1f)] public float chairMetres = 3f;
        [Header("Initial seated choice")]
        [Min(.1f)] public float seatedAutoStaySeconds = 15f;
        [SerializeField] private float seatedWaitElapsed;
        private enum SeatTransition { None, Stand, Stay }
        private const float SeatFadeToBlackSeconds = .14f;
        private const float SeatRevealSeconds = .22f;
        private bool waitingForInitialStand;
        private bool returnClickArmed;
        private bool returnCursorWasLocked;
        private readonly RaycastHit[] returnObstructions = new RaycastHit[16];
        public float SeatedWaitElapsed => seatedWaitElapsed;
        public bool WaitingForInitialStand => waitingForInitialStand;
        private PostOfficeChapterOneController.PhaseTicket ticket;
        private GameObject hintRoot;
        private TextMeshProUGUI hintText, crosshair;
        private Image seatTransitionCover;
        private PlayerControlGate.Lease seatTransitionLease;
        private SeatTransition seatTransition;
        private float seatTransitionElapsed;
        private bool revealingSeat, committingStay;

        private bool IsCurrentChoice => chapter != null && ticket.Phase == PostOfficeChapterPhase.Choice &&
            chapter.IsCurrent(ticket);
        internal bool HasSeatedPropOwnership => isActiveAndEnabled && IsCurrentChoice &&
            waitingForInitialStand && modes != null && !modes.IsStanding;
        internal bool CanUseSeatedProps => HasSeatedPropOwnership &&
            seatTransition == SeatTransition.None && ChoiceControlsReady();

        private void Awake()
        {
            var canvas = chapter != null && chapter.sequencePresenter != null && chapter.sequencePresenter.panel != null
                ? chapter.sequencePresenter.panel.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return;
            var scaler = canvas.GetComponent<CanvasScaler>();
            float scale = scaler != null ? Mathf.Max(.1f, scaler.referenceResolution.y / 720f) : 1f;
            hintRoot = new GameObject("S02 Choice Hints", typeof(RectTransform));
            hintRoot.transform.SetParent(canvas.transform, false);
            var rootRect = (RectTransform)hintRoot.transform;
            rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            hintText = CreateText(hintRoot.transform, chapter.opening, "Choice Hint", new Vector2(0f, -280f) * scale,
                new Vector2(1060f, 58f) * scale, 23f * scale, new Color(1f, .83f, .55f));
            if (chapter.opening != null && chapter.opening.chapterTextFont != null)
            {
                hintText.fontSize = S1OpeningController.ChapterUISize(hintText.fontSize);
                chapter.opening.ApplyChapterPromptStyle(hintText);
            }
            crosshair = CreateStandingCrosshair(hintRoot.transform, chapter.opening, scale);
            hintRoot.SetActive(false);

            var cover = new GameObject("S02 Seat Transition Cover", typeof(RectTransform), typeof(Image));
            cover.transform.SetParent(canvas.transform, false);
            seatTransitionCover = cover.GetComponent<Image>();
            seatTransitionCover.raycastTarget = false;
            var coverRect = seatTransitionCover.rectTransform;
            coverRect.anchorMin = Vector2.zero;
            coverRect.anchorMax = Vector2.one;
            coverRect.offsetMin = coverRect.offsetMax = Vector2.zero;
            SetSeatCover(0f);
        }

        internal static TextMeshProUGUI CreateStandingCrosshair(Transform parent, S1OpeningController opening, float scale)
        {
            var dot = CreateText(parent, opening, "Center Dot", Vector2.zero, new Vector2(24f, 24f) * scale,
                18f * scale, Color.white);
            dot.alignment = TextAlignmentOptions.Midline;
            dot.text = "\u2022";
            return dot;
        }

        private static TextMeshProUGUI CreateText(Transform parent, S1OpeningController opening,
            string name, Vector2 position, Vector2 size, float fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = opening != null && opening.chapterTextFont != null
                ? opening.chapterTextFont : TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize; text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false; text.text = "";
            return text;
        }

        private void OnEnable()
        {
            if (chapter == null || doorZone == null) return;
            chapter.PhaseEntered += Enter;
            chapter.ChapterCancelled += Cancel;
            doorZone.Entered += DoorEntered;
            if (modes != null) modes.StandRequested += RequestStand;
            Enter(chapter.CurrentTicket);
        }
        private void OnDisable()
        {
            ClearSeatTransition();
            ResetSeatedWait();
            ResetReturnClick();
            if (chapter != null) { chapter.PhaseEntered -= Enter; chapter.ChapterCancelled -= Cancel; }
            if (doorZone != null) doorZone.Entered -= DoorEntered;
            if (modes != null) modes.StandRequested -= RequestStand;
            SetChoiceTargetsEnabled(false);
            HideHints();
        }
        private void OnDestroy()
        {
            if (hintRoot != null) Destroy(hintRoot);
            if (seatTransitionCover != null) Destroy(seatTransitionCover.gameObject);
        }

        private void Cancel(int generation)
        {
            ClearSeatTransition();
            ResetSeatedWait();
            ResetReturnClick();
            SetChoiceTargetsEnabled(false);
            HideHints();
        }

        private void Enter(PostOfficeChapterOneController.PhaseTicket value)
        {
            // Stay changes phase synchronously at black. Keep our cover during that handoff.
            bool keepCover = committingStay && value.Phase == PostOfficeChapterPhase.S02Stay &&
                value.Generation == ticket.Generation && chapter.IsCurrent(value);
            if (!keepCover) ClearSeatTransition();
            ticket = value;
            bool choosing = IsCurrentChoice;
            ResetSeatedWait();
            ResetReturnClick();
            waitingForInitialStand = choosing;
            doorZone.ResetZone();
            SetChoiceTargetsEnabled(choosing);
            HideHints();
        }
        private void SetChoiceTargetsEnabled(bool enabled)
        {
            if (doorZone != null) doorZone.triggerEnabled = enabled;
            if (doorTrigger != null) doorTrigger.enabled = enabled;
            if (returnWorkArea != null) returnWorkArea.enabled = enabled;
        }
        private bool ActualPlayerCanChoose() => IsCurrentChoice && modes != null && modes.IsStanding &&
            modes.PlayerRoot != null && modes.standingBody != null && modes.standingBody.enabled &&
            modes.ChoiceMovementEnabled && chapter.opening != null &&
            (!chapter.opening.HasExternalDeskSession || chapter.opening.HasPreparedAutomaticDesk) &&
            controlGate != null && !controlGate.InputConsumed && controlGate.Allows(ControlChannels.Interact);

        private void DoorEntered(InteractionZone zone)
        {
            if (zone == doorZone && modes != null && zone.playerRoot == modes.PlayerRoot) TryDoor();
        }
        private void TryDoor()
        {
            if (!ActualPlayerCanChoose() || doorTrigger == null || !doorTrigger.enabled || doorApproach == null) return;
            var difference = modes.PlayerRoot.position - doorApproach.position;
            difference.y = 0f;
            if (difference.sqrMagnitude > doorMetres * doorMetres) return;
            if (chapter.TryCommitBranch(PostOfficeBranch.Follow, ticket)) controlGate.ConsumeInput();
        }
        private bool RequestStand()
        {
            if (!IsCurrentChoice || seatTransitionCover == null) return false;
            if (Time.timeScale > 0f && ChoiceControlsReady() && !modes.IsStanding)
                BeginSeatTransition(SeatTransition.Stand);
            return true;
        }

        private bool BeginSeatTransition(SeatTransition next)
        {
            if (seatTransition != SeatTransition.None || seatTransitionCover == null) return false;
            seatTransition = next;
            seatTransitionElapsed = 0f;
            revealingSeat = false;
            seatTransitionLease = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Locked);
            controlGate.ConsumeInput();
            ResetReturnClick();
            HideHints();
            seatTransitionCover.transform.SetAsLastSibling();
            return true;
        }

        private void Update()
        {
            if (seatTransition == SeatTransition.None || Time.timeScale <= 0f || Time.deltaTime <= 0f) return;
            seatTransitionElapsed += Time.deltaTime;
            if (revealingSeat)
            {
                SetSeatCover(1f - Mathf.SmoothStep(0f, 1f, seatTransitionElapsed / SeatRevealSeconds));
                if (seatTransitionElapsed < SeatRevealSeconds) return;
                ClearSeatTransition();
                controlGate.ConsumeInput();
                return;
            }

            SetSeatCover(Mathf.SmoothStep(0f, 1f, seatTransitionElapsed / SeatFadeToBlackSeconds));
            if (seatTransitionElapsed < SeatFadeToBlackSeconds || controlGate.InputConsumed ||
                controlGate.HasBlockingOwnerExcept(seatTransitionLease, ControlChannels.All)) return;
            if (!IsCurrentChoice)
            {
                ClearSeatTransition();
                return;
            }

            // Pose and branch both change on an opaque frame before the following reveal begins.
            bool standingUp = seatTransition == SeatTransition.Stand;
            bool changed = standingUp ? modes.StandUnderCover(seatTransitionLease) : CommitStay();
            if (!changed)
            {
                ClearSeatTransition();
                return;
            }
            if (seatTransition == SeatTransition.None) return; // A synchronous listener cancelled the chapter.
            chapter.opening?.audioFeedback?.Play(standingUp ? S1AudioCue.ChairRise : S1AudioCue.ChairSit);
            seatTransitionElapsed = 0f;
            revealingSeat = true;
        }

        private bool CommitStay()
        {
            committingStay = true;
            try { return chapter.TryCommitBranch(PostOfficeBranch.Stay, ticket); }
            finally { committingStay = false; }
        }

        private void SetSeatCover(float alpha)
        {
            if (seatTransitionCover == null) return;
            seatTransitionCover.color = new Color(0f, 0f, 0f, alpha);
            seatTransitionCover.gameObject.SetActive(alpha > 0f);
        }

        private void ClearSeatTransition()
        {
            seatTransition = SeatTransition.None;
            revealingSeat = false;
            seatTransitionElapsed = 0f;
            SetSeatCover(0f);
            seatTransitionLease?.Dispose();
            seatTransitionLease = null;
        }

        private void LateUpdate()
        {
            UpdateSeatedWait();
            // Also covers enabling a trigger while the CharacterController is already
            // inside. Only the real body position is queried, never another actor.
            if (ActualPlayerCanChoose()) TryDoor();
            bool cursorLocked = modes != null && modes.IsStanding && modes.standingPlayer != null &&
                modes.standingPlayer.CursorLocked;
            bool cursorAlreadyLocked = returnCursorWasLocked;
            returnCursorWasLocked = cursorLocked;
            bool canClick = Time.timeScale > 0f && ChoiceControlsReady() && ActualPlayerCanChoose() && cursorLocked;
            bool workAreaAimed = canClick && CanAimWorkArea();
            RefreshHints(workAreaAimed);
            var mouse = Mouse.current;
            if (!canClick || mouse == null) { returnClickArmed = false; return; }
            if (!workAreaAimed) returnClickArmed = false;
            // A click used only to re-lock the free cursor must not also select Stay.
            if (mouse.leftButton.wasPressedThisFrame)
                returnClickArmed = workAreaAimed && cursorAlreadyLocked;
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                bool submit = returnClickArmed && workAreaAimed;
                returnClickArmed = false;
                if (submit && !BeginSeatTransition(SeatTransition.Stay) && seatTransitionCover == null &&
                    chapter.TryCommitBranch(PostOfficeBranch.Stay, ticket))
                {
                    if (chapter.IsActive && chapter.Phase == PostOfficeChapterPhase.S02Stay)
                        chapter.opening?.audioFeedback?.Play(S1AudioCue.ChairSit);
                    controlGate.ConsumeInput();
                }
            }
            else if (!mouse.leftButton.isPressed) returnClickArmed = false;
        }
        private void ResetReturnClick()
        {
            returnClickArmed = false;
            returnCursorWasLocked = false;
        }
        private void ResetSeatedWait()
        {
            waitingForInitialStand = false;
            seatedWaitElapsed = 0f;
        }
        private void UpdateSeatedWait()
        {
            if (!waitingForInitialStand) return;
            // The mode adapter handles WASD in Update, before this LateUpdate.
            // An actual stand on the deadline frame therefore wins over the fallback.
            if (modes != null && modes.IsStanding)
            {
                waitingForInitialStand = false;
                return;
            }
            if (!ChoiceControlsReady() || Time.timeScale <= 0f || Time.deltaTime <= 0f) return;
            seatedWaitElapsed += Time.deltaTime;
            if (seatedWaitElapsed < Mathf.Max(.1f, seatedAutoStaySeconds)) return;
            waitingForInitialStand = false;
            chapter.opening?.ClearSeatedDeskProps();
            if (chapter.TryCommitBranch(PostOfficeBranch.Stay, ticket)) controlGate.ConsumeInput();
        }
        private bool CanAimWorkArea()
        {
            var target = returnWorkArea != null ? returnWorkArea : chairCollider;
            if (target == null || !target.enabled || modes.viewCamera == null) return false;
            var ray = modes.viewCamera.ViewportPointToRay(new Vector3(.5f, .5f, 0f));
            float distance = Mathf.Max(.1f, chairMetres);
            if (!target.Raycast(ray, out var areaHit, distance)) return false;
            // Query the hotspot directly so it can ignore ordinary world raycasts and
            // walking physics. A solid in front of its boundary still blocks selection.
            var hits = returnObstructions;
            int count = Physics.RaycastNonAlloc(ray, hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == hits.Length)
            {
                hits = Physics.RaycastAll(ray, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }
            for (int i = 0; i < count; i++)
            {
                var obstruction = hits[i];
                if (obstruction.collider == null || obstruction.collider == modes.standingBody ||
                    (modes.PlayerRoot != null && obstruction.collider.transform.IsChildOf(modes.PlayerRoot))) continue;
                if (obstruction.distance + .01f < areaHit.distance) return false;
            }
            return true;
        }
        private void RefreshHints(bool workAreaAimed)
        {
            if (!ChoiceControlsReady() || hintRoot == null || (modes.IsStanding &&
                (modes.standingPlayer == null || !modes.standingPlayer.CursorLocked)) ||
                (HasSeatedPropOwnership && chapter.opening != null && chapter.opening.ShowsSeatedPropCaption))
            { HideHints(); return; }
            hintRoot.SetActive(true);
            crosshair.gameObject.SetActive(modes.IsStanding);
            hintText.text = !modes.IsStanding ? "Press W/A/S/D to stand up." : workAreaAimed
                ? "Click to sit down and return to work." : "Go outside or return to work.";
        }
        private bool ChoiceControlsReady() => IsCurrentChoice && modes != null && modes.ChoiceMovementEnabled &&
            controlGate != null && !controlGate.InputConsumed &&
            controlGate.Allows(ControlChannels.Move | ControlChannels.Look | ControlChannels.Interact);
        private void HideHints()
        {
            if (hintRoot != null) hintRoot.SetActive(false);
            if (hintText != null) hintText.text = "";
        }
    }
}
