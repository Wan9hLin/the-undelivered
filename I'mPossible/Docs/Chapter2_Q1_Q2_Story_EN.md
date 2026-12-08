# Chapter 2 — Q1 & Q2 Story Script

Updated: 2026-10-23

English adaptation of Q1 and Q2 in `Chapter2_DeliveryQuests_Story.md`. Story details, dialogue order, envelope text, notes, and performance intentions follow the current Chinese draft. These revisions have not been applied to the game’s localization files, controllers, or scene assets. Existing dialogue IDs are retained where available; numbered lines are document references, not final implementation IDs.

## Shared Background

After Emilia’s death, Bodhi takes her bag and the letters she left undelivered, following her notes into the neighbourhood. The current standalone Street demo introduces the accident, farewell, empty room, letters left behind, and decision to set out through an illustrated sequence. This differs from the earlier design in which he collects her bag from a post office locker.

The current demo enables Q1 only. The order below describes the story sequence; it does not mean Q2 is already playable after Q1.

## Streets and Locations

“Vertical” and “horizontal” describe the roads’ orientation on the map.

| Street | Map orientation |
|---|---|
| St. Louis Street | Vertical |
| St. Catherine Street | Vertical |
| Rue Notre-Dame | Horizontal |
| Rue Berri | Horizontal |
| Rue Rose | Horizontal |

Q1 begins at the former Central Theatre site on Rue Berri, now occupied by a laundry. Q2 takes place at a shop selling handmade crafts on Rue Rose.

## Q1 — Finding the Old Projectionist

### Story and Characters

Henry and Clara built up the Central Theatre together. He ran the projector; she sold tickets. When Clara became ill, she left town for treatment. Henry sold the theatre to pay for her care, and the building was later demolished. Wanting her to focus on getting better, he never told her about the sale. He also kept putting off telling her his new address, because explaining the move would mean explaining what had happened to the theatre. Unaware that it is gone, Clara still sends letters there.

The scene takes place on Rue Berri. A laundry stands on the old theatre site, with a convenience store next door and an old yellow apartment building across the street. A broken mailbox stands beside the apartment building. Bodhi eventually knocks at the building’s shared entrance, not at the door of Apartment 302 inside.

Characters present: Bodhi, the laundry owner, the convenience store owner, and Henry. Clara, the sender and former ticket seller, appears only through her letter and Henry’s memories.

Henry used to live in a small room upstairs at the theatre. He moved to the nearby apartment building after the theatre was sold and demolished. The envelope gives only the old theatre address. The player must ask the neighbours to learn about the yellow apartment building and Apartment 302.

### Envelope and Emilia’s Note

**Envelope:**

```text
To: Henry
Address: Upstairs Projection Room, Central Theatre, Rue Berri
From: Clara

Postal stamp: UNDELIVERED
```

**Emilia’s note:**

```text
The Central Theatre has been demolished.
Henry used to work there as the projectionist.
Ask around the old site. Someone may still know him.
```

Q1 uses the UNDELIVERED stamp, replacing the former CLOSE stamp in this draft. The other three stamps in the existing Q1 design are DELIVER, HOLD, and RETURN. Q2 uses UNDELIVERABLE as specified in its own revised envelope below.

Neither the envelope nor the note mentions the yellow apartment building or Apartment 302. The convenience store owner provides that information.

### 1. Asking at the Laundry

Bodhi approaches the laundry interaction point and speaks to the owner. The owner adopts a conversational pose, then returns to their previous pose afterward. The player first learns that the theatre is gone, then receives a lead from someone in the neighbourhood.

| Dialogue ID | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| DLG_Q1_LAUNDRY_01 | Bodhi | Excuse me. Do you know where the Central Theatre is? | Continue the conversation. |
| DLG_Q1_LAUNDRY_02 | Laundry owner | The Central Theatre? That’s been gone for years. | Continue the conversation. |
| DLG_Q1_LAUNDRY_03 | Laundry owner | It was right here. This laundry was built where it used to stand. | Continue the conversation. |
| DLG_Q1_LAUNDRY_04 | Bodhi | I’m looking for the projectionist who used to work there. Do you know where he lives now? | Continue the conversation. |
| DLG_Q1_LAUNDRY_05 | Laundry owner | The old gentleman? I’m afraid I don’t know. | Continue the conversation. |
| DLG_Q1_LAUNDRY_06 | Laundry owner | Try the convenience store owner next door. | Continue the conversation. |
| DLG_Q1_LAUNDRY_07 | Laundry owner | He’s been on this street a long time. He should know him. | Continue the conversation. |
| DLG_Q1_LAUNDRY_08 | Bodhi | All right. Thank you. | End the conversation. |

### 2. Asking at the Convenience Store

After receiving the lead, Bodhi knocks at the convenience store door. The door opens, and the owner walks out to his conversation position before speaking. He supplies both the apartment building’s location and the number 302. The former mandatory step of checking the envelope for 302 is removed; inspecting it reveals only the old theatre address.

| Order | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| 1 | Store owner | Coming. What can I do for you? | Walk to the doorway and look at Bodhi. |
| 2 | Bodhi | I’m looking for the Central Theatre’s old projectionist. I have a letter, but it’s still addressed to the theatre. | Explain the visit. |
| 3 | Store owner | Oh, him. He moved across the street after they pulled the theatre down. | Recall Henry. |
| 4 | Store owner | There’s an old yellow apartment building in the block behind here. He’s in 302. | Indicate the building and apartment number. |
| 5 | Bodhi | The yellow building, Apartment 302? | Confirm the address. |
| 6 | Store owner | That’s right. I saw him just a few days ago. | Confirm that Henry still lives there. |
| 7 | Bodhi | All right. Thank you. | Leave for the apartment building. |

### 3. The Broken Mailbox

Bodhi examines the broken mailbox at the apartment building. After closing the inspection view, he speaks two lines to himself. The second turns the view toward the building entrance. Knocking becomes available only after both lines finish.

| Dialogue ID | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| DLG_Q1_MAILBOX_01 | Bodhi | The mailbox is broken. | Close the mailbox inspection view. |
| DLG_Q1_MAILBOX_02 | Bodhi | I’ll knock. See if anyone’s home. | Turn the view toward the shared entrance. |

### 4. Meeting Henry and Delivering the Letter

Bodhi knocks at the shared entrance. Henry opens the door, steps outside, settles into position, and looks at his visitor. Bodhi asks about the resident of 302, learns that Henry is the man he is looking for, and hands over the letter. Henry recognises the handwriting, pauses, and begins to remember.

The handover, recognition, recollection, and final letter-holding pose must be mapped to these revised lines during implementation rather than triggered using the old dialogue indices.

| Order | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| 1 | Bodhi | Hello. Do you happen to know the gentleman in Apartment 302? | Look at Henry as he steps outside. |
| 2 | Old Man | That’s me. Can I help you? | Stop walking. |
| 3 | Bodhi | I have a letter for you. It was addressed to the Central Theatre. I had to ask at the shops nearby to find you. | Offer the letter. |
| 4 | Old Man | …Clara. | Accept the letter, recognise the handwriting, and pause. |
| 5 | Old Man | Still sending them there. | Gently smooth the envelope. |
| 6 | Bodhi | Did she work at the theatre too? | Look at Henry. |
| 7 | Old Man | Yes. I ran the projector; she sold the tickets. When we were short of hands, we’d sweep up together after the last show. | Smile a little. |
| 8 | Old Man | When we first opened, we had to do everything ourselves. Put those seats in one row at a time. | Look away, remembering. |
| 9 | Bodhi | So you started the theatre together. | A brief pause. |
| 10 | Old Man | We did. Spent most of our lives working there. I even lived in that little room upstairs. | Recall it quietly. |
| 11 | Old Man | Then she got ill. The hospital here couldn’t treat her, so she had to leave town. | Let the smile fade. |
| 12 | Old Man | Treatment costs money. So I sold the theatre. | Look down at the letter; speak matter-of-factly. |
| 13 | Bodhi | She doesn’t know? | Ask softly. |
| 14 | Old Man | I never told her. If she knew where the money came from, she’d only worry. | Pause. |
| 15 | Old Man | They pulled the theatre down after that, and I moved here. Never told her the new address either. | Gesture slightly toward the apartment building. |
| 16 | Old Man | She’d ask why I’d moved, and then I’d have to tell her about the theatre. I kept thinking I’d wait until she was a little better. | Rest a finger on the old address. |
| 17 | Bodhi | So she still thinks you’re living upstairs by the projection room. | Glance at the envelope. |
| 18 | Old Man | Yes. She’s still writing to the old place, and I’m not there anymore. | A moment of silence. |
| 19 | Old Man | I thought this one might never reach me. | Look at the sender’s name again; relax. |
| 20 | Old Man | Thank you. For going to all that trouble to find me. | Look up at Bodhi and hold the letter in both hands. |

Bodhi adds no concluding speech. Henry remains still for a moment, holding the unopened letter. The emotional progression is recognition, memories of building the theatre together, the reason for selling it, and relief that Clara’s letter has reached him. This scene does not reveal the outcome of her treatment. It ends with Henry finally receiving news from her.

### 5. Completion and Departure

Henry keeps the letter unopened in both hands. The quest is marked complete only after his holding pose is stable and the memory image has been saved successfully. “Quest Complete” appears in the corner of the screen.

In the current demo, Henry turns and goes inside with the letter after roughly five seconds. About five seconds later, the pause menu opens. This replaces the old “automatically return to the post office after twenty seconds” ending. In the full version, Henry returns inside once the player leaves the conversation area.

Leaving the conversation area before the delivery is complete cancels the unfinished handover; the letter remains with the player. The player can return and retry. Previously obtained directions remain available. This is an interaction recovery rule, without additional dialogue in which Henry reproaches the player.

## Q2 — The Rose Really Did Bloom

### Story and Characters

The delivery location is a shop selling handmade crafts on Rue Rose. The building already identified on the map is the shop itself. The characters present are Bodhi and its owner, Madeleine Moreau, an elderly woman. The sender, Theo Martin, visited the town with his family about fifteen years ago as a young boy. He is now grown up and does not appear in this scene. Madeleine is a different person from Q1’s convenience store owner.

Theo remembers only that the shop was on Rue Rose and sold handmade crafts. His envelope gives no definite shop name, building number, or owner’s name. The address was too vague for the postal worker to identify a destination through the normal delivery process, so the letter was stamped UNDELIVERABLE. Emilia’s note records the sender’s wish for the letter to reach the shopkeeper. After reading it, Bodhi searches Rue Rose for a matching shop and tries the delivery again.

Fifteen years earlier, Madeleine met a shy boy who lacked confidence and gave him a badge set with the town’s distinctive rose stone. She told the boy, “Even an ordinary stone can bloom into a rose.” Madeleine assumed the boy had forgotten this small kindness. In fact, Theo kept the badge with him and drew courage from those words. Now grown up, he returns the badge with a letter saying that he has finally found the courage to pursue his dreams, along with his contact details. Bodhi’s delivery lets Madeleine discover that her encouragement was remembered all along.

The fifteen years refer to the time since Madeleine gave Theo the badge, not to how long the letter has been undelivered. Theo sent it as an adult. No postmark date is shown on the envelope.

### Street and Delivery Location

The craft shop stands on Rue Rose, a horizontal road on the map. The player uses the street sign to identify Rue Rose, searches for a shop selling handmade crafts, and approaches the doorway to ask the owner.

The envelope retains its original vague address. Do not add a precise building number, shop name, or Madeleine’s name: finding the place in person is part of the task.

### Envelope, Emilia’s Note, and Contents

**Envelope:**

```text
To: The owner of the craft shop on Rue Rose
Address: Rue Rose, a shop selling handmade crafts
From: Theo Martin

Postal stamp: UNDELIVERABLE
```

The envelope contains a folded letter and a rose-stone badge. It remains sealed until Madeleine receives it. When she opens it, she discovers the badge first, then unfolds the letter. Theo’s contact details appear on the letter, where Bodhi can see them once it is opened, rather than on the front of the envelope.

UNDELIVERABLE means that the vague address prevented normal delivery. It does not mean that Madeleine refused the letter or that it has been waiting for fifteen years. Madeleine Moreau is her name in the story document; it is not added to the original envelope.

**Emilia’s note:**

```text
The address was too vague. We couldn’t deliver it.
The sender hopes this letter will reach the shopkeeper.
Rue Rose. A shop selling handmade crafts.
Try looking again. Perhaps it can still be found.
```

The note reveals nothing about the badge, the events fifteen years ago, or the letter’s contents. Those details emerge as Madeleine opens the envelope, recognises the badge, and reads the letter.

### 1. Delivering the Letter and Recognising the Badge

Bodhi finds Madeleine and offers the letter. Madeleine opens the envelope, discovers the badge, and recalls its history. The numbered lines below are document references; final dialogue IDs remain to be assigned. All actions and performance beats are design intentions, not implemented animation guarantees.

| Order | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| 1 | Bodhi | Hello. I found a letter that couldn’t be delivered. I think it might be for you. | Offer the letter to Madeleine. |
| 2 | Hotel Owner | For me? Wait… this badge! What’s it doing here? | Accept and open the envelope; discover and take out the badge. |
| 3 | Bodhi | You recognise it? | Look at the badge. |
| 4 | Hotel Owner | Of course! About fifteen years ago, a little boy came here on holiday with his family. Such a shy child. Always keeping to himself, thinking he couldn’t do anything right. | Look at the badge, remembering the boy. |
| 5 | Hotel Owner | I gave him this badge before he left. Told him that even an ordinary stone can bloom into a rose. | Show Bodhi the stone at the centre of the badge. |
| 6 | Hotel Owner | He just kept his head down and took it without a word. I thought he’d forgotten all about it. | Glance down at the badge. |
| 7 | Bodhi | Then this letter… is it from him? | Look toward the letter. |

### 2. Reading the Letter

| Order | Speaker | Dialogue | Action / beat |
|---|---|---|---|
| 8 | Hotel Owner | “You may not remember me, but I’ve kept that badge with me all these years. Whenever I felt I wasn’t good enough, I remembered what you said.” | Unfold the letter and read Theo’s words aloud. |
| 9 | Hotel Owner | “Now I’m grown up, and I’ve finally found the courage to follow my dreams. I wanted you to know… the rose really did bloom.” | Finish reading, then look at the badge in silence for a moment. |
| 10 | Hotel Owner | Oh, that boy… He remembered all along. | Speak softly, still looking at the badge. |
| 11 | Bodhi | It looks like he’s left his contact details too! | Notice the details on the unfolded letter. |
| 12 | Hotel Owner | Has he? Oh, wonderful! If you hadn’t brought me this letter, I might never have known what became of him. | Check the contact details, then look up at Bodhi. |
| 13 | Hotel Owner | Fifteen years… I’d love to see that boy again. | Keep the letter and badge; end the conversation with anticipation. |

### 3. Outcome and Emotional Focus

Madeleine accepts the letter and badge. She learns that Theo has remembered her encouragement all this time and now has a way to contact him again. The scene ends with her wish to see Theo, without confirming that they have already made contact or reunited.

The emotional progression is recognition of an old object, recollection of the encouragement, discovery of its lasting effect, discovery of the contact details, and hope of meeting again. The exact timing of the completion prompt, interaction triggers, and departure behaviour remains to be designed during implementation.
