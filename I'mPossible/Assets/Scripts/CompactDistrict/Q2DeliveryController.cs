using System;
using System.Collections;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Localization;
using ImPossible.Shared;
using ImPossible.Shared.Dialogue;
using ImPossible.Shared.Session;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace ImPossible.CompactDistrict
{
    /// <summary>The rose-badge delivery, reception approach and completed return to the default standing point.</summary>
    public sealed class Q2DeliveryController : MonoBehaviour
    {
        [Header("Shared player and district session")]
        [SerializeField] private CompactDistrictTestPlayer player;
        [SerializeField] private Camera view;
        [SerializeField] private Q1DeliveryController q1;
        [SerializeField] private StreetWorldInteractionTags worldInteractionTags;
        [Header("Reception NPC and independent standing point")]
        [FormerlySerializedAs("recipientVisual")]
        [SerializeField, InspectorName("NPC")] private GameObject npcHotelOwner;
        [Tooltip("Assign an enabled scene Collider at reception, such as the desk or the NPC. Trigger colliders are supported.")]
        [FormerlySerializedAs("recipientInteractionCollider")]
        [SerializeField, InspectorName("NPC Interaction Collider")] private Collider npcInteractionCollider;
        [SerializeField, InspectorName("NPC Standing Point")] private Transform npcStandingPoint;
        [Tooltip("Optional. At startup, resolves the assigned NPC's motion component, or adds one if none exists. A valid explicit binding takes priority.")]
        [SerializeField, InspectorName("NPC Motion")] private NpcInteractionAnimation actorMotion;
        [SerializeField] private LayerMask interactionLayers = Physics.DefaultRaycastLayers;
        [SerializeField, Min(.5f)] private float interactionDistance = 3f;
        [Header("Single letter model and rose badge")]
        [SerializeField] private GameObject recipientLetter;
        [Tooltip("Letter position offset in metres in the right palm frame: X across the palm, Y away from the palm (negative brings the letter closer), Z toward the fingertips. Updates during Play.")]
        [SerializeField] private Vector3 letterPalmOffset = new Vector3(0f, -.02f, 0f);
        [SerializeField] private GameObject badge;
        [Tooltip("Position offset in metres in the palm frame: X across the palm, Y away from the palm (negative lowers it), Z toward the fingertips. Updates during Play.")]
        [SerializeField] private Vector3 badgePalmOffset = new Vector3(0f, -.04f, 0f);
        [Header("Coordinated player and NPC approach")]
        [Tooltip("Player root/capsule-centre pose in front of Q2ReturnApproach, including standing height.")]
        [SerializeField] private Transform playerConversationPoint;
        [SerializeField, Range(.2f, 1.2f)] private float npcApproachWalkSpeed = .95f;
        [SerializeField, Range(.1f, .35f)] private float npcApproachStepAdvance = .28f;
        [Header("NPC conversation and return")]
        [FormerlySerializedAs("hotelReturnApproach")]
        [SerializeField] private Transform npcConversationPoint;
        [FormerlySerializedAs("departureDelay")]
        [SerializeField, Min(0f)] private float returnDelay = 2f;
        [Header("NPC dialogue audio")]
        [SerializeField] private AudioSource npcVoiceSource;
        [Header("Story reading time")]
        [SerializeField, Min(.01f)] private float secondsPerCharacter = .065f;
        [SerializeField, Min(3f)] private float maximumLineSeconds = 15f;
        [SerializeField] private float[] lineSeconds = new float[13];

        private enum Stage { Pending, Story, Complete, Returning, Returned }
        private Stage stage;
        private readonly NpcInteractionAnimation.Settings motionSettings =
            new NpcInteractionAnimation.Settings { facePlayerAfterEntrance = false };
        private PlayerControlGate gate;
        private PlayerControlGate.Lease lease;
        private SubtitlePresenter subtitles;
        private DialogueSequencePlayer dialogue;
        private DialogueSequencePlayer.AdvanceInput npcAdvanceInput;
        private TextMeshProUGUI prompt;
        private GameObject supportRoot;
        private bool configured, ownerSuspended;
        private int attempt, generation;
        private string reportedIssue;
        private const string TaskId = "ROSE_BADGE";
        private bool returnedToStand;
        private string activeOpeningKey;
        private bool followingRecipient;
        private DistrictConversationPanel conversationPanel;
        public bool IsStoryBusy => configured && stage == Stage.Story;

        public string BindingIssue
        {
            get
            {
                if (player == null) return "Player is missing.";
                if (view == null) return "View is missing.";
                if (q1 == null) return "Q1 is missing.";
                if (npcHotelOwner == null) return "NPC is missing.";
                if (!npcHotelOwner.scene.IsValid() || !npcHotelOwner.activeInHierarchy)
                    return "NPC must be an active scene instance.";
                if (npcInteractionCollider == null) return "NPC Interaction Collider is missing.";
                if (!npcInteractionCollider.gameObject.scene.IsValid() || !npcInteractionCollider.gameObject.scene.isLoaded ||
                    !npcInteractionCollider.enabled || !npcInteractionCollider.gameObject.activeInHierarchy)
                    return "NPC Interaction Collider must be an enabled scene Collider at reception.";
                if ((interactionLayers.value & (1 << npcInteractionCollider.gameObject.layer)) == 0)
                    return "Interaction Layers must include the NPC Collider's layer.";
                if (npcStandingPoint == null) return "NPC Standing Point is missing.";
                if (!npcStandingPoint.gameObject.scene.IsValid() || npcStandingPoint.IsChildOf(npcHotelOwner.transform) ||
                    Vector3.Dot(npcStandingPoint.up, Vector3.up) < .98f)
                    return "NPC Standing Point must be an upright scene Transform outside the NPC hierarchy.";
                if (npcConversationPoint == null) return "NPC Conversation Point is missing; assign Q2ReturnApproach.";
                if (!npcConversationPoint.gameObject.scene.IsValid() || npcConversationPoint.IsChildOf(npcHotelOwner.transform))
                    return "NPC Conversation Point must be an independent scene Transform.";
                if (playerConversationPoint == null) return "Player Conversation Point is missing; assign Q2PlayerStandingPoint.";
                if (!playerConversationPoint.gameObject.scene.IsValid() || playerConversationPoint.IsChildOf(player.transform) ||
                    playerConversationPoint.IsChildOf(npcHotelOwner.transform))
                    return "Player Conversation Point must be an independent scene Transform outside the player and NPC.";
                if (recipientLetter == null) return "Recipient Letter is missing.";
                if (badge == null) return "Badge is missing.";
                if (!recipientLetter.scene.IsValid() || !badge.scene.IsValid())
                    return "Recipient Letter and Badge must be scene objects.";
                if (recipientLetter == badge || npcHotelOwner.transform.IsChildOf(recipientLetter.transform) ||
                    npcHotelOwner.transform.IsChildOf(badge.transform) || recipientLetter.transform.IsChildOf(badge.transform))
                    return "Letter and Badge must be separate props, outside the NPC root's ancestors.";
                if (transform.IsChildOf(npcHotelOwner.transform) || transform.IsChildOf(recipientLetter.transform) ||
                    transform.IsChildOf(badge.transform))
                    return "Mount Q2 on an independent controller object outside the NPC and prop hierarchies.";
                if (actorMotion == null || !actorMotion.isActiveAndEnabled ||
                    !actorMotion.transform.IsChildOf(npcHotelOwner.transform))
                    return "Assign NPC Motion using the reception NPC's enabled NpcInteractionAnimation.";
                return null;
            }
        }

        private void Start()
        {
            ResolveConversationBindings();
            ResolveNpcMotionBinding();
            string issue = BindingIssue;
            if (issue != null) { Debug.LogWarning("ROSE_BADGE: " + issue, this); return; }
            npcHotelOwner.transform.SetPositionAndRotation(npcStandingPoint.position, npcStandingPoint.rotation);
            if (!actorMotion.Configure(this, player.transform, recipientLetter, null, null, motionSettings)) return;
            actorMotion.SetBadgePalmOffset(badgePalmOffset);
            actorMotion.SetLetterPalmOffset(letterPalmOffset);
            gate = player.ControlGate;
            BuildSupport();
            configured = true;
            Resume();
        }

        private void BuildSupport()
        {
            supportRoot = new GameObject("ROSE_BADGE Dialogue Support");
            supportRoot.transform.SetParent(transform, false);
            subtitles = supportRoot.AddComponent<SubtitlePresenter>();
            dialogue = supportRoot.AddComponent<DialogueSequencePlayer>();
            dialogue.Configure(subtitles, npcVoiceSource);
            npcAdvanceInput = new DialogueSequencePlayer.AdvanceInput(gate, CanAdvanceNpcDialogue, buttonOnly: true);
            var canvas = DistrictDeliveryUI.Canvas(supportRoot.transform, "ROSE_BADGE Dialogue And Completion", 50);
            conversationPanel = q1.ConversationPanel;
            if (conversationPanel != null && conversationPanel.IsConfigured)
                dialogue.ConfigureConversationText(value => conversationPanel.SetText(dialogue, value));
            subtitles.Bind("corner", Label(canvas.transform, "Completion", new Vector2(460, 300), new Vector2(320, 50), 21));
            prompt = Label(canvas.transform, "Interaction", new Vector2(0, -210), new Vector2(500, 45), 20);
            if (player != null && player.GetComponent<DistrictInteractionReticle>() != null)
                DistrictFirstPersonStyle.ApplyPrompt(prompt, prompt.transform.parent as RectTransform);
        }

        private static TextMeshProUGUI Label(Transform parent, string name, Vector2 position, Vector2 size, float font)
        {
            var rect = DistrictDeliveryUI.Rect(parent, name, new Vector2(.5f, .5f), new Vector2(.5f, .5f), size, position);
            var text = DistrictDeliveryUI.Text(rect, name + " Text", font);
            text.alignment = TextAlignmentOptions.Center;
            return text;
        }

        private bool Completed => DistrictDeliverySession.Get(DistrictDeliverySession.RoseBadgeComplete);
        private Vector3 ConversationPosition => npcConversationPoint != null ? npcConversationPoint.position : npcStandingPoint.position;
        private Quaternion ConversationRotation
        {
            get
            {
                Vector3 direction = Vector3.ProjectOnPlane(player.transform.position - ConversationPosition, Vector3.up);
                return direction.sqrMagnitude > .01f ? Quaternion.LookRotation(direction, Vector3.up) : npcStandingPoint.rotation;
            }
        }
        private bool Alive(int token) => configured && isActiveAndEnabled && q1 != null && q1.isActiveAndEnabled &&
            token == attempt && generation == GameSessionState.Generation;
        private bool AttemptValid(int token) => Alive(token) &&
            npcHotelOwner != null && npcHotelOwner.activeInHierarchy && npcStandingPoint != null &&
            (stage != Stage.Story || actorMotion != null && actorMotion.IsControlling);

        private bool CanAdvanceNpcDialogue() => stage == Stage.Story && AttemptValid(attempt) &&
            player != null && !player.InputSuppressed && lease != null &&
            !CompactDistrictDemoController.BlocksInputFor(this) &&
            !q1.IsStoryBusy && gate != null && !gate.HasBlockingOwnerExcept(lease, ControlChannels.All);

        private void Resume()
        {
            generation = GameSessionState.Generation;
            ownerSuspended = false;
            if (Completed)
            {
                if (returnedToStand)
                {
                    RestoreAtStandingPoint();
                    return;
                }
                npcHotelOwner.SetActive(true);
                stage = Stage.Complete;
                if (actorMotion.BeginStationary(ConversationPosition, ConversationRotation, badge))
                {
                    actorMotion.RestoreStationaryDelivery();
                    StartCoroutine(ReturnToStandingPoint(++attempt));
                }
            }
            else
            {
                returnedToStand = false;
                npcHotelOwner.SetActive(true);
                stage = Stage.Pending;
                recipientLetter.SetActive(false);
                badge.SetActive(false);
                actorMotion.BeginStationaryIdle(npcStandingPoint.position, npcStandingPoint.rotation);
            }
        }

        private void Update()
        {
            if (!configured) return;
            actorMotion?.SetBadgePalmOffset(badgePalmOffset);
            actorMotion?.SetLetterPalmOffset(letterPalmOffset);
            prompt.text = string.Empty;
            if (CompactDistrictDemoController.BlocksInputFor(this)) return;
            if (q1 == null || !q1.isActiveAndEnabled)
            {
                if (!ownerSuspended)
                {
                    Cleanup();
                    actorMotion.BeginStationaryIdle(npcStandingPoint.position, npcStandingPoint.rotation);
                    ownerSuspended = true;
                }
                return;
            }
            if (ownerSuspended) Resume();
            if (stage == Stage.Complete ||
                stage == Stage.Returning || stage == Stage.Returned) return;
            if (stage == Stage.Story && !AttemptValid(attempt))
            { CancelDelivery(); return; }
            if (stage != Stage.Pending || !DistrictDeliverySession.BagEquipped || q1.IsStoryBusy ||
                !player.CursorLocked || player.InputSuppressed || !gate.Allows(ControlChannels.All) || gate.InputConsumed) return;
            string issue = BindingIssue;
            if (issue != null)
            {
                if (reportedIssue != issue) Debug.LogWarning("ROSE_BADGE: " + issue, this);
                reportedIssue = issue;
                return;
            }
            if (worldInteractionTags != null) return;
            if (conversationPanel == null || !conversationPanel.IsConfigured || !LookingAtRecipient()) return;
            prompt.text = LocalizationManager.Get("q1.prompt.talk");
            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
            gate.ConsumeInput();
            BeginWorldInteraction();
        }

        internal bool TryGetWorldInteraction(out Collider collider, out float range, out int layers)
        {
            collider = npcInteractionCollider;
            range = interactionDistance;
            layers = interactionLayers.value;
            if (!configured || !isActiveAndEnabled || ownerSuspended ||
                q1 == null || !q1.isActiveAndEnabled || q1.IsStoryBusy ||
                CompactDistrictDemoController.BlocksInputFor(this) ||
                stage != Stage.Pending || !DistrictDeliverySession.BagEquipped ||
                player == null || !player.CursorLocked || player.InputSuppressed ||
                gate == null || !gate.Allows(ControlChannels.All) || gate.InputConsumed ||
                conversationPanel == null || !conversationPanel.IsConfigured) return false;
            string issue = BindingIssue;
            if (issue != null)
            {
                if (reportedIssue != issue) Debug.LogWarning("ROSE_BADGE: " + issue, this);
                reportedIssue = issue;
                return false;
            }
            return true;
        }

        internal void BeginWorldInteraction()
        {
            generation = GameSessionState.Generation;
            int token = ++attempt;
            StartStory(token);
        }

        private void LateUpdate()
        {
            bool active = CanAdvanceNpcDialogue();
            conversationPanel?.Refresh(dialogue, active);
            if (!active) return;
            Vector3 target = !followingRecipient ? npcStandingPoint.position :
                actorMotion.IsApproaching ? npcHotelOwner.transform.position : ConversationPosition;
            player.AimConversationAt(target + Vector3.up * 1.45f);
        }

        private bool LookingAtRecipient()
        {
            var hits = Physics.RaycastAll(view.transform.position, view.transform.forward, interactionDistance,
                interactionLayers, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(player.transform)) continue;
                if (hit.collider == npcInteractionCollider) return true;
                if (!hit.collider.isTrigger) return false;
            }
            return false;
        }

        private void StartStory(int token)
        {
            if (!AttemptValid(token)) { CancelDelivery(); return; }
            lease = gate.Acquire(ControlChannels.All);
            if (!actorMotion.BeginStationary(npcStandingPoint.position, npcStandingPoint.rotation, badge))
            { CancelDelivery(); return; }
            stage = Stage.Story;
            StartCoroutine(Deliver(token));
        }

        private IEnumerator Deliver(int token)
        {
            float positioningDeadline = CompactDistrictDemoController.ActiveRealtimeFor(this) + 6f;
            while (AttemptValid(token))
            {
                if (!CompactDistrictDemoController.BlocksInputFor(this) &&
                    !gate.HasBlockingOwnerExcept(lease, ControlChannels.All))
                {
                    if (playerConversationPoint != null && player.StepToConversationPoint(playerConversationPoint)) break;
                    if (playerConversationPoint == null || CompactDistrictDemoController.ActiveRealtimeFor(this) >= positioningDeadline)
                    {
                        Debug.LogWarning("ROSE_BADGE could not reach the player standing point.", this);
                        CancelDelivery();
                        yield break;
                    }
                }
                yield return null;
            }
            if (!AttemptValid(token)) yield break;
            bool finished = false;
            dialogue.Play(new[] { StoryLine(0, null) }, "npc", TaskId + "-" + token,
                cue => { if (AttemptValid(token)) actorMotion.ApplyCue(cue); }, () => finished = true,
                advance: npcAdvanceInput);
            while (!finished)
            {
                if (!AttemptValid(token) || !dialogue.IsPlaying) { CancelDelivery(); yield break; }
                yield return null;
            }
            yield return PlayOpeningBeats(token);
            if (!AttemptValid(token)) yield break;
            var lines = new[]
            {
                StoryLine(3, "rose-4"),
                StoryLine(4, "rose-5"),
                StoryLine(5, "rose-6"),
                StoryLine(7, "rose-8"),
                StoryLine(8, "rose-9"),
                StoryLine(9, "rose-10"),
                StoryLine(10, "rose-11"),
                StoryLine(12, "rose-13")
            };
            finished = false;
            dialogue.Play(lines, "npc", TaskId + "-" + token,
                cue => { if (AttemptValid(token)) ApplyStoryCue(cue); }, () => finished = true,
                advance: npcAdvanceInput);
            while (!finished)
            {
                if (!AttemptValid(token) || !dialogue.IsPlaying) { CancelDelivery(); yield break; }
                yield return null;
            }
            float deadline = CompactDistrictDemoController.ActiveRealtimeFor(this) + 5f;
            while (!actorMotion.IsFinalStable || !actorMotion.HasTakenBadge)
            {
                if (!AttemptValid(token) || CompactDistrictDemoController.ActiveRealtimeFor(this) > deadline)
                { CancelDelivery(); yield break; }
                yield return null;
            }
            if (!AttemptValid(token) || !recipientLetter.activeInHierarchy || !badge.activeInHierarchy)
            { CancelDelivery(); yield break; }
            stage = Stage.Complete;
            if (!Completed)
            {
                DistrictDeliverySession.Set(DistrictDeliverySession.RoseBadgeComplete, true);
            }
            Release();
            if (Alive(token)) q1.BeginDeliverySuccess(this, () =>
            {
                if (Alive(token)) StartCoroutine(ReturnToStandingPoint(token));
            });
        }

        private IEnumerator PlayOpeningBeats(int token)
        {
            ShowOpeningBeat("DLG_ROSE_BADGE_02");
            if (!actorMotion.BeginStationaryApproach(npcConversationPoint.position, npcApproachWalkSpeed, npcApproachStepAdvance))
            { CancelDelivery(); yield break; }
            followingRecipient = true;
            yield return WaitForOpeningMotion(token, () => !actorMotion.IsApproaching,
                actorMotion.ApproachTimeoutSeconds, requireNext: false);
            if (!AttemptValid(token)) yield break;
            actorMotion.ApplyCue("receive-letter");
            yield return WaitForOpeningMotion(token, () => actorMotion.HasReceivedLetter, 8f);
            if (!AttemptValid(token)) yield break;

            ShowOpeningBeat("DLG_ROSE_BADGE_02_BADGE");
            actorMotion.TakeBadge();
            actorMotion.ApplyCue("recognise");
            yield return WaitForOpeningMotion(token, () => actorMotion.HasTakenBadge, 8f);
            if (!AttemptValid(token)) yield break;

            ShowOpeningBeat("DLG_ROSE_BADGE_02_SURPRISE");
            yield return WaitForOpeningMotion(token, () => true, 0f);
            if (AttemptValid(token)) ClearOpeningBeat();
        }

        private IEnumerator WaitForOpeningMotion(int token, Func<bool> ready, float timeoutSeconds,
            bool requireNext = true)
        {
            float deadline = CompactDistrictDemoController.ActiveRealtimeFor(this) + timeoutSeconds;
            while (AttemptValid(token))
            {
                if (!CompactDistrictDemoController.BlocksInputFor(this))
                {
                    bool motionReady = ready();
                    if (motionReady && (!requireNext || dialogue.AdvanceRequested)) yield break;
                    if (!motionReady && CompactDistrictDemoController.ActiveRealtimeFor(this) > deadline)
                    {
                        CancelDelivery();
                        yield break;
                    }
                }
                yield return null;
            }
        }


        private void ShowOpeningBeat(string key)
        {
            dialogue.BeginExternalBeat(npcAdvanceInput,
                Resources.Load<AudioClip>("Sounds/NPCDialogue/" + key));
            activeOpeningKey = key;
            conversationPanel.SetText(dialogue, LocalizationManager.Get(key));
        }

        private void ClearOpeningBeat()
        {
            if (dialogue != null) dialogue.EndExternalBeat();
            if (activeOpeningKey != null) conversationPanel?.SetText(dialogue, string.Empty);
            activeOpeningKey = null;
        }

        private void ResolveNpcMotionBinding()
        {
            if (npcHotelOwner == null || !npcHotelOwner.scene.IsValid()) return;
            if (actorMotion != null && actorMotion.isActiveAndEnabled &&
                actorMotion.transform.IsChildOf(npcHotelOwner.transform)) return;

            // Only search the explicitly assigned NPC. Old models may remain in the scene
            // with the same name, and must never supply this actor's motion component.
            NpcInteractionAnimation[] motions = npcHotelOwner.GetComponentsInChildren<NpcInteractionAnimation>(true);
            actorMotion = null;
            foreach (NpcInteractionAnimation motion in motions)
            {
                if (!motion.isActiveAndEnabled) continue;
                if (actorMotion != null)
                {
                    actorMotion = null;
                    Debug.LogWarning("ROSE_BADGE: Multiple enabled NPC motion components exist under the assigned NPC. " +
                        "Assign NPC Motion explicitly to select the intended rig.", this);
                    return;
                }
                actorMotion = motion;
            }
            // Preserve intentionally disabled components; only create a missing runtime driver.
            if (motions.Length == 0) actorMotion = npcHotelOwner.AddComponent<NpcInteractionAnimation>();
        }

        private void ResolveConversationBindings()
        {
            Transform anchors = npcStandingPoint != null ? npcStandingPoint.parent : null;
            if (anchors == null) return;
            if (npcConversationPoint == null) npcConversationPoint = anchors.Find("Q2ReturnApproach");
            if (playerConversationPoint == null) playerConversationPoint = anchors.Find("Q2PlayerStandingPoint");
        }

        private bool ReturnAlive(int token) => Alive(token) && Completed &&
            (stage == Stage.Complete || stage == Stage.Returning || stage == Stage.Returned);

        private IEnumerator WaitForReturn(float seconds, int token)
        {
            float until = CompactDistrictDemoController.ActiveRealtimeFor(this) + Mathf.Max(0f, seconds);
            while (ReturnAlive(token) && (CompactDistrictDemoController.PausedFor(this) ||
                CompactDistrictDemoController.ActiveRealtimeFor(this) < until))
                yield return null;
        }

        private IEnumerator WaitForStandWalk(int token)
        {
            float until = CompactDistrictDemoController.ActiveRealtimeFor(this) + actorMotion.ReturnTimeoutSeconds;
            while (ReturnAlive(token) && (CompactDistrictDemoController.PausedFor(this) ||
                actorMotion.IsControlling && !actorMotion.HasFinishedWalk &&
                CompactDistrictDemoController.ActiveRealtimeFor(this) < until))
                yield return null;
        }

        private IEnumerator ReturnToStandingPoint(int token)
        {
            yield return null;
            if (npcStandingPoint == null)
            {
                Debug.LogWarning("ROSE_BADGE return: NPC Standing Point is missing; delivery remains complete.", this);
                yield break;
            }
            yield return WaitForReturn(returnDelay, token);
            if (!ReturnAlive(token)) yield break;
            stage = Stage.Returning;
            actorMotion.PrepareStationaryReturn();
            yield return WaitForReturn(.65f, token);
            if (!ReturnAlive(token)) yield break;
            Vector3 midway = Vector3.Lerp(npcHotelOwner.transform.position, npcStandingPoint.position, .5f);
            if (!actorMotion.BeginStationaryWalk(midway, npcStandingPoint.position, npcStandingPoint.rotation))
            { FailReturnToStand("could not begin walking to NPC Standing Point"); yield break; }
            yield return WaitForStandWalk(token);
            if (!ReturnAlive(token)) yield break;
            if (!actorMotion.HasFinishedWalk)
            { FailReturnToStand("the return walk was interrupted or timed out"); yield break; }
            returnedToStand = true;
            stage = Stage.Returned;
        }

        private void RestoreAtStandingPoint()
        {
            if (npcHotelOwner == null || npcStandingPoint == null) return;
            npcHotelOwner.SetActive(true);
            if (actorMotion.BeginStationary(npcStandingPoint.position, npcStandingPoint.rotation, badge))
                actorMotion.RestoreStationaryDelivery(carryClose: true);
            returnedToStand = true;
            stage = Stage.Returned;
        }

        private void FailReturnToStand(string reason)
        {
            Debug.LogWarning("ROSE_BADGE return to standing point: " + reason +
                ". Delivery remains complete; restoring the standing pose.", this);
            RestoreAtStandingPoint();
        }

        private DialogueLine StoryLine(int index, string cue)
        {
            string key = "DLG_ROSE_BADGE_" + (index + 1).ToString("00");
            string text = LocalizationManager.Get(key);
            int nameEnd = text.IndexOf("</color>: ", StringComparison.Ordinal);
            if (nameEnd >= 0) text = text.Substring(nameEnd + 10);
            float seconds = lineSeconds != null && index < lineSeconds.Length && lineSeconds[index] > 0f ?
                lineSeconds[index] :
                Mathf.Clamp(text.Length * secondsPerCharacter, 3f, maximumLineSeconds);
            return new DialogueLine { textKey = key,
                voiceover = Resources.Load<AudioClip>("Sounds/NPCDialogue/" + key),
                displaySeconds = seconds, cueId = cue, afterSeconds = index == 12 ? 0f : .5f };
        }

        private void ApplyStoryCue(string cue)
        {
            switch (cue)
            {
                case "rose-4": case "rose-6": actorMotion.ApplyCue("recall"); break;
                case "rose-5": case "rose-8": case "rose-9": case "rose-10": case "rose-11":
                    actorMotion.ApplyCue("look-envelope"); break;
                case "rose-12": actorMotion.ApplyCue("relief"); break;
                case "rose-13": actorMotion.ApplyCue("final-hold"); break;
            }
        }

        private void Release()
        {
            conversationPanel?.Hide(dialogue);
            if (lease != null) gate.ConsumeInput();
            lease?.Dispose();
            lease = null;
        }
        private void CancelDelivery() { Cleanup(); if (configured && isActiveAndEnabled) Resume(); }
        private void Cleanup()
        {
            if (q1 != null) q1.CancelDeliverySuccess(this);
            attempt++;
            StopAllCoroutines();
            followingRecipient = false;
            ClearOpeningBeat();
            if (dialogue != null) dialogue.Cancel();
            actorMotion?.Release();
            if (configured)
            {
                if (recipientLetter != null) recipientLetter.SetActive(false);
                if (badge != null) badge.SetActive(false);
                if (npcHotelOwner != null) npcHotelOwner.SetActive(true);
            }
            Release();
            if (subtitles != null) subtitles.ClearAll();
            if (prompt != null) prompt.text = string.Empty;
            stage = Stage.Pending;
        }
        private void OnEnable()
        {
            GameSessionState.SessionReset += ResetRun;
            LocalizationManager.LanguageChanged += LanguageChanged;
            if (configured) Resume();
        }
        private void ResetRun(int _) { Cleanup(); if (configured) Resume(); }
        private void LanguageChanged(string _)
        {
            if (prompt != null) prompt.text = string.Empty;
            if (activeOpeningKey != null)
                conversationPanel?.SetText(dialogue, LocalizationManager.Get(activeOpeningKey));
        }
        private void OnDisable()
        {
            GameSessionState.SessionReset -= ResetRun;
            LocalizationManager.LanguageChanged -= LanguageChanged;
            Cleanup();
        }
        private void OnDestroy() { if (supportRoot != null) Destroy(supportRoot); }
    }
}
