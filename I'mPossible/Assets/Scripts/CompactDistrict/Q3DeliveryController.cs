using System.Collections;
using ImPossible.Localization;
using ImPossible.Shared;
using ImPossible.Shared.Capture;
using ImPossible.Shared.Session;
using ImPossible.CompactDistrict.Q1;
using UnityEngine;

namespace ImPossible.CompactDistrict
{
    public sealed class Q3DeliveryController : DistrictDoorTask
    {
        private enum Stage { Pending, Memo, Opening, Talking, CapturePending, RefusalClosing, AwaitingBag, Rereading, Gap, Recover, Complete }
        private Stage stage;
        [Header("Manually assigned Q3 held letter, satchel and note")]
        [SerializeField] private GameObject handLetter;
        [SerializeField] private GameObject bag;
        [SerializeField] private GameObject bagMemo;
        [SerializeField] private Collider bagInteractionCollider;
        [SerializeField] private Collider memoInteractionCollider;
        private bool propsInitialized, handWasActive, bagWasActive, memoWasActive;
        private bool captured;

        public override string BindingIssue
        {
            get
            {
                if (base.BindingIssue != null) return base.BindingIssue;
                if (handLetter == null || bag == null || bagMemo == null || bagInteractionCollider == null || memoInteractionCollider == null)
                    return "Assign Hand Letter, Bag, Bag Memo, Bag Interaction Collider and Memo Interaction Collider using your Q3 props.";
                if (!handLetter.scene.IsValid() || !bag.scene.IsValid() || !bagMemo.scene.IsValid())
                    return "Bind placed scene props, not prefab assets.";
                if (!bagInteractionCollider.transform.IsChildOf(bag.transform) || !memoInteractionCollider.transform.IsChildOf(bagMemo.transform))
                    return "Bag and memo colliders must belong to their respective prop hierarchies.";
                if (transform.IsChildOf(handLetter.transform) || transform.IsChildOf(bag.transform) || transform.IsChildOf(bagMemo.transform))
                    return "Keep the controller outside the held letter, satchel and memo visual hierarchies.";
                return null;
            }
        }

        protected override void InitializeTask()
        {
            handWasActive = handLetter.activeSelf; bagWasActive = bag.activeSelf; memoWasActive = bagMemo.activeSelf;
            propsInitialized = true;
            handLetter.SetActive(false); bag.SetActive(false); bagMemo.SetActive(false);
            ConfigureBase("Q3");
            BindTarget(bagInteractionCollider, DistrictDoorTargetKind.Bag);
            BindTarget(memoInteractionCollider, DistrictDoorTargetKind.Memo);
        }

        protected override void Resume()
        {
            generation = GameSessionState.Generation; captured = MemoryCaptureService.TryGet(MemoryCaptureService.Q3, out _);
            if (DistrictDeliverySession.Get(DistrictDeliverySession.Q3DoorSettled)) stage = Stage.Complete;
            else if (DistrictDeliverySession.Get(DistrictDeliverySession.Q3Complete)) stage = Stage.Recover;
            else
            {
                stage = Stage.Pending;
                if (DistrictDeliverySession.Get(DistrictDeliverySession.LettersIssued))
                    DistrictDeliverySession.Set(DistrictDeliverySession.MarinLetterInBag, true);
            }
        }

        private void Update()
        {
            if (!ReadyForUpdate()) return;
            prompt.text = string.Empty;
            if (HandleMemoInput()) return;
            if (stage == Stage.Recover && CanStart)
            {
                attempt++; Hold(ControlChannels.Move | ControlChannels.Interact);
                if (DistrictDeliverySession.Get(DistrictDeliverySession.Q3LetterReturned)) StartGap(); else AwaitBag();
                return;
            }
            if (stage == Stage.CapturePending)
            {
                if (InteractPressed) RetryCapture();
                return;
            }
            if (stage == Stage.Pending)
            {
                if (!CanStart || !Looking(out var doorTarget) || doorTarget != DistrictDoorTargetKind.Door) return;
                prompt.text = LocalizationManager.Get("q1.prompt.knock");
                if (InteractPressed) { gate.ConsumeInput(); BeginDoor(); }
                return;
            }
            if (stage != Stage.AwaitingBag || !Looking(out var target)) return;
            bool memo = target == DistrictDoorTargetKind.Memo;
            if (!memo && target != DistrictDoorTargetKind.Bag) return;
            prompt.text = LocalizationManager.Get(memo ? "q1.prompt.inspect" : "district.prompt.return_bag");
            if (!InteractPressed) return;
            gate.ConsumeInput();
            if (memo)
            {
                stage = Stage.Rereading;
                OpenMemo("OST_Q3_MEMO", "OST_Q3_MEMO_b", () =>
                {
                    DistrictDeliverySession.Set("FLAG_Q3_REREAD_MEMO", true);
                    AwaitBag();
                });
            }
            else ReturnLetter();
        }

        private void BeginDoor()
        {
            attempt++; generation = GameSessionState.Generation;
            if (!DistrictDeliverySession.Get("FLAG_S06_READ_MEMO_3"))
            {
                stage = Stage.Memo;
                OpenMemo("OST_Q3_MEMO", "OST_Q3_MEMO_b", () =>
                { DistrictDeliverySession.Set("FLAG_S06_READ_MEMO_3", true); StartOpening(); });
            }
            else StartOpening();
        }
        private void StartOpening()
        {
            stage = Stage.Opening; Hold(ControlChannels.Move | ControlChannels.Interact);
            DistrictDeliverySession.Set(DistrictDeliverySession.MarinLetterInBag, false);
            handLetter.SetActive(true);
            StartCoroutine(OpenDoor(attempt));
        }
        private IEnumerator OpenDoor(int token)
        {
            presentation.Actor.SetActive(true);
            yield return Swing(0, 78, .45f, token);
            if (!Alive(token)) yield break;
            stage = Stage.Talking;
            Play(new[] {
                Line("DLG_Q3_01", 2f), Line("DLG_Q3_02", 2.5f), Line("DLG_Q3_03", 2f),
                Line("DLG_Q3_04", 2.5f), Line("DLG_Q3_05", 2f), Line("DLG_Q3_06", 3f),
                Line("DLG_Q3_07", 3f), Line("DLG_Q3_08", 5f), Line("DLG_Q3_09", 6f, "memory"),
                Line("DLG_Q3_10", 2.5f, after: 0)
            }, cue => { if (cue == "memory") StartCoroutine(CaptureMemoryMidLine(attempt)); }, FinishRefusal);
        }
        private IEnumerator CaptureMemoryMidLine(int token)
        {
            yield return new WaitForSeconds(3f);
            if (Alive(token) && stage == Stage.Talking) captured = Capture(MemoryCaptureService.Q3);
        }
        private void FinishRefusal()
        {
            if (!captured)
            {
                stage = Stage.CapturePending;
                Debug.LogError("Q3 memory capture failed; refusal remains pending. Restore the world camera and use RetryCapture (or E).", this);
                return;
            }
            stage = Stage.RefusalClosing; StartCoroutine(CloseRefusal(attempt));
        }
        [ContextMenu("Retry Pending Refusal Capture")]
        public void RetryCapture()
        { if (stage == Stage.CapturePending) { captured = Capture(MemoryCaptureService.Q3); FinishRefusal(); } }
        private IEnumerator CloseRefusal(int token)
        {
            yield return Swing(78, 0, .45f, token);
            if (!Alive(token)) yield break;
            presentation.Actor.SetActive(false);
            yield return new WaitForSeconds(1);
            if (!Alive(token)) yield break;
            DistrictDeliverySession.Set(DistrictDeliverySession.Q3Complete, true);
            CompleteNotice(); AwaitBag();
        }
        private void AwaitBag()
        {
            stage = Stage.AwaitingBag;
            handLetter.SetActive(true); bag.SetActive(true); bagMemo.SetActive(true);
            Hold(ControlChannels.Move | ControlChannels.Interact);
        }
        private void ReturnLetter()
        {
            if (stage != Stage.AwaitingBag || !DistrictDeliverySession.Get(DistrictDeliverySession.Q3Complete)) return;
            handLetter.SetActive(false); bag.SetActive(false); bagMemo.SetActive(false);
            DistrictDeliverySession.Set(DistrictDeliverySession.MarinLetterInBag, true);
            DistrictDeliverySession.Set(DistrictDeliverySession.Q3LetterReturned, true);
            StartGap();
        }
        private void StartGap()
        {
            stage = Stage.Gap;
            // Free walking/looking after the physical return, while the final line owns world interaction.
            Hold(ControlChannels.Interact);
            StartCoroutine(Gap(attempt));
        }
        private IEnumerator Gap(int token)
        {
            if (!DistrictDeliverySession.Get("FLAG_Q3_GAP_LINE_STARTED"))
            {
                yield return new WaitForSeconds(2);
                if (!Alive(token)) yield break;
                yield return Swing(0, 15, .3f, token);
                if (!Alive(token)) yield break;
                DistrictDeliverySession.Set("FLAG_Q3_GAP_LINE_STARTED", true);
                bool finished = false;
                Play(new[] { Line("DLG_Q3_11", 2.5f, after: 0) }, null, () => finished = true);
                while (!finished && Alive(token)) yield return null;
                if (!Alive(token)) yield break;
            }
            yield return Swing(15, 0, .45f, token);
            if (!Alive(token)) yield break;
            DistrictDeliverySession.Set(DistrictDeliverySession.Q3DoorSettled, true);
            stage = Stage.Complete; Release();
        }

        protected override void Cleanup()
        {
            bool incomplete = configured && !DistrictDeliverySession.Get(DistrictDeliverySession.Q3Complete);
            base.Cleanup();
            if (incomplete && DistrictDeliverySession.Get(DistrictDeliverySession.LettersIssued))
            {
                DistrictDeliverySession.Set(DistrictDeliverySession.MarinLetterInBag, true);
                MemoryCaptureService.Remove(MemoryCaptureService.Q3);
            }
            if (propsInitialized)
            {
                handLetter.SetActive(false); bag.SetActive(false); bagMemo.SetActive(false);
            }
            stage = Stage.Pending;
        }
        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (!propsInitialized) return;
            if (handLetter != null) handLetter.SetActive(handWasActive);
            if (bag != null) bag.SetActive(bagWasActive);
            if (bagMemo != null) bagMemo.SetActive(memoWasActive);
        }
    }
}
