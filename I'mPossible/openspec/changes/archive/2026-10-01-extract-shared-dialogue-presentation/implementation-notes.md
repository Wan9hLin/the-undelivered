# Shared dialogue implementation notes

Unity target: 6000.3.23f1. S01 `PlayVideoSlot` still controls V00 (18 seconds with a 3-second opening) and V01 (10 seconds with the final 1.5-second fade), video title/progress, crane/coffee reveal, and phase callbacks. Only subtitle writes and status-message expiry moved to `SubtitlePresenter`. Existing TMP views, layout and font remain; no audio was added to S01.

| Source | Shared API | Remaining owner |
| --- | --- | --- |
| `PlayVideoSlot` `videoSubtitle.text/color` | `SubtitlePresenter.Show("video", id, text, fade)` | S01 video timing and visual effects |
| `ShowStatus` / `ClearStatusAfterDelay` | `Show("status", "S1", text)` + `ClearAfter(..., 5f)` | S01 status decision |
| New NPC sequence | `DialogueLine` + `DialogueSequencePlayer.Play` | Q1 distance, letter handoff, cue animation and cancellation policy |

New files: `Assets/Scripts/Shared/Dialogue/SubtitlePresenter.cs`, `DialogueLine.cs`, `DialogueSequencePlayer.cs`, their `.meta` files and `Dialogue.meta`. Modified file: `Assets/Scripts/PostOffice/S1/S1OpeningController.cs`. `SubtitlePresenter` explicitly binds each TMP channel. Each new Show increments a revision; a prior delayed clear only clears the same owner and revision. Video, status and NPC channels never clear each other.

Example no-VO caller: bind a bottom-screen TMP label as channel `npc`, configure a `DialogueSequencePlayer`, then call `Play(lines, "npc", "Q1-attempt-1", cue => Animate(cue), OnFinished, OnCancelled)`. Lines can use `textKey = "DLG_Q1_03"`, `displaySeconds = 2.5f`, `beforeSeconds = 3f`, `preCueId = "look-at-envelope"`, `cueId = "smile"`. A pre-cue runs before the long pause; the line cue runs when text appears. Set the final line's `afterSeconds = 1f`; unspecified between-line gaps default to 1.5 seconds. `Cancel()` immediately stops VO, invalidates future cues/completion, then schedules a 0.3-second text clear. A new Play claims the channel before its first delay, so the old clear cannot erase it. A language switch refreshes the active key through `LocalizationManager.Get` without changing the timer or replaying the cue. Scene code decides when to cancel; merely turning the camera does not.

Editor manual checks (not run by Codex):

1. Open `Assets/Scenes/PostOffice.unity`, Play through V00 and V01, complete the desk and Restart. Check title, font, original paragraph order, V00 18 seconds, V01 10 seconds and end callbacks. S01 remains silent.
2. In the Q1 scene, play the no-VO six-line sequence. Turn away: it must continue. Verify the three-second pre-line pause and one-second wait after the final line; Cancel midway and immediately replay. The old sequence must not complete, the fresh text must survive the prior clear, and disabling the component must stop its VO and clear text. Switch EN/ZH on an active line; the line changes language without repeating its cue or restarting time.

NPC scheduling is new common functionality, not an already existing H1 API. Unity compilation, automated tests and Player builds were not run. The user should inspect the Perforce diff and perform the Editor checks before submitting.
