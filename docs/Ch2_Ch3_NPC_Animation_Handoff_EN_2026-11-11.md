# Ch2 / Ch3 Conversational NPCs: Line-by-Line Animation and Expression Handoff

Prepared: 2026-11-11. Purpose: help the animation team rebuild the current NPC idle, entrance, speaking, listening, prop-holding, and exit performances.

This document reflects the current local workspace code, saved scene data, and English dialogue, including existing unsubmitted changes. It is not based solely on historical story drafts or the submitted depot version. Verification was static; Play Mode and visual performance review were not performed. No game code, scenes, or existing documents were changed when compiling the original handoff.

## 1. NPC and Dialogue Correspondence

### 1.1 Ch2 · Laundry owner

The NPC stands outside the laundry and can be spoken to directly. There is no door-opening or entrance walk. **Base pose L**: left hand on hip; right arm relaxed at the side during idle and raised in front of the chest during conversation; knees slightly bent at approximately 12°, with both feet planted. The default transition into conversation is approximately 0.6 seconds; the return to idle is approximately 0.7 seconds. The current dialogue order is 01 → 02 → 04 → 06 → 08: five entries.

**Actions and transitions outside dialogue**

| Timing | Current behavior / Production boundaries |
| --- | --- |
| Before conversation | Left hand on hip, right arm relaxed at the side, subtle breathing; face the default standing direction. |
| Entering conversation | Turn toward the player in place and raise the right hand. Do not add an approach walk or handshake. |
| After conversation | Lower the right hand and turn back to the default direction. The conversation can be repeated using the same five entries. |

**Line-by-line correspondence (the final column contains suggested facial expressions that are not implemented)**

| Order / Dialogue key | Speaker and English subtitle (P = UI page) | Current NPC action, gaze, and props | Suggested expression (not implemented) |
| --- | --- | --- | --- |
| 01 · `DLG_Q1_LAUNDRY_01` | **me** P1: Excuse me, do you know where the Central Theatre is? | The right-hand raise and turn toward the player begin while entering conversation and while the player moves into position; the talking pose may already be established when this line appears. Keep the left hand on the hip, the right hand in front of the chest with the palm slightly forward, and the knees slightly bent. | Friendly, attentive listening. This is a me line; the NPC should not perform speaking mouth movements. |
| 02 · `DLG_Q1_LAUNDRY_02` | **Laundry owner** P1: It was right here, before it was pulled down years ago. We built the laundry on the site. | Maintain the left hand on the hip and the right hand in front of the chest. Continue subtle body, head, and right-hand movement. No gesture pointing to the ground or building is assigned to this line. | Matter-of-fact explanation with a hint of recollection; subtle brow movement is appropriate. |
| 03 · `DLG_Q1_LAUNDRY_04` | **me** P1: I’m looking for its old projectionist. Do you know where he lives now? | Continue the same conversation loop while facing the player. There is no separate listening animation triggered by the change of speaker. | Attentive listening with mild curiosity; no speaking mouth movements. |
| 04 · `DLG_Q1_LAUNDRY_06` | **Laundry owner** P1: Try the convenience store owner next door. He might know. | Continue the same conversation loop. There is no cue to point toward the convenience store; keep the right hand gently moving in front of the chest. | Helpful and gently confident when offering the clue. |
| 05 · `DLG_Q1_LAUNDRY_08` | **me** P1: All right, thank you. | Maintain the conversation loop until the line ends. Then smoothly lower the right hand, keep the left hand on the hip, and restore the default facing direction and idle pose. | Politely acknowledge the thanks with a slight smile; no speaking mouth movements. |

### 1.2 Ch2 · Store owner

Use **base pose C**: arms relaxed at the sides, elbows slightly bent, fingers pointing downward, both feet planted, and subtle body/head movement. The current sequence has five entries: 01 → 02 → 04 → 05 → 07. There is no letter inspection during conversation, no letter handover to this NPC, and no `CONVENIENCE_END_*` sequence.

**Actions and transitions outside dialogue**

| Timing | Current behavior / Production boundaries |
| --- | --- |
| Before entrance | The NPC is hidden indoors. The player knocks, and the door opens. |
| Entrance | Walk from the indoor start through the doorway to the outdoor standing point. Alternate footfalls with gentle arm swing, settle into a planted stance, and then close the door. |
| During conversation | Maintain pose C. Speaking and listening currently use the same loop. |
| After the final line | The current code immediately starts the return sequence: open the door → turn around → walk through the doorway into the room → hide the NPC → close the door. The older specification says to wait outdoors until the player leaves; that behavior is not used by the current code. |

**Line-by-line correspondence (the final column contains suggested facial expressions that are not implemented)**

| Order / Dialogue key | Speaker and English subtitle (P = UI page) | Current NPC action, gaze, and props | Suggested expression (not implemented) |
| --- | --- | --- | --- |
| 01 · `DLG_Q1_CONVENIENCE_01` | **Store owner** P1: Coming, how can I help? | Start this line only after the door opens, the NPC walks outside, both feet settle, and the door closes. Keep both arms relaxed at the sides with subtle body and head movement. | A natural greeting and polite inquiry. |
| 02 · `DLG_Q1_CONVENIENCE_02` | **me** P1: I have a letter for the Central Theatre’s old projectionist. Do you know where he lives? | Keep both feet planted and arms relaxed at the sides. Gently face the player in place and continue the conversation loop. There is no letter-receiving action. | Listen attentively to the reason for the visit; no speaking mouth movements. |
| 03 · `DLG_Q1_CONVENIENCE_04` | **Store owner** P1: He’s in Apartment 302, in the old building covered in ivy in the block behind here. | Continue the arms-down conversation loop. The current implementation has no pointing, hand-on-hip, or raised-hand gesture for this line. | Explain the directions calmly and confidently; a slight affirmative brow expression is appropriate. |
| 04 · `DLG_Q1_CONVENIENCE_05` | **me** P1: The old building covered in ivy, Apartment 302? | Keep the standing position and arms-down pose. There is no separate nod cue. | Listen as the player repeats the address, with a confirming look; no speaking mouth movements. |
| 05 · `DLG_Q1_CONVENIENCE_07` | **me** P1: All right, thank you. | Maintain the conversation loop until it ends. Then open the door, turn, walk indoors, hide the NPC, and close the door. | A polite closing with a faint smile; no speaking mouth movements. |

### 1.3 Ch2 · Old Man / Former projectionist (Apartment 302)

The current sequence plays 14 entries, with gaps in the original numbering. **Letter-holding pose E**: receive the letter with the right hand, retract it, and support its other edge with the left hand. The readable side faces the NPC. Keep a slight forward lean, knees bent at approximately 8°, and restrained movement. Retain the letter throughout the recollections. Do not add separate letter-unfolding, envelope-opening, or tear-wiping actions.

**Actions and transitions outside dialogue**

| Timing | Current behavior / Production boundaries |
| --- | --- |
| Entrance | Player knocks → door opens → walk from indoors through the doorway to the standing point → settle → face the player → door closes → start 01. The default walking speed is approximately 0.48 m/s. |
| Receiving the letter | During 03: reach for approximately 0.9 seconds, hold the receiving pose for approximately 0.2 seconds, retract for approximately 0.75 seconds, and establish left-hand support over approximately 0.55 seconds. These are current parameter references; the actual secure-grip condition controls progression. |
| Recognition | After 03 has been confirmed and the letter is securely held, perform the 3-second recognise action before displaying 04. Preserve this silent reaction and avoid repeating the letter reception. |
| Final letter hold | During 20, bring the letter closer to the body over approximately 0.8 seconds. Delivery completion and the memory capture require the final pose to be stable. It must remain holdable for as long as the player waits. |
| Returning indoors | When the flow calls ReturnHomeAfterDelivery after completion: open the door → turn while retaining the letter → walk indoors → hide the NPC → close the door. Keep the letter throughout the return walk. |

**Line-by-line correspondence (the final column contains suggested facial expressions that are not implemented)**

| Order / Dialogue key | Speaker and English subtitle (P = UI page) | Current NPC action, gaze, and props | Suggested expression (not implemented) |
| --- | --- | --- | --- |
| 01 · `DLG_Q1_ELDER_01` | **me** P1: Hello, are you the gentleman in Apartment 302? | After the entrance walk and foot settling, face the player with both arms relaxed at the sides and a slight forward lean/breathing motion. No cue is assigned specifically to this line. | Polite, mildly curious about the visitor. Listen without speaking mouth movements. |
| 02 · `DLG_Q1_ELDER_02` | **Old Man** P1: That’s me. Can I help? | identity: look toward the player and perform one small nod lasting approximately 1 second. The hands are not yet holding the letter. | Calmly confirm identity and ask how to help. |
| 03 · `DLG_Q1_ELDER_03` | **me** P1: I have a letter for you, addressed to the Central Theatre. I asked at the shops to find you. | receive-letter: notice the letter → reach with the right hand → receive it securely → retract it in front of the body → support the other side with the left hand. This line cannot finish advancing until the letter is securely held. Then look down at the letter. | Listen first, then notice the letter; no speaking mouth movements. |
| 04 · `DLG_Q1_ELDER_04` | **Old Man** P1: …Clara. | Before this subtitle appears, run recognise with a 3-second silent reaction: hold the letter with both hands, look down to identify it, then look up at the player. The main recognition motion is complete when the line appears; continue holding the letter. | A brief stillness on recognition, followed by restrained emotion and nostalgia when saying Clara. This facial change is not implemented. |
| 05 · `DLG_Q1_ELDER_06` | **me** P1: Did she work at the theatre too? | No new cue. Continue holding the letter with both hands, looking at the player, with subtle breathing. | Listen while remaining emotionally absorbed in the memory; no speaking mouth movements. |
| 06 · `DLG_Q1_ELDER_07` | **Old Man** P1: Yes, I ran the projector and she sold tickets. After the last show, we’d sweep up together. | recall: hold the letter with both hands, tilt the head slightly sideways by approximately 3°, then ease back. There is no pointing toward the theatre or added hand gesture. | Warm recollection with a faint, nostalgic smile. |
| 07 · `DLG_Q1_ELDER_10` | **Old Man** P1: We started the theatre together and spent most of our lives there. I even lived in the little room upstairs. | Trigger recall again: retain the two-handed letter hold and repeat the small recollective head tilt. Stay at the same standing point. | Nostalgia and appreciation for their shared life; avoid broad laughter. |
| 08 · `DLG_Q1_ELDER_11` | **Old Man** P1: Then she got ill and had to leave town for treatment. | illness: look down at the letter, with a default downward head angle of approximately 18°, while maintaining two-handed support. There is no tear wiping or face covering. | The expression becomes subdued, worried, and sad. |
| 09 · `DLG_Q1_ELDER_12` | **Old Man** P1: Treatment costs money, so I sold the theatre. | sale: continue looking down at the letter and supporting it with both hands. There is no distinct gesture illustrating the theatre sale. | Heavy-hearted and resigned, with restrained delivery. |
| 10 · `DLG_Q1_ELDER_13` | **me** P1: She doesn’t know? | No new cue. Retain the preceding downward gaze toward the letter; the head does not automatically turn toward the player. | A slight pause and guilt on hearing the question; no speaking mouth movements. |
| 11 · `DLG_Q1_ELDER_14` | **Old Man** P1: I didn’t tell her because she’d worry. | illness: maintain or return to the downward gaze toward the letter, with both hands supporting it. | Concern for Clara and restrained emotion, without blaming her. |
| 12 · `DLG_Q1_ELDER_16` | **Old Man** P1: I kept meaning to tell her I’d moved once she was better. So she’s still writing to the theatre. | address: continue looking down at the letter with both hands holding it. No cue looks toward the theatre. | Regret, hesitation, and self-reproach; the gaze may remain slightly lowered. |
| 13 · `DLG_Q1_ELDER_19` | **Old Man** P1: I thought this letter might never reach me. | relief: look up toward the player while continuing to support the letter with both hands. The generic code can enable a smile object, but this character passes null, so no visible smile object is enabled. | Relief and gratitude; suggest a very slight smile as the tension eases. |
| 14 · `DLG_Q1_ELDER_20` | **Old Man** P1: Thank you for taking the trouble to find me. | final-hold: nod once, raise the letter slightly closer to the body, and support it steadily with both hands. Capture the memory image and complete the delivery only after the final pose is stable. | Sincere gratitude and gentle relief. Hold a stable expression suitable for the final memory image. |

### 1.4 Ch2 · Madeleine Moreau / Hotel Owner (Rose Badge quest)

The scene uses `Q2DeliveryController`. The subtitle speaker is still `Hotel Owner`; the story character is Madeleine Moreau. The current flow invokes **12 dialogue keys**, compared with 17 beats in the historical specification. It skips 03, 07, 12, and the two `_CONTINUED` entries; see the appendix. **Prop-holding pose R**: hold the single letter in the right hand. After taking the rose stone badge, keep it supported palm-up in the left hand. Do not also use the left hand to support the letter or perform an empty-hand pointing gesture.

**Actions and transitions outside dialogue**

| Timing | Current behavior / Production boundaries |
| --- | --- |
| Idle | Stand at the default point with relaxed arms and subtle breathing. The character remains visible; there is no entrance through the hotel door. |
| Approach | Begin moving to the handover point only when 02, “For me?”, starts. The current scene uses an approach speed of 0.95 m/s and a step-advance parameter of 0.28 m. Both characters must be in position before receiving the letter. |
| Taking and presenting the badge | During 02_BADGE, bring the left hand toward the letter, hold the badge, turn the palm upward, and extend it forward. The right hand retains the letter. Use one instance of each prop; separate sealed/unfolded letter models are not required. |
| Story hold | Once the badge presentation is complete, hold it steadily with correct finger/palm support. Maintain both props through long lines and page changes; do not repeat letter reception or badge retrieval. |
| Return | Final line confirmed and props stable → completion feedback finishes → Return Delay (currently 2 seconds) → retract the presenting hand (approximately 0.65-second wait) → walk back with both letter and badge → settle facing the default standing direction and remain visible. The current flow neither enters the building nor operates the hotel door. |

**Line-by-line correspondence (the final column contains suggested facial expressions that are not implemented)**

| Order / Dialogue key | Speaker and English subtitle (P = UI page) | Current NPC action, gaze, and props | Suggested expression (not implemented) |
| --- | --- | --- | --- |
| 01 · `DLG_ROSE_BADGE_01` | **me** P1: Hello, I think this undelivered letter is for you. | Stand naturally at the default NPC Standing Point with relaxed arms and subtle breathing, facing the player. The approach has not started, and neither letter nor badge is held yet. | Polite listening with mild curiosity about the visit; no speaking mouth movements. |
| 02 · `DLG_ROSE_BADGE_02` | **Hotel Owner** P1: For me? | While this line is visible, walk from the default point to Q2ReturnApproach, settle, and face the player. Once in position, receive the letter with the right hand, retract it, and establish left-hand support. Continue only when these actions are complete and Next has been requested. | Curiosity shifting into attention; raise the brows slightly. |
| 03 · `DLG_ROSE_BADGE_02_BADGE` | **Hotel Owner** P1: Wait… this badge! | This line appears only after the letter is securely held. Keep the letter in the right hand. Bring the left hand toward it, take/reveal the rose stone badge, rotate the palm upward, and extend it for display. Also run recognise: look down to identify it, then up. Continue only after the presentation is stable and Next has been requested. | Surprise and emotion on recognizing the badge, with slightly widened eyes; avoid fear or alarm. |
| 04 · `DLG_ROSE_BADGE_02_SURPRISE` | **Hotel Owner** P1: What’s it doing here? | Hold the badge steadily in the palm-up left hand and retain the letter in the right hand. The presentation action is already complete; do not repeat the retrieval. If recognise has not finished, let it continue to completion. | Familiarity mixed with surprise and disbelief. |
| 05 · `DLG_ROSE_BADGE_04` | **Hotel Owner** P1: Fifteen years ago, a shy boy came here on holiday with his family. He never thought he was good enough. | rose-4 → recall: hold the letter in the right hand and keep presenting the badge in the left. Perform a small recollective head tilt and ease back. | Warm recollection with affection for the boy she remembers. |
| 06 · `DLG_ROSE_BADGE_05` | **Hotel Owner** P1: I gave him this badge before he left. Told him even an ordinary stone can bloom into a rose. | rose-5 → look-envelope: look down at the letter, holding it in the right hand while the left continues presenting the badge. Do not reenact giving the badge to the boy. | Warm and encouraging while recalling her words to him. |
| 07 · `DLG_ROSE_BADGE_06` | **Hotel Owner** P1: He took it without a word, and I thought he’d forgotten all about it. | rose-6 → recall: repeat the small recollective head tilt while retaining both props. | A trace of regret softening into warmth. She is not reenacting the boy receiving the badge. |
| 08 · `DLG_ROSE_BADGE_08` | **Hotel Owner** P1: “I’ve kept that badge all these years. Whenever I felt I wasn’t good enough, I remembered your words.” | rose-8 → look-envelope: look down and read, retaining the letter in the right hand and the badge in the left. Madeleine speaks the quoted text; Theo is not present in the scene. | Focused reading, gradually becoming moved. |
| 09 · `DLG_ROSE_BADGE_09` | **Hotel Owner** P1: “Now I’ve found the courage to follow my dreams. The rose really did bloom.” | rose-9 → look-envelope: continue reading with a lowered gaze and stable props. There is no separate unfolding of the letter. | Touched and pleased, with the eyes gradually brightening. |
| 10 · `DLG_ROSE_BADGE_10` | **Hotel Owner** P1: That boy… he remembered all along. | rose-10 → look-envelope: continue looking down at the letter. The code does not automatically look up or trigger a smile here. | Gentle pride and warmth on realizing he remembered. A smile would require new facial animation. |
| 11 · `DLG_ROSE_BADGE_11` | **me** P1: He’s left his contact details too. | rose-11 → look-envelope: although me is speaking, Madeleine keeps looking down at the letter, holding the letter in the right hand and the badge in the left. No extra action searches for contact details. | Listen with growing anticipation; no speaking mouth movements. |
| 12 · `DLG_ROSE_BADGE_13` | **Hotel Owner** P1: Thank you. After fifteen years, I’d love to see him again. | rose-13 → final-hold: look toward the player and nod once. Bring the letter slightly closer to the body with the right hand while continuing to support the badge steadily in the left. Complete delivery only after the final pose is stable and the last line is confirmed. | Gratitude, warmth, and anticipation of meeting him again. Hold a gentle smile; do not portray a reunion as already happening. |

### 1.5 Ch3 · Blue house resident

The resident reuses the store owner’s `ConvenienceOwnerAnimation` body logic. Motion timing can be reused and retargeted to this different character model. `house-line-0` through `house-line-8` only update the current line index; they do not trigger line-specific actions. Keep all nine entries, including the resident’s listening behavior while the player speaks.

**Actions and transitions outside dialogue**

| Timing | Current behavior / Production boundaries |
| --- | --- |
| Interaction entry | The player interacts with the blue house door; the resident is not a separate conversation entry point. Player moves into position → knock → wait approximately 0.65 seconds → open the door (currently 95°, with an approximately 0.45-second rotation). |
| Entrance | Walk from ResidentInside through ResidentDoorway to ResidentStand. Settle, close the door, and then begin 01. |
| Conversation | Use pose C throughout. The resident does not receive, read, or hold the player’s letter. |
| Exit | 09 ends → open the door → turn and walk back indoors along the route → hide the resident → close the door. Do not replace the return walk by hiding the character while still outside. |

**Line-by-line correspondence (the final column contains suggested facial expressions that are not implemented)**

| Order / Dialogue key | Speaker and English subtitle (P = UI page) | Current NPC action, gaze, and props | Suggested expression (not implemented) |
| --- | --- | --- | --- |
| 01 · `S08-HOUSE-01` | **me** P1: Hello. I'm looking for the addressee on this letter. P2: Do they still live here? | The entrance is complete, the NPC is standing securely outside, and the door is closed. Keep the arms relaxed at the sides with subtle body/head movement while facing the player. | Polite listening, focused on the player; no speaking mouth movements. |
| 02 · `S08-HOUSE-02` | **Blue house resident** P1: They've moved away. | Continue the base C conversation loop. The line cue only records progress; it adds no head shake or raised-hand gesture. | State the move matter-of-factly, without hostility. |
| 03 · `S08-HOUSE-03` | **me** P1: Do you know where they moved to? | Keep the same standing point and relaxed arms. There is no separate action triggered by the player speaking. | Listen with a little thoughtfulness; no speaking mouth movements. |
| 04 · `S08-HOUSE-04` | **Blue house resident** P1: I heard they went to the nearby island. | Continue the base loop. There is no cue to point toward the island or extend a hand. | Recall what was heard and explain gently. |
| 05 · `S08-HOUSE-05` | **me** P1: Do you have a specific address? | Continue the base loop with both feet planted. | Listen attentively to the question; no speaking mouth movements. |
| 06 · `S08-HOUSE-06` | **Blue house resident** P1: No. I'm not even sure they're still there. | Continue the base loop. There is no separate head shake, open-handed gesture, or shrug in the current implementation. | Uncertain and slightly apologetic, with mild doubt in the face. |
| 07 · `S08-HOUSE-07` | **me** P1: Do I take the ferry from here to reach that island? | Continue the base loop while facing the player. | Listen as the player confirms the route; no speaking mouth movements. |
| 08 · `S08-HOUSE-08` | **Blue house resident** P1: Yes. Have a look at the pier. P2: There's a timetable and a ticket office there. | Continue the base loop. There is no separate gesture pointing toward the pier or timetable. | Helpful, confident, and friendly when giving directions. |
| 09 · `S08-HOUSE-09` | **me** P1: All right. Thank you. | Maintain the base loop until the last line is confirmed. Then end the conversation, open the door, turn, and walk indoors. | Politely acknowledge the thanks with a faint smile; no speaking mouth movements. |

### 1.6 Ch3 · Ticket seller

Scene object: `NPC_TicketMan`. The ticket conversation currently rotates the whole character toward the player in place and restores the previous facing direction afterward. Unlike the other five NPCs, it has no dedicated line-specific skeletal animation loop. `ticket-0` through `ticket-6` only record the line index. References to the existing pose below do not mean a speaking/listening animation has already been implemented.

**Actions and transitions outside dialogue**

| Timing | Current behavior / Production boundaries |
| --- | --- |
| Before conversation | Keep the original scene position and pose. A natural breathing idle is suggested; the current dialogue logic does not add that loop. |
| Conversation start | Turn toward the player in place. Do not walk out from the counter or receive a letter. |
| During conversation | A restrained speaking/listening loop is suggested as a new animation to integrate; it is not an existing implementation. |
| After conversation | Restore the pre-conversation facing direction and remain at the post. The subsequent cost/home notes are me monologues, not additional lines spoken by the ticket seller. |

**Line-by-line correspondence (the final column contains suggested facial expressions that are not implemented)**

| Order / Dialogue key | Speaker and English subtitle (P = UI page) | Current NPC action, gaze, and props | Suggested expression (not implemented) |
| --- | --- | --- | --- |
| 01 · `S08-TICKET-01` | **me** P1: Hello. Is there still a boat to the nearby island today? | Talk in place and gently rotate the whole character toward the player, at up to approximately 150°/second. Do not change position. The dialogue controller has no line-specific arm or head pose cue. | Professional, attentive listening; no speaking mouth movements. |
| 02 · `S08-TICKET-02` | **Ticket seller** P1: Yes, this sailing is about to leave. There is only one boat to the island each week. | Continue facing the player in place. There is no pointing toward the boat or timetable, or schedule-checking action. | Explain the departure clearly, with a slight sense of time pressure. |
| 03 · `S08-TICKET-03` | **me** P1: How long does it take? Can I get back tonight? | Continue facing the player in place. The arms and body retain the model’s existing pose. | Listen carefully to the journey question; no speaking mouth movements. |
| 04 · `S08-TICKET-04` | **Ticket seller** P1: Two hours each way. You cannot get back tonight. P2: The return sailing is tomorrow. | Continue facing the player in place. This line only advances ticket-3 progress and adds no body action. The English text spans two pages; page changes do not retrigger an action. | Explain the two-hour crossing and next-day return calmly and confidently. |
| 05 · `S08-TICKET-05` | **me** P1: Is there still time to buy a ticket? | Continue facing the player in place. There is no ticket handover or payment collection. | Listen to the ticket-purchase question; no speaking mouth movements. |
| 06 · `S08-TICKET-06` | **Ticket seller** P1: Yes. You can buy it here. P2: You will need to pay for the ticket yourself. | Continue facing the player in place. The line explains the fare but performs no actual payment collection, ticket sale, or ticket handover. The English text spans two pages; maintain the same pose through the page change. | Professionally and politely explain the terms, with a slight affirmative expression if desired. |
| 07 · `S08-TICKET-07` | **me** P1: All right, thank you. Let me think about it. | Continue the conversation in place until it ends, then restore the character’s recorded pre-conversation rotation. There is no walking away or leaving the post. | A polite close that gives the player space to consider; no speaking mouth movements. |

## 2. Animation Asset List for the Animation Team

The names below are suggested handoff labels; they do not imply that AnimationClips with these names already exist in the repository. Use the line-by-line tables above to match actions to dialogue. The base skeletal motion is currently driven by C# code. When replacing it with animation files, manage bone ownership so the Animator and existing procedural driver do not write to the same bones simultaneously.

| NPC / Reusable group | Actions to rebuild | Suggested facial expression range | Special requirements |
| --- | --- | --- | --- |
| Laundry owner L | `L_Idle`: left hand on hip, right arm down; `L_EnterTalk`: turn in place and raise the right hand; `L_TalkLoop`; listening variant; `L_ExitTalk`: lower the right hand and restore facing | Neutral, listening, explaining, helpful, polite smile | Keep the left hand on the hip. Do not change to both hands on hips or crossed arms. No doorway walk. |
| Store owner C | Relaxed idle; walk out/back; settle; turn in place; arms-down speaking/listening loops; turn around | Greeting, listening, confident explanation, polite smile | Keep both arms down throughout conversation. Do not add pointing or letter holding. The scene controls the door; the NPC does not need to physically grip a door handle. |
| Old Man E | Relaxed entrance walk; identity nod; right-hand reach/receive/retract and left-hand support; two-handed letter-hold loop; recognition look down/up; recollective head tilt; downward reading gaze; relieved look up; final letter draw-in and nod; turn and walk back while holding the letter | Curiosity, attention, recognition and emotion, nostalgia, concern, heaviness, regret, relief, gratitude | Reception and final holds must expose completion events. Preserve hand-to-letter contact and the letter during the return walk. Allow the 3-second reaction before 04. |
| Madeleine R | Relaxed arms-down idle; approach the handover point, settle, and turn; receive with the right hand; retrieve the badge with the left, turn palm up, and extend; right-letter/left-badge hold loop; recollective head tilt; downward reading gaze; final prop-holding nod; retract the presenting hand; walk back with both props | Curiosity, surprised recognition, warm recollection, focused reading, being moved, pride, gratitude and anticipation | Letter in the right hand, badge in the left. Once the badge is taken, do not also use the left hand to support the letter. Theo does not appear in person. Do not add a reunion, successful contact, or farewell wave. |
| Blue house resident C | Reuse/retarget the store owner entrance, settling, arms-down speaking/listening, turn, and return walk | Polite, matter-of-fact, recollective, uncertain, friendly closing | Do not receive the player’s letter. Pointing toward the island/pier would be a new action requiring a separate decision. |
| Ticket seller T | Suggested new natural idle and professional speaking/listening loops; retain in-place turning and facing restoration | Professional neutrality, attention, confident explanation, polite smile | Only whole-character turning is currently implemented by the conversation. There is no ticket sale, payment collection, or ticket handover. A question about buying a ticket does not imply an actual transaction. |

**Transitions to preserve in the animation delivery**: plant the feet before entering a standing pose; securely receive the letter before subsequent reactions; keep props attached to the hands with correct palm contact; avoid foot sliding and mesh penetration during long holds; allow body and facial states to be held independently; freeze progress while paused; and support cancellation/restart back to the appropriate initial pose without stale props or expressions.

## 3. Differences Between the Current Version and Historical Material

### 3.1 Madeleine: Historical 17 Beats vs. Current 12 Entries

The historical `rose-badge-delivery` specification defines 13 story nodes, splitting 02 into three beats and 04/08 into two beats each, for 17 beats in total. The current `Deliver()` invokes 01 → 02 → 02_BADGE → 02_SURPRISE → 04 → 05 → 06 → 08 → 09 → 10 → 11 → 13, so the main table follows these 12 actual entries. The current 04/08 text each contains two combined sentences; the UI no longer requests the `_CONTINUED` entries separately.

The following five entries remain in the localization file but are not currently played. By default, do not create dedicated shots/actions for them. If the 17-beat version is restored, update the correspondence table before adding these entries to the current timing.

| Unused key | Speaker and English subtitle | Effect on the current flow |
| --- | --- | --- |
| `DLG_ROSE_BADGE_03` | **me** You recognise it? | Not included in the current dialogue sequence; no corresponding playback action. |
| `DLG_ROSE_BADGE_04_CONTINUED` | **Hotel Owner** Such a shy child. Always keeping to himself, thinking he couldn’t do anything right. | Overlaps with the second sentence of current 04. There is no second recall trigger. |
| `DLG_ROSE_BADGE_07` | **me** Then this letter… is it from him? | Not included in the current dialogue sequence; no corresponding playback action. |
| `DLG_ROSE_BADGE_08_CONTINUED` | **Hotel Owner** Whenever I felt I wasn’t good enough, I remembered what you said.” | Overlaps with the second sentence of current 08. There is no second reading cue. |
| `DLG_ROSE_BADGE_12` | **Hotel Owner** Has he? Oh, wonderful! If you hadn’t brought me this letter, I might never have known what became of him. | Not included in the current dialogue sequence; no corresponding playback action. |

`ApplyStoryCue` retains a `rose-12 → relief` branch, but the current sequence never invokes a line with `rose-12`. Do not record a look-up-and-smile reaction at 12 as part of the existing flow.

### 3.2 Other Retained Dialogue/Actions Outside the Current Flow

| Scope | Retained keys / Material | Handoff treatment |
| --- | --- | --- |
| Laundry owner | `DLG_Q1_LAUNDRY_03 / 05 / 07` | Only 01, 02, 04, 06, and 08 currently play. |
| Store owner | `DLG_Q1_CONVENIENCE_03 / 06`; `DLG_Q1_CONVENIENCE_END_01 / 02 / 03` | Only 01, 02, 04, 05, and 07 currently play. There is no separate END conversation or letter-inspection segment. |
| Old Man | `DLG_Q1_ELDER_05 / 08 / 09 / 15 / 17 / 18`; legacy `DLG_Q1_01` through `06` | Exclude these from the main table and do not insert them into the 14-entry sequence. The current sequence never invokes `look-theatre`, and the scene’s Theatre Look Target is empty. |
| Older store owner specification | Describes seven lines, letter inspection, and waiting outdoors until the player leaves | This differs from the current code. The main table records five entries followed by an immediate return walk. |
| Legacy sisters’ letter / Marin | `DLG_Q2_*`, `DLG_Q3_*`; legacy Q3DeliveryController | Both are excluded from the active quest catalog, and the current Ch2 scene has no Q3DeliveryController attached. They are outside the animation scope for these six NPCs. |
| Reminder / Mailbox | `DLG_Q1_LAUNDRY_REMINDER`, `DLG_Q1_MAILBOX_01 / 02` | These are player self-talk. The lady mentioned in the reminder does not speak an extra line, and no new NPC action corresponds to it. |
| Ch3 notes / Thoughts | `S08-GO-*`, home-consequence notes, etc. | These are me inner thoughts and writing presentations, not extra ticket seller dialogue. |

### 3.3 Decisions for Later Production

This handoff does not change dialogue or restore older nodes. To reproduce the current game, use the 52 entries in the main tables. Restoring the historical 17-beat Rose Badge story, or adding line-specific pointing, shrugging, tear wiping, or other gestures, requires an updated dialogue/action mapping first. Facial expression suggestions in this document are also proposed production design and do not describe implemented facial behavior.
