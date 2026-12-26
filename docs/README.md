# Zuppi project documentation

**Resuming work?** Open [project status](PROJECT_STATUS.md) for the next action and the [treasure trail review](art/reviews/v05/README.md) for the latest Unity captures.

Start with the [repository instructions](../AGENTS.md), [product requirements](PRD.md) and [game design](GDD.md). The first milestone is **[Repair the Bridge](GDD.md#repair-the-bridge-walkthrough)** in a small section of the Enchanted Forest. It tests whether a child enjoys exploring and helping the keeper even when they need help counting the planks.

For the look and feel of Zuppi, open the [visual direction and concept gallery](VISUAL_DIRECTION.md). Start with [forest A](art/concepts-v1/forest-a.png) and the explorer's home [by day](art/concepts-v1/home-day.png) and [on a rainy night](art/concepts-v1/home-rain.png).

## Play the forest prototype

Open [game/](../game/) in Unity **6000.7.1f1**. In the Project window, open [Assets/Scenes/EnchantedForest.unity](../game/Assets/Scenes/EnchantedForest.unity) and press **Play**. Select a landscape Game view and click inside it to give it focus.

On [**Your explorer**](art/explorer-picker-prototype.png), tap a skin tone, hairstyle, hair color or outfit to see the change. You can also keep the starting look. Choose **Explore** to turn toward the bridge with Zuppi. The prototype starts with the picker each time you press Play. Your explorer, settings and adventure are saved on this computer or phone.

| Action | Keyboard and mouse | Touch |
| --- | --- | --- |
| Move | WASD or arrow keys. Hold Shift to walk | Drag on the left. Move farther to run |
| Walk to a place, after choosing **Tap** in Settings | Click it | Tap it |
| Turn the camera | Drag horizontally on the right | Drag horizontally on the right |
| Face the way the explorer is looking | R or Recenter | Recenter |
| Talk, look, uncover or plan | E or click the gold button | Tap the gold button |
| Return from a message | Escape or Back | Back |
| Pause or continue | Escape while walking, Pause or Resume | Pause or Resume |
| Change controls or display | Settings, then Done or Escape | Settings, then Done |
| Start a new adventure | Pause, New adventure, then Start new | Pause, New adventure, then Start new |

Follow the left trail and watch Zuppi turn toward the fern clearing. Approach the covered planks. When gold corners appear, choose **Uncover** at the bottom right. Turn right along the river and **Talk** to the keeper, who asks for help. Once you have found the planks and agreed to help, choose **Plan** at the work board. Pick a plan, count the planks and **Check**. **Hint** and **Show me** are always available. **Build** repairs the bridge, and you can cross it. Every step is optional, and you can find the planks or meet the keeper first.

Across the bridge, **Read** the note in the basket to start the [treasure trail](GDD.md#the-treasure-trail-walkthrough), or explore the wood without it. Read the clue, choose **Go and look**, then **Knock**, **Look** or **Dig** at the place you think it means. **Read** beside “Clue 1 of 3” opens the clue again. There are three trails, and the first treasure brings a second patch.

**New adventure** on the Pause screen replaces the explorer, mission and patch, for example when another child plays on the same phone. It asks first and keeps your settings. The old adventure cannot be brought back. To clear the settings too, close Play and delete the `Saves` folder inside Unity's [persistent data folder](https://docs.unity3d.com/ScriptReference/Application-persistentDataPath.html) for Zuppi.

Sliding off a button cancels the tap. On a gamepad, use the top face button to interact and the right face button to go back.

Open **Settings** on the picker, while exploring or from **Pause**. Try 100%, 125% or 150% text, larger controls, reduced effects and a simple screen on the **Display** tab. **Simple** leaves only the goal, Pause, the stick and the action button while walking, and holds the forest still. Pause still leads to Settings. **Walking** has three camera speeds and **Walk by**. Choose **Tap** there to walk by touching a place. A [gold ring](art/tap-to-walk.png) shows where the explorer is going. Touch the keeper, planks or work board to walk up to them, then use the gold button. The stick still works and takes over at once. Reduced effects hide the river highlights and remove button fades. **Sound** has separate **Music**, **Sounds** and **Voice** levels. Slide one all the way left to turn it off. On the **Words** tab, **Read aloud** speaks each new instruction on the work board. Turn it off to hear only what you ask for with **Listen**. **Subtitles** light up the words on the board while they are spoken. Closing Settings returns you to the screen you came from.

## Reading guide

| Document | Status | Use it to answer |
| --- | --- | --- |
| [Product requirements](PRD.md) | Baseline 1.3 | Who is the game for and which features belong in each milestone? |
| [Game design](GDD.md) | Baseline 1.3 | How does the world feel and what does a complete first mission include? |
| [Technical architecture](TECHNICAL_ARCHITECTURE.md) | Draft 0.15 | How do the Unity client, rules, content and recovery fit together? |
| [Learning architecture](LEARNING_ARCHITECTURE.md) | Draft 0.3 | What does the child practice and what evidence can one activity provide? |
| [Art bible](ART_BIBLE.md) | Draft 0.6 | What should the [companion](art/zuppi-seed-glider-v1.png), characters, path and bridge look like on a phone? |
| [Graphics roadmap](GRAPHICS_ROADMAP.md) | Draft 0.1 | Which views, measurements and play checks will show whether each change helps? |
| [Asset pipeline](ASSET_PIPELINE.md) | Draft 0.1 | How do we take a reference through Blender, Unity import, measurement and approval? |
| [Mobile UX specification](UX_SPECIFICATION.md) | Draft 0.1 | What happens on each screen, when the player asks for help or when play is interrupted? |
| [MVP backlog](MVP_BACKLOG.md) | Draft 0.20 | What should be built first and what evidence will demonstrate readiness? |

The [equal-groups example](examples/equal-groups.json) and its [schema](examples/equal-groups.schema.json) support design review and [automated checks](LEARNING_ARCHITECTURE.md#check-the-fixture). The [reading clues](examples/follow-clues.json) have their own [schema](examples/follow-clues.schema.json). All are unpublished teaching material. The [art study and prompt](ART_BIBLE.md#provenance) are for prototype review.

## Decision record

- **Visual preparation · 2026-12-24** — Review adventure, companionship, discovery and belonging in the forest. Use matched gameplay captures and an F06 phone baseline to guide art. The [sample workflow](ASSET_PIPELINE.md#first-import) and production budgets await testing.
- **Accepted scope** — One offline forest mission, a customizable avatar, Zuppi, one NPC, mobile third-person exploration, one mathematics activity with two levels and hints, one reward and local recovery.
- **Treasure trail · 2026-12-26** — After a child finished the bridge quickly and asked what came next, the creator chose a reading trail across the bridge, with clues in short sentences.
- **Visual preference · 2026-12-24** — Use [A's warm, cinematic forest](VISUAL_DIRECTION.md) as the visual benchmark. The home scenes guide the sense of belonging. The first milestone stays in the forest.
- **Proposed for testing** — The seed glider, otter keeper, discovery loop, work board, group sizes, worked solution, bridge patch, controls and save design. Review these against the playable experience.
- **Editor and rendering** — Use Unity 6.7 LTS `6000.7.1f1` with URP. See [editor verification](TECHNICAL_ARCHITECTURE.md#first-import-and-verification). The reference phone is the Galaxy S25 FE.
- **Before publication** — Review educational content, accessibility, asset rights, privacy and [launch decisions](PRD.md#19-open-decisions). No cloud provider, release market or monetization model has been selected here.

Read the relevant documents before proposing or implementing a change. Raise material conflicts for a decision. Update the affected document and its version history when a decision changes. Keep implementation status and test evidence separate from design intent.
