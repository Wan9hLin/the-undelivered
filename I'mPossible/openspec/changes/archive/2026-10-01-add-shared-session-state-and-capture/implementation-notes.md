# Session and world-capture implementation notes

Unity 6000.3.23f1, URP 17.3.0. The existing `S1OpeningController.CaptureLetter` records only a Transform pose; there was no image capture to extract. The street camera fills its viewport, uses a 70-degree FOV and renders all layers. S01 uses a screen-space overlay Canvas; Q1's new HUD will also use screen-space overlay. World-space navigation roots must be passed as `hiddenOverlayRoots` so they are temporarily hidden during an explicit URP single-camera render request. The world-space handwritten proxy stays active and appears in the still. The render request uses the live camera's pixel width/height and restores the previous render target and hidden-root states in `finally` before the next display frame.

| Previous or new responsibility | API |
| --- | --- |
| `S1SessionMemory.NewGame` | Retains its public Current/NewGame facade and S1RunState payload; explicit restart also calls `GameSessionState.BeginNewGame` |
| S01 fifth successful tutorial placement | `GameSessionState.SetFlag(S01TutorialDone, true)` |
| Enter existing scene | `GameSessionState.Bind()` returns the current generation without clearing flags or stills |
| Explicit new game | Advances `Generation`, clears all stills, then flags, then sends `SessionReset` |
| Q1 stable mailbox or completed door image | `MemoryCaptureService.Capture(CAP_ID, camera, hiddenRoots, expectedGeneration)` |
| Q1 / later scene reads | `MemoryCaptureService.TryGet` returns a borrowed `Texture2D`; subscribe to `ImageChanged` to withdraw a displayed reference on removal/reset |

The only supported flag IDs are `FLAG_S01_TUTORIAL_DONE`, `FLAG_S06_READ_MEMO_1`, `FLAG_BAG_EQUIPPED`, `FLAG_Q1_SAW_LOGO`, `FLAG_Q1_TALKED_LAUNDRY`, `FLAG_Q1_SAW_MAILBOX`, `FLAG_Q1_COMPLETE`. False is the default; repeated Set of the current value sends no event; undeclared IDs log an error. Supported still IDs this round are `CAP_Q1_MAILBOX` and `CAP_Q1_DOOR`. A failed capture leaves the same-generation old still untouched. A successful replacement releases the old texture; old-generation requests return `OldSession` without committing. `Remove` and `Clear` release owned textures. No disk save or cross-restart recovery is implemented; H6 remains separate.

New files: `Assets/Scripts/Shared/Session/GameSessionState.cs`, `Assets/Scripts/Shared/Capture/MemoryCaptureService.cs`, their `.meta` files and two folder `.meta` files. Modified files: `Assets/Scripts/PostOffice/S1/S1RunState.cs`, `Assets/Scripts/PostOffice/S1/S1OpeningController.cs`.

Editor manual checks (not run by Codex):

1. Set each declared flag, bind or switch consumer module in the same Play session, and check that values remain. Set the same value twice: only one `FlagChanged` event should occur. Restart explicitly: flags and stills clear and the generation changes. Disable Domain Reload, stop Play, enter Play again: session must start empty. In S01, the tutorial flag stays false until the fifth valid placement and is false after Restart S1 until the fifth placement of that run.
2. In Q1, with a handwritten world proxy and UI visible, capture both CAP IDs and inspect the borrowed images. They should match the world-camera framing and resolution, include handwriting, exclude subtitles/HUD/registered navigation roots, and leave live display unchanged. Capture a second image under the same ID; the old image must be released. Disable the camera to force Failure; an existing image must remain. Restart around a request; no old-generation image may commit. Consumer views must withdraw a texture when `ImageChanged` fires.

Unity compilation, automated tests and Player builds were not run. The user must review Perforce diffs and perform Editor checks before submitting.
