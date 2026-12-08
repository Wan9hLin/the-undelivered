# Shared inspection implementation notes

Unity target: 6000.3.23f1. S01 was synced to the current depot revision before extraction. Its letter ordering, paper crane, From/To/Archive, stamping, and basket decisions remain in `S1OpeningController` and `S1RunState`.

| Original S01 method or data | Shared API | S01 responsibility retained |
| --- | --- | --- |
| `Update` desk click `RaycastAll`, `FinishLetterDrag` basket ray | `WorldInteractionQuery.TryFind` pointer mode, 20 m | Active letter and basket category filtering, UI click exclusion |
| `CaptureLetter`, home position/rotation | `ObjectPose` | Choose active letter, preserve S01 drag state |
| `MoveLetter`, `MoveStamp` | `ObjectInspectionPresenter.MovePose` | Lift/return durations 0.3/0.22 s, Archive flip 0.35 s, stamp and basket sequence |
| `RestoreActiveLetter`, `StopLetterMotion`, stamp cleanup | `ObjectPose.Restore` | Mode, UI panel and domain-state reset |
| New fixed object requirement | `ObjectInspectionPresenter.OpenFixed` | Q1 supplies the world-space handwritten proxy and commits only after capture succeeds |

New files: `Assets/Scripts/Shared/Interaction/WorldInteractionQuery.cs`, `ObjectInspectionPresenter.cs`, `InspectionInputAdapter.cs`, their `.meta` files, and parent folder `.meta` files. Modified file: `Assets/Scripts/PostOffice/S1/S1OpeningController.cs`. No existing serialized S01 field was removed; `PostOffice.unity` was synced but not modified for this extraction.

Street caller example: `WorldInteractionQuery.TryFind(camera, WorldQueryMode.Center, Vector2.zero, 3f, ~0, (MailboxTarget m) => m.enabled, out var mailbox, out _)`. Center mode applies a 5-degree cone and an exact line-of-sight ray; the first nearer collider blocks the mailbox. Office caller uses `WorldQueryMode.Pointer` and the current mouse position. Shared code never imports either scene namespace.

Fixed proxy caller example: acquire `InspectionInputAdapter` with the player suspend/restore delegates; call `presenter.OpenFixed(handwrittenProxy, camera, 0.55f, 1f, onStable, onClosed)`. `onStable` may request CAP_Q1_MAILBOX, but it does not set a flag. The presenter clones only the proxy, leaves the mailbox collider and camera in place, emits stable once, queues normal close until the hold expires, and destroys the clone on close/cancel/disable. In the street player update, call `ConsumeEscape` before `RequestClose`; the player checks `EscapeConsumedThisFrame` before its own cursor-unlock branch. The owner releases the adapter on close, cancel, disable and restart. Cancel never calls the normal `onClosed` callback.

Editor manual checks (not run by Codex):

1. Open `Assets/Scenes/PostOffice.unity`, press Play, inspect the first letter. Check From/To, Archive flip direction, Return and Escape. The original pose must return exactly; the back remains upright.
2. Choose the correct stamp, imprint and drag the letter into the matching basket. Check that a selected stamp prevents inspection, a stamped letter drags directly, and one basket placement increments once. Restart while inspection or stamping animates; no stale panel or misplaced object should remain.
3. In `CompactDistrict`, inspect the later Q1 fixed proxy for at least one second. Clicking or Escape immediately after opening must wait for the minimum hold; a wall, distance over 3 m, or target outside the cone must not open it. Disable or restart while open, then reopen; check restored input, cursor and fixed mailbox position.

Unity compilation, automated tests and Player builds were not run. The user must review the Perforce diff and perform Editor checks before submitting.
