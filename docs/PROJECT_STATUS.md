# Zuppi · Project status

**26 December 2026 · Enchanted Forest · Both bridge plans completed on the reference phone**

[Play the prototype](README.md#play-the-forest-prototype) · [Implementation and tests](MVP_BACKLOG.md#prototype-status--2026-12-24) · [Visual review](art/reviews/v03/README.md) · [Graphics roadmap](GRAPHICS_ROADMAP.md)

## Where we are

- A child can choose an explorer, help the keeper, uncover the planks, plan the bridge, build it, cross and keep one backpack patch. The adventure, avatar and settings survive a relaunch. This passes in the Editor. The creator completed the two-bundle plan and crossed on the Galaxy S25 FE. On 25 December the finished adventure, avatar and settings survived an app update and relaunch there. The creator then used **New adventure** and finished the three-bundle plan with guided help. The creator also confirmed reopening halfway through a plan, playing in airplane mode and turning between both landscape rotations there.
- Every row of the [recovery matrix](MVP_BACKLOG.md#recovery-matrix) passes in the Editor and on the Galaxy S25 FE, including killing the real app around the moment the bridge is saved.
- A child can now walk by tapping a place instead of using the stick. It is off until chosen under **Settings, Walking**. It passes in the Editor and works on the Galaxy S25 FE at 60 FPS. A child has not tried it.
- Subtitles light up the words on the board while they are spoken, and a simple screen leaves only what a child needs while walking. The game no longer opens on **Paused** after a quick relaunch. All three pass in the Editor and in a check on the Galaxy S25 FE.
- Every label uses Andika, a font made for people learning to read. The board's voice now also [explains each button once](art/button-prompts.png) while a gold ring shows it. Both look right on the Galaxy S25 FE. Nobody has listened to the new prompts there.
- The first Git checkout passed the Editor suites. See the backlog for evidence. The first phone run held 60 FPS for 90 seconds. Comfort and long sessions remain unverified.
- The forest has recorded nature sounds and a harp tune, with separate levels in Settings. The creator found the first, calculated sounds too artificial, so they were replaced. The creator finds the new ones natural. They also passed the creator's check on the Galaxy S25 FE's speaker and headphones. On 26 December the creator found the footsteps too much like knocking and chose softer recorded ones, which have not been heard on the phone.
- The creator approved the [new forest and characters](art/reviews/v03/README.md) on 24 December 2026. Editable sources live in [art/source](../art/source/).
- [Forest A](art/concepts-v1/forest-a.png) guides the walking view. The [home studies](VISUAL_DIRECTION.md#the-feeling-of-coming-home) guide warmth and belonging. The first milestone remains one offline [Repair the Bridge](GDD.md#repair-the-bridge-walkthrough) mission.

## Next session

| Priority | Next action |
| --- | --- |
| Device | Install the build with the new footsteps and listen on the trail and the bridge. The build of `459d758` is on the Galaxy S25 FE. Its [phone checks](MVP_BACKLOG.md#prototype-status--2026-12-24) passed on 26 December 2026, including both **Walk by Tap** fixes and three laps at 60 FPS. The saved adventure is unchanged. Next, the creator plays for a few minutes to judge tapping with a finger and the spoken button prompts. The game turns only when the phone's Auto rotate is on. Find a slower phone to compare. |
| Visual | The creator accepted the [mission views](art/reviews/v04/README.md) on 24 December 2026. Keep the walking controls and turning as they are, by the creator's choice. |
| **Sound, start here** | The [recorded sounds and harp tune](../art/source/Sound/ASSET.md) passed the creator's listening checks. The board now reads each new instruction aloud in a [prototype computer voice](../art/source/Voice/ASSET.md), and **Listen** repeats it. **Read aloud** in Settings turns this off, and **Subtitles** light up the spoken words. The creator chose the voice, Amy, and heard it on the Galaxy S25 FE on 25 December. To hear every line, choose **New adventure** on Pause. Two [AI reviews](educator-review/ai-review.md) improved five lines. Next, a human educator approves the wording with the [one-page sheet](educator-review/bridge-wording.pdf). Record provenance for every sound. Keep every instruction usable without sound. |
| Access | Try **Walk by Tap** on the Galaxy S25 FE with a finger, then with a child who finds the stick hard. Try subtitles and the simple screen with children who need them. |
| Review (E01) | Codex approved the [wording](educator-review/ai-review.md), and its [rights review](RIGHTS_REVIEW.md) cleared the prototype. Next, a human educator reviews the wording and button prompts. Before a store release, replace Unity's launcher icon and add legal notices. A person still approves the art. |
| Gameplay | Ask a child to play the mission. Use **New adventure** between children. |

Keep this page short. Replace the current observation and next action as work advances. Store detailed test results in the [backlog](MVP_BACKLOG.md) and matched screenshots in [visual reviews](art/reviews/).
