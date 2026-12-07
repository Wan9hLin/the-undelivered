# The Undelivered

**Gameplay programming portfolio · Henry Wang**  
Carnegie Mellon University Entertainment Technology Center · Fall 2026 · Unity 6.3 / C# · Windows PC

*The Undelivered* is a first-person narrative game about a postal worker who follows undelivered letters back to the people behind them. The story moves from a post office to a neighborhood and a ferry terminal, then returns to the same post office for one of two epilogues.

![In-game capture of a letter being stamped and sorted before the post office sequence takes over](media/post-office-gameplay.gif)

The opening hands off from the last letter to the time card and paper-crane sequence. The workflow waits for the envelope to reach its basket before advancing.

## My work

- Built the first-person mail workflow for inspection, stamp validation, automatic sorting, and progression after the letter lands.
- Integrated three Unity Timeline sequences into the opening and connected the five-day workweek and bag sequence to the playable chapter flow.
- Implemented the post office side of the ferry choice handoff and the two epilogue routines, including their scene entry, sorting, dialogue, and completion events.
- Matched 51 voiced lines to the player and six interactive characters across chapters two and three. Integrated 28 new audio files from Premiere into three Unity timelines.

## Code samples

| System | Start here | What to look for |
| --- | --- | --- |
| Mail sorting | [Opening state](samples/mail/S1RunState.cs), [shared mail deck](samples/mail/PostOfficeMailDeck.cs), [automatic work](samples/mail/PostOfficeAutomaticWork.cs) | Stamp selection, imprint, and basket completion are separate steps. |
| Office to neighborhood | [Bag sequence controller](samples/scene-flow/PostOfficeS06Controller.cs) | Three letter inspections gate the door and scene transition. |
| Final choice | [Epilogue entry](samples/epilogue/PostOfficeS10Entry.cs), [controller](samples/epilogue/PostOfficeS10Controller.cs), [configuration](samples/epilogue/PostOfficeS10Config.cs) | A scene load carries one ending for the current run and exposes phase and delivery events to presentation. |
| Verification | [Unity EditMode tests](samples/tests/S1RunStateTests.cs) | Tests cover invalid stamps and baskets, the opening completion boundary, and resets. |

[Engineering notes](docs/engineering-notes.md) explain the scene transitions, event boundaries, and test coverage. These samples are for code review. Running the game and its Unity tests requires the full project, assets, and scene bindings.

## Team credits

Henry Wang handled post office gameplay and systems integration. Kexiang (Kx) Shuai developed the neighborhood, delivery quests, and ferry terminal flow. Felix Choi worked on narrative, UI/UX, and in-engine cinematic presentation. Ivy Hu worked on art and environments. Zhimiao Sun worked on production, sound, and video. 

[Project website](https://projects.etc.cmu.edu/im-possible/) · [CMU ETC project listing](https://etc.cmu.edu/our-work/projects/finder/impossible)
