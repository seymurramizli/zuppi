# Mobile UX specification

**Draft 0.1 · Repair the Bridge · Landscape phones and tablets**

The first thing the child sees in the forest is a path, the broken crossing and a keeper who needs help. The first thing they can do is walk in any direction. The player can always put the repair aside and come back.

## From launch to the crossing

| Moment | What the child sees or hears | Action and return behavior |
| --- | --- | --- |
| First launch | A child avatar, Zuppi and a visible Settings control | Choose skin tone, hair and outfit from pictured options. Start with a complete avatar. **Explore** saves the choice. No name, birth date, account or permission prompt |
| Return | Saved avatar and **Continue** | Restore the last safe place. If a board was open, offer **Continue building** and **Explore**. A resolved board offers **Build** when revisited |
| Trailhead | The broken bridge ahead and a path around a fern grove | Let the player walk. Zuppi follows quietly. The grove opens a view of the river even without a quest |
| Near keeper | **Talk**. “The bridge needs new planks. Can you help?” | **Help** or **Later**. Later closes the dialogue with no reminder timer |
| Accepted | “Find the planks by the ferns.” | A cloth cover and bundle symbol identify the stack. **Uncover** marks it found. The planks show for a second before their message covers them. If already found, point straight to the work board |
| Stack found first | Exposed planks. “The keeper might need these.” | Preserve the discovery. **Talk** is still available. No need to revisit the stack |
| Both conditions met | “Plan the bridge.” At the work board show **Plan** or **Continue** | Pause world input. Restore the current plan or offer the two pictured plans |
| Plan solved or demonstrated | Completed equation, groups and **Build** | Allow **Back to forest**. The next visit goes straight to Build |
| Built | A walkable deck, a stitched patch on the backpack and the keeper saying “We can cross again!” | Dismiss immediately or cross. The change persists if the celebration is interrupted |

All copy is English for prototype review. Keep strings, spoken lines and captions together by stable key. Launch locales remain open. Give the child replayable speech for instructions and concise written equivalents for every meaningful sound. Use a silent, still first frame while applying saved settings.

## Exploration

```text
┌────────────────────── safe area ───────────────────────┐
│  [Current objective, when active]              [Pause] │
│                                                        │
│                 clear view of the path                 │
│             Zuppi         player         keeper        │
│                                                        │
│    ( Move )                                [ Talk ]    │
└────────────────────────────────────────────────────────┘
```

- A broad left thumb zone controls camera-relative movement. Small deflection walks and larger deflection runs. Release stops movement. Give the stick a dead zone. No running, jumping or precision steering is required to reach a mission point.
- The camera follows behind and slightly above the child. Aim into the path, avoid clipping through scenery and ease back after an obstruction. Drag empty space on the right to rotate. Offer recenter and adjustable sensitivity. Avoid automatic spins, shake and zoom during feedback.
- The right button shows a verb and matching object outline when a target is in reach. Prefer the nearest eligible target in view. Keep the current target until clearly out of reach or another is deliberately selected. Starting distances for testing are 2 m to engage and 2.5 m to release. Separate interaction areas in the scene.
- A tap activates on release within the target. Sliding out cancels. Movement, camera and action touches retain separate ownership. Walking into a zone never submits an answer or accepts a mission. Cancel all active touches on overlay, focus loss or pause. Require fresh contact on return.
- **Walk by Tap** lets the player tap a place to walk there. It starts off, so a stray touch never moves a child who uses the stick. A still gold ring marks the destination. The explorer goes around obstacles and stops short of the water or an interaction. Tapping the keeper, planks or board walks up to it, and the child still chooses the gold button. A new destination replaces the old one. Direct movement and pause cancel it. A place that cannot be reached leads to the closest one that can. If a tree would leave the view looking steeply down there, the view turns just enough to see again. A view the child has just turned stays. A press may last any length of time and wander by 5% of the screen height, for children with unsteady hands. A longer drag still moves the stick or turns the view.
- Zuppi can turn toward a discovery once. Tap the current objective to hear Zuppi repeat it. Keep Zuppi clear of the work board and the camera, with no collision that can push or trap the avatar.

## The work board

This is the smaller plan after selecting an answer. Each pair of brackets in the middle represents a tied group. The hint and answer controls stay in consistent positions as the question changes.

```text
┌──────────────────────────────────────────────────────────┐
│ [Back to forest]                       [Listen] [Pause]  │
│         How many planks are there altogether?            │
│                                                          │
│                 [ ▮ ▮ ▮ ]    [ ▮ ▮ ▮ ]                   │
│                                                          │
│                   [ 5 ]  ⟦ 6 ⟧  [ 3 ]                    │
│                                                          │
│ [Hint]   [Show me]                             [Check]   │
└──────────────────────────────────────────────────────────┘
```

1. Show two board thumbnails with the exact bundle layouts. After selection, let the child change plans until a submission, hint or demonstration. Freeze exploration controls while the board is open.
2. Selecting a number highlights it with a raised border and a spoken selection label. Save correctness feedback for **Check**. Enable that action only after a choice. Tapping another number changes the choice.
3. On a wrong submission, clear the selection, keep the planks visible and offer the relevant cue from the [learning rules](LEARNING_ARCHITECTURE.md#deterministic-evaluation). Let the child try again, request a hint, see a demonstration or leave. Use no alarm, red cross or countdown.
4. **Hint** first outlines one bundle, then shows the repeated addition. The last hint can be replayed. **Show me** is available as soon as the child picks a plan. It shows the completed example, keeps all groups visible and enables **Build** with the same reward. Each new instruction is read aloud once as it appears. Choosing a number does not repeat it. **Listen** repeats it at any time. Neither counts as a hint. The voice then [explains the buttons](art/button-prompts.png) that are useful now, one at a time: the numbers, **Hint** and **Show me**, then **Check** once a number is chosen, then **Build**. A steady gold ring marks each button as it is named, also with the voice muted. A prompt is given once per visit to the forest, and never for a button the child has already used. It never cuts off the instruction, and nothing follows a hint, so its words stay on the board. **Listen** gives the useful prompts again.
5. After resolution, replace answers with the equation and a short explanation such as “Three planks here and three more make six.” Retain Back and Pause. A double tap must not act on a button that has just appeared. Build first records completion and the reward together, then opens the bridge and plays the optional celebration.

## Clue card

A clue opens on one large card, with Zuppi beside it. The [picture](art/reviews/v05/clue.png) shows it after a wrong place.

- The clue is the largest text on the screen. **Listen** is at the top, **Hint** and **Show me** at the bottom left and **Go and look** in gold at the bottom right. The card closes when the child goes to look. While exploring, the goal shows “Clue 1 of 3” with a **Read** button that opens it again.
- The voice does not read the clue by itself, even with **Read aloud** on, because reading it is the activity. The first card of a visit explains **Listen** once, with a steady gold ring. **Listen** reads the clue at any time.
- Key words are larger as well as colored, so color never stands alone.
- The gold button says **Knock** at a door, **Dig** at a leaf pile while following a clue, and **Look** elsewhere. A place opens for about a second before words cover it. Reduced effects shows it open at once.
- After a treasure, a message offers the next note with **Read** and **Later**. The second half of a double tap on **Back** does nothing.
- If a step cannot be saved, nothing opens. The usual **Retry** and **Explore** message appears, and a later retry brings back the card and the help the child asked for.

## Settings and interruptions

| Preference | Behavior to verify |
| --- | --- |
| Text size and subtitles | Subtitles start on. Words on the board [light up](art/subtitles.png) while they are spoken, even with the voice level at zero. Where the voice says something that is not written, as with “What's three plus three?”, the board adds those words. The sample heard while moving the Voice level has no subtitle. Test 100%, 125% and 150% text. Reflow labels, allow extra lines and keep essential controls reachable |
| Sound | Independent music, effects and voice sliders including zero. **Read aloud** is on at first, because a child who cannot read yet may never find **Listen**. Off keeps the voice for **Listen** only. Written instructions, picture cues and feedback work with all three muted. The levels are on the Sound tab. Effects are named **Sounds** there because **Effects** already means visual effects. A level is hidden while there is nothing to hear. The bottom of the tab credits the people who made the recordings |
| Reduced motion and effects | Independent toggles. Replace camera flourishes, bouncing hints, particles and the build sequence with still highlights and the finished deck. Preserve ordinary locomotion and a steady follow camera |
| Simplified display | **Screen, Simple** in Settings. Suppress ambient callouts and decorative movement. Keep one objective, the current verb, pause, help and essential feedback. While walking, [Settings and Recenter are hidden](art/simple-screen.png) and Pause still leads to Settings. The view eases back behind the child as they walk. The forest, river and keeper hold still, and Zuppi does not point out the ferns. **Effects** still decides how the bridge is built |
| Controls | Larger targets, camera sensitivity, recenter and Walk by Tap. Settings has **Display**, **Walking**, **Sound** and **Words** tabs and opens on Display. Words holds Read aloud and Subtitles. It is reachable from the first screen and Pause |

**Pause** freezes movement, input, dialogue and instruction audio. Offer Resume, Settings, New adventure and, on the board, Back to forest. Restore exactly the pending choice and feedback. Backgrounding also pauses, except on the first explorer screen, where nothing moves and there is nothing to resume. On return to the forest require an explicit resume so an accidental touch cannot move the child. Saving happens at meaningful changes throughout play.

**New adventure** appears on Pause once a child has started exploring. It asks “This adventure will be gone. Start a new one?” **Keep mine** is the gold button, and Back or leaving the app also keeps the adventure. A double tap on New adventure must not land on **Start new**. A new adventure returns to the first explorer screen and keeps the settings, so nobody loses large text or reduced effects. If it cannot be saved, the old adventure stays.

| Failure | Visible recovery |
| --- | --- |
| Audio unavailable | Keep the full written prompt and visual cues. Hide unavailable replay. No repeated error popups |
| Board data unavailable | “The plan isn't ready yet.” Offer **Try again** and **Explore**. Keep the discovery and any saved attempts |
| Write fails | “We couldn't save yet.” Keep the pending action in memory. Offer **Retry**. Allow continued exploration with a visible unsaved indicator. Never confirm a saved reward before the write succeeds |
| Save cannot be read | Preserve existing data and show a calm recovery screen with retry and a request for a grown-up. Never silently reset |
| No connection | Everything in this mission works locally. No connection dialog |

## Fit and playtest checks

Proposed starting values use logical units. Calibrate them against physical devices. Start with 56 × 56 dp on Android or 56 × 56 pt on iOS for primary actions, 48 × 48 for secondary actions and 8 units of clear separation. Verify touch regions independently of icon size. Keep the movement thumb zone comfortably larger. Use a high-contrast solid backing behind text over scenery.

- Inspect both landscape rotations at 16:9, a narrow-height phone with a cutout and a 4:3 tablet. Repeat with maximum text and large controls together. On short displays put the board and choices beside each other. Allow scrolling for settings and explanations. Keep the task, groups and active response controls visible together.
- Walk and turn while tapping Talk. Drag off Check. Hold a finger during Resume. Test accidental double taps, screen edges and simultaneous touches. No accidental acceptance, answer or reward should result.
- With sound muted, reduced effects and simplified display, find the keeper, uncover the stack, leave after a hint, reopen, finish with Show me and cross. Repeat without hints and compare the reward.
- Test the discovery-first route and a full lap without accepting. Observe whether the player finds the path, can explain the next action and can leave the board without coaching. With appropriate parent permission, test comprehension and comfort with children of different reading and motor abilities. Record design issues without personal identifiers or recordings.

**History** · 26 December 2026 added the clue card, the button prompts, the Andika font, the sound credits, Subtitles, the Simple screen, the Words tab and the explorer screen's rule for leaving the app. 25 December 2026 added Walk by Tap, the Settings tabs, Read aloud and the double-tap rule on the board. 24 December 2026 added New adventure. 0.1 covers the proposed mission flow, accessible interaction and recovery.
