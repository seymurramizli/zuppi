# Zuppi · Project status

**26 December 2026 · Enchanted Forest · A treasure trail now continues across the bridge**

[Play the prototype](README.md#play-the-forest-prototype) · [Implementation and tests](MVP_BACKLOG.md#prototype-status--2026-12-24) · [Visual review](art/reviews/v05/README.md) · [Graphics roadmap](GRAPHICS_ROADMAP.md)

## Where we are

- A child can choose an explorer, help the keeper, uncover the planks, plan the bridge, build it, cross and keep one backpack patch. The adventure, avatar and settings survive a relaunch. This passes in the Editor. The creator completed the two-bundle plan and crossed on the Galaxy S25 FE. On 25 December the finished adventure, avatar and settings survived an app update and relaunch there. The creator then used **New adventure** and finished the three-bundle plan with guided help. The creator also confirmed reopening halfway through a plan, playing in airplane mode and turning between both landscape rotations there.
- A child played on the phone on 26 December, built the bridge in under a minute and asked what came next. The creator chose a reading [treasure trail](GDD.md#the-treasure-trail-walkthrough) as the answer. It passes in the Editor and has not been on a phone.
- Every row of the [recovery matrix](MVP_BACKLOG.md#recovery-matrix) passes in the Editor and on the Galaxy S25 FE, including killing the real app around the moment the bridge is saved.
- A child can now walk by tapping a place instead of using the stick. It is off until chosen under **Settings, Walking**. It passes in the Editor and works on the Galaxy S25 FE at 60 FPS. A child has not tried it.
- Subtitles light up the words on the board while they are spoken, and a simple screen leaves only what a child needs while walking. The game no longer opens on **Paused** after a quick relaunch. All three pass in the Editor and in a check on the Galaxy S25 FE.
- Every label uses Andika, a font made for people learning to read. The board's voice now also [explains each button once](art/button-prompts.png) while a gold ring shows it. Both look right on the Galaxy S25 FE. Nobody has listened to the new prompts there.
- The first Git checkout passed the Editor suites. See the backlog for evidence. The first phone run held 60 FPS for 90 seconds. Comfort and long sessions remain unverified.
- The forest has recorded nature sounds and a harp tune, with separate levels in Settings. The creator found the first, calculated sounds too artificial, so they were replaced. The creator finds the new ones natural. They also passed the creator's check on the Galaxy S25 FE's speaker and headphones. On 26 December the creator found the footsteps too much like knocking and chose softer recorded ones, then accepted them on the phone.
- The creator approved the [new forest and characters](art/reviews/v03/README.md) on 24 December 2026. Editable sources live in [art/source](../art/source/).
- [Forest A](art/concepts-v1/forest-a.png) guides the walking view. The [home studies](VISUAL_DIRECTION.md#the-feeling-of-coming-home) guide warmth and belonging. The first milestone is the offline [Repair the Bridge](GDD.md#repair-the-bridge-walkthrough) mission and the treasure trail after it.

## Next session

| Priority | Next action |
| --- | --- |
| **Treasure trail, start here** | Install the `treasure-trail` branch on the Galaxy S25 FE after backing up the save. Check that the finished bridge is still there, follow one trail and measure the frame rate in the far wood. The save becomes version 2, so an older build can no longer open it. |
| Device | The build of `cbad82f`, from before the treasure trail, is on the Galaxy S25 FE. The [phone checks](MVP_BACKLOG.md#prototype-status--2026-12-24) of the build before it, `459d758`, passed on 26 December 2026, including both **Walk by Tap** fixes and three laps at 60 FPS. The saved adventure is unchanged. Next, the creator plays for a few minutes to judge tapping with a finger and the spoken button prompts. The game turns only when the phone's Auto rotate is on. Find a slower phone to compare. |
| Visual | The creator looks at the [treasure trail views](art/reviews/v05/README.md). The creator accepted the [mission views](art/reviews/v04/README.md) on 24 December 2026. Keep the walking controls and turning as they are, by the creator's choice. |
| Sound | The [recorded sounds and harp tune](../art/source/Sound/ASSET.md) passed the creator's listening checks. The board now reads each new instruction aloud in a [prototype computer voice](../art/source/Voice/ASSET.md), and **Listen** repeats it. **Read aloud** in Settings turns this off, and **Subtitles** light up the spoken words. The creator chose the voice, Amy, and heard it on the Galaxy S25 FE on 25 December. To hear every line, choose **New adventure** on Pause. Two [AI reviews](educator-review/ai-review.md) improved five lines. Next, a human educator approves the wording with the [one-page sheet](educator-review/bridge-wording.pdf). Record provenance for every sound. Keep every instruction usable without sound. |
| Access | Try **Walk by Tap** on the Galaxy S25 FE with a finger, then with a child who finds the stick hard. Try subtitles and the simple screen with children who need them. |
| Review (E01) | Codex approved the [wording](educator-review/ai-review.md), and its [rights review](RIGHTS_REVIEW.md) cleared the prototype. Next, a human educator reviews the wording, button prompts and [treasure clues](examples/follow-clues.json). Before a store release, replace Unity's launcher icon and add legal notices. A person still approves the art. |
| Gameplay | Ask a child to play the treasure trail and see whether they notice the note, read the clues or use **Listen**. Use **New adventure** between children. |

Keep this page short. Replace the current observation and next action as work advances. Store detailed test results in the [backlog](MVP_BACKLOG.md) and matched screenshots in [visual reviews](art/reviews/).
