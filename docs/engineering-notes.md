# Engineering notes

[Back to the project overview](../README.md)

## From mail interaction to cinematic

A mail interaction separates authoring data from progress in the current run. The [opening state](../samples/mail/S1RunState.cs) separates stamp selection, physical imprint, and placement. Valid placement advances the mail index. In the playable opening the sorting animation must reach its destination before the envelope counts. The fifth delivery hands off to the time card, then to the V01, Anim01, and V02 scene timelines. Timeline owns camera and input during its sequence. The gameplay controller restores the appropriate input mode at the handoff to the 5:47 p.m. scene.

The [mail deck](../samples/mail/PostOfficeMailDeck.cs) and [automatic-work settings](../samples/mail/PostOfficeAutomaticWork.cs) reuse the envelope definitions for later scene beats. A dedicated unstamped transfer mode takes the envelope to the epilogue's fifth basket. The standard path uses the envelope's stamped category.

## From the bag to the neighborhood

The [bag sequence](../samples/scene-flow/PostOfficeS06Controller.cs) moves through supervisor dialogue, standing, opening Emilia's bag, and collecting its three letters. Dismissing each inspection triggers a short stow animation. The door opens after all three are collected. Walking to the exit loads the neighborhood. The original game uses scene-bound camera poses, audio references, and interaction targets for this sequence.

## From the ferry terminal back to the post office

```mermaid
flowchart LR
    A["Final choice at the ferry terminal"] --> B["Reserve ending for this run"]
    B --> C["Load PostOffice"]
    C --> D["Consume the request once"]
    D --> E["Play the selected epilogue"]
    E --> F["Show the ending card and return to the menu"]
```

The [entry API](../samples/epilogue/PostOfficeS10Entry.cs) records one of two ending values against the current run generation. It checks that the destination can load, clears a failed request, and rejects duplicate and stale requests. The destination consumes the request once. Both endings use the same scene and have different fifth-basket props and story beats.

The [epilogue controller](../samples/epilogue/PostOfficeS10Controller.cs) publishes phase, arrival, cancellation, and completion events. Felix Choi's final Anim02 timelines use those signals to coordinate their camera, hand animation, and visible letters with the gameplay. Kx owns the choice and the sender in the ferry scene. Henry owns the receiving API and the post office routine.

## Verification

The [included NUnit test file](../samples/tests/S1RunStateTests.cs) contains 23 parameterized and standalone EditMode cases in the original Unity project. They exercise wrong stamps and baskets, the fifth letter's completion boundary, and reset and mail-deck behavior. The project's recorded Editor checks also exercised both epilogue paths, scenario restarts, and invalid or repeated ending requests.
