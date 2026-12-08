using System;
using System.Collections;
using System.Collections.Generic;
using ImPossible.Localization;
using ImPossible.Shared;
using ImPossible.Shared.Capture;
using ImPossible.Shared.Dialogue;
using ImPossible.Shared.Interaction;
using ImPossible.Shared.Session;
using ImPossible.CompactDistrict.Q1;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.CompactDistrict
{
    public abstract class DistrictDoorTask : MonoBehaviour
    {
        [Header("Manually assigned player and district session")]
        [SerializeField] protected CompactDistrictTestPlayer player;
        [SerializeField] protected Camera view;
        [SerializeField] protected Q1DeliveryController q1;
        [Header("Manually placed door and recipient (no generated models)")]
        [Tooltip("Your trigger/doorstep location. Its forward direction faces out from the door.")]
        [SerializeField] private Transform doorstepAnchor;
        [SerializeField] private Transform doorHinge;
        [SerializeField] private Vector3 hingeAxis = Vector3.up;
        [SerializeField] protected GameObject recipientVisual;
        [SerializeField] protected GameObject recipientLetter;
        [SerializeField] private Collider doorInteractionCollider;
        [SerializeField] private Collider recipientInteractionCollider;
        [SerializeField] private LayerMask interactionLayers = Physics.DefaultRaycastLayers;
        [Tooltip("Optional camera pose placed by you for the memory image.")]
        [SerializeField] private Transform memoryCameraPose;
        protected PlayerControlGate gate;
        protected PlayerControlGate.Lease lease;
        internal DistrictDoorPresentation presentation;
        protected SubtitlePresenter subtitles;
        protected DialogueSequencePlayer dialogue;
        protected TextMeshProUGUI prompt;
        protected int attempt, generation;
        protected bool configured;
        protected string taskId;
        protected ObjectInspectionPresenter inspection;
        private Camera captureCamera;
        private GameObject memoTemplate;
        private string memoKey, memoExtraKey;
        private TextMeshPro memoText;
        private GameObject supportRoot;
        private bool ownerSuspended;
        private readonly Dictionary<Collider, DistrictDoorTargetKind> interactionTargets = new Dictionary<Collider, DistrictDoorTargetKind>();
        protected bool Inspecting => inspection != null && inspection.IsOpen;
        protected float DoorDistance => Vector3.Distance(player.transform.position, presentation.Anchor.position);
        protected bool CanStart => DistrictDeliverySession.BagEquipped && q1 != null && !q1.IsStoryBusy &&
            player.CursorLocked && !player.InputSuppressed && gate.Allows(ControlChannels.All) && !gate.InputConsumed;
        protected bool Alive(int token) => configured && isActiveAndEnabled && q1 != null && q1.isActiveAndEnabled &&
            token == attempt && generation == GameSessionState.Generation;

        public virtual string BindingIssue => player == null || view == null || q1 == null ||
            doorstepAnchor == null || doorHinge == null || recipientVisual == null || doorInteractionCollider == null ||
            hingeAxis.sqrMagnitude < .001f ? "Assign Player, View, Q1, Doorstep Anchor, Door Hinge, Recipient Visual, Door Interaction Collider and a nonzero Hinge Axis."
                : !doorHinge.gameObject.scene.IsValid() || !recipientVisual.scene.IsValid()
                    ? "Bind placed scene models, not prefab assets."
                    : transform.IsChildOf(recipientVisual.transform) || recipientLetter != null && transform.IsChildOf(recipientLetter.transform)
                        ? "Mount the controller on a separate trigger/controller object, outside the recipient and letter visual hierarchies." : null;

        // Legacy sisters/Marin implementations remain stored but are not current activities.
        protected virtual bool IsActiveDelivery => false;

        protected virtual void Start()
        {
            if (!IsActiveDelivery) return;
            string issue = BindingIssue;
            if (issue != null) { Debug.LogWarning(GetType().Name + " is not bound: " + issue + " No models were generated.", this); return; }
            InitializeTask();
        }

        protected abstract void InitializeTask();

        protected void ConfigureBase(string id)
        {
            gate = player.ControlGate; taskId = id;
            presentation = new DistrictDoorPresentation(doorstepAnchor, doorHinge, recipientVisual, recipientLetter, hingeAxis);
            BindTarget(doorInteractionCollider, DistrictDoorTargetKind.Door);
            BindTarget(recipientInteractionCollider, DistrictDoorTargetKind.Recipient);
            supportRoot = new GameObject(id + " Dialogue And Inspection Support");
            supportRoot.transform.SetParent(transform, false);
            subtitles = supportRoot.AddComponent<SubtitlePresenter>();
            dialogue = supportRoot.AddComponent<DialogueSequencePlayer>(); dialogue.Configure(subtitles);
            inspection = supportRoot.AddComponent<ObjectInspectionPresenter>();
            var captureObject = new GameObject(id + " Memory Camera");
            captureObject.transform.SetParent(supportRoot.transform, false);
            captureCamera = captureObject.AddComponent<Camera>(); captureCamera.enabled = false;
            var canvas = DistrictDeliveryUI.Canvas(supportRoot.transform, id + " Dialogue And Completion", 50);
            subtitles.Bind("npc", Label(canvas.transform, "Subtitle", new Vector2(0, -255), new Vector2(900, 100), 28));
            subtitles.Bind("corner", Label(canvas.transform, "Completion", new Vector2(460, 300), new Vector2(320, 50), 21));
            prompt = Label(canvas.transform, "Interaction", new Vector2(0, -210), new Vector2(500, 45), 20);
            memoTemplate = new GameObject(id + " Memo Template"); memoTemplate.transform.SetParent(supportRoot.transform, false);
            var paper = DistrictDoorPresentation.Primitive(memoTemplate.transform, "Paper", PrimitiveType.Cube,
                Vector3.zero, new Vector3(.82f, .54f, .02f), new Color(.91f, .86f, .72f));
            Destroy(paper.GetComponent<Collider>());
            var textObject = new GameObject("Readable Memo", typeof(TextMeshPro));
            textObject.transform.SetParent(memoTemplate.transform, false);
            textObject.transform.localPosition = new Vector3(0, 0, .018f);
            textObject.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var text = textObject.GetComponent<TextMeshPro>(); text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 2; text.enableAutoSizing = true; text.fontSizeMin = .5f; text.fontSizeMax = 2.5f;
            text.rectTransform.sizeDelta = new Vector2(.70f, .44f); text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.13f, .16f, .19f); memoTemplate.SetActive(false);
            configured = true; generation = GameSessionState.Generation;
            Resume();
        }

        protected Transform SupportRoot => supportRoot.transform;
        protected void BindTarget(Collider collider, DistrictDoorTargetKind kind)
        {
            if (collider == null) return;
            interactionTargets[collider] = kind;
        }

        protected bool ReadyForUpdate()
        {
            if (!IsActiveDelivery || !configured) return false;
            if (CompactDistrictDemoController.BlocksInputFor(this))
            {
                if (prompt != null) prompt.text = string.Empty;
                return false;
            }
            if (q1 == null || !q1.isActiveAndEnabled)
            {
                if (!ownerSuspended) { Cleanup(); ownerSuspended = true; }
                return false;
            }
            if (ownerSuspended) { ownerSuspended = false; Resume(); }
            return true;
        }

        private static TextMeshProUGUI Label(Transform canvas, string name, Vector2 position, Vector2 size, float font)
        {
            var rect = DistrictDeliveryUI.Rect(canvas, name, new Vector2(.5f, .5f), new Vector2(.5f, .5f), size, position);
            var label = DistrictDeliveryUI.Text(rect, name + " Text", font); label.alignment = TextAlignmentOptions.Center; return label;
        }

        protected void Hold(ControlChannels channels, SharedCursorPolicy cursor = SharedCursorPolicy.Preserve)
        { lease?.Dispose(); lease = gate.Acquire(channels, cursor); }
        protected void Release() { lease?.Dispose(); lease = null; }
        protected bool InteractPressed => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && !gate.InputConsumed;
        protected bool Looking(out DistrictDoorTargetKind target)
        {
            if (!player.CursorLocked) { target = default; return false; }
            // Explicitly bound trigger colliders are valid interaction positions too.
            var hits = Physics.RaycastAll(view.transform.position, view.transform.forward, 3f, interactionLayers, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (interactionTargets.TryGetValue(hit.collider, out target)) return true;
                if (!hit.collider.isTrigger) break;
            }
            target = default; return false;
        }
        protected DialogueLine Line(string key, float seconds = 3f, string cue = null, float before = 0, float after = 0.5f)
            => new DialogueLine { textKey = key, displaySeconds = seconds, cueId = cue, beforeSeconds = before, afterSeconds = after };
        protected void Play(DialogueLine[] lines, Action<string> cue, Action done)
        {
            int token = attempt;
            dialogue.Play(lines, "npc", taskId + "-" + token, key => { if (Alive(token)) cue?.Invoke(key); },
                () => { if (Alive(token)) done?.Invoke(); });
        }
        protected bool Capture(string id)
        {
            var hidden = new List<GameObject>();
            if (q1.NavigationRoot != null) hidden.Add(q1.NavigationRoot);
            foreach (var readable in FindObjectsByType<ObjectInspectionPresenter>(FindObjectsSortMode.None))
                if (readable.IsOpen && readable.ActiveProxy != null) hidden.Add(readable.ActiveProxy);
            captureCamera.CopyFrom(view);
            captureCamera.targetTexture = null;
            if (memoryCameraPose != null) captureCamera.transform.SetPositionAndRotation(memoryCameraPose.position, memoryCameraPose.rotation);
            else
            {
                captureCamera.transform.position = presentation.Anchor.position + presentation.Anchor.forward * 2.6f + Vector3.up * 1.45f;
                captureCamera.transform.LookAt(presentation.Anchor.position + Vector3.up * 1.18f);
            }
            captureCamera.fieldOfView = 48;
            captureCamera.enabled = true;
            try { return MemoryCaptureService.Capture(id, captureCamera, hidden, generation) == CaptureResult.Success; }
            finally { captureCamera.enabled = false; }
        }
        protected void CompleteNotice()
        {
            subtitles.Show("corner", taskId, LocalizationManager.Get("OST_" + taskId + "_COMPLETE"));
            subtitles.ClearAfter("corner", taskId, 2f);
        }
        protected IEnumerator Swing(float from, float to, float seconds, int token)
        {
            for (float elapsed = 0; elapsed < seconds && Alive(token); elapsed += Time.deltaTime)
            { presentation.SetAngle(Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, elapsed / seconds))); yield return null; }
            if (Alive(token)) presentation.SetAngle(to);
        }
        protected void OpenMemo(string key, string extraKey, Action closed)
        {
            memoKey = key; memoExtraKey = extraKey;
            Hold(ControlChannels.All);
            inspection.OpenFixed(memoTemplate, view, .6f, 1f, RefreshMemo, () =>
            { memoText = null; memoKey = memoExtraKey = null; if (configured && generation == GameSessionState.Generation) closed?.Invoke(); });
            memoText = inspection.ActiveProxy.GetComponentInChildren<TextMeshPro>(true); RefreshMemo();
        }
        private void RefreshMemo()
        {
            if (memoText != null && memoKey != null) memoText.text = LocalizationManager.Get(memoKey) +
                (string.IsNullOrEmpty(memoExtraKey) ? "" : "\n\n" + LocalizationManager.Get(memoExtraKey));
        }
        protected bool HandleMemoInput()
        {
            if (!Inspecting) return false;
            var keyboard = Keyboard.current; var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame || mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                new InspectionInputAdapter().ConsumeEscape(); gate.ConsumeInput(); inspection.RequestClose();
            }
            return true;
        }

        protected virtual void OnEnable()
        {
            if (!IsActiveDelivery) return;
            GameSessionState.SessionReset += ResetRun;
            LocalizationManager.LanguageChanged += RefreshLanguage;
            if (configured) Resume();
        }
        private void RefreshLanguage(string _) { RefreshMemo(); if (prompt != null) prompt.text = string.Empty; }
        private void ResetRun(int _)
        {
            Cleanup(); generation = GameSessionState.Generation;
            if (configured) Resume();
        }
        protected virtual void Cleanup()
        {
            attempt++; StopAllCoroutines();
            if (dialogue != null) dialogue.Cancel();
            if (inspection != null) inspection.Cancel();
            memoText = null; memoKey = memoExtraKey = null;
            Release();
            if (presentation != null) presentation.Reset();
            if (subtitles != null) subtitles.ClearAll();
            if (prompt != null) prompt.text = string.Empty;
        }
        protected virtual void OnDisable()
        {
            GameSessionState.SessionReset -= ResetRun;
            LocalizationManager.LanguageChanged -= RefreshLanguage; Cleanup();
        }
        protected virtual void OnDestroy()
        {
            if (presentation != null) presentation.Restore();
            if (supportRoot != null) Destroy(supportRoot);
        }
        protected abstract void Resume();
    }
}
