# Technical architecture

**Draft 0.15 · Playable vertical slice · Forest, bridge mission, treasure trail and local saves**

Build one local Unity client for [Repair the Bridge](GDD.md#repair-the-bridge-walkthrough). The same installed build must start in airplane mode, support either order of discovery, recover a partly answered board and open the bridge exactly once. Those four behaviors drive the architecture.

## Editor and project setup

**Selected editor** — [Unity 6.7 LTS](https://unity.com/releases/unity-6), [6000.7.1f1](https://unity.com/releases/editor/whats-new/6000.7.1f1). The [project version](../game/ProjectSettings/ProjectVersion.txt) records revision `d6f3d73be958` from Unity's [release metadata](https://services.api.unity.com/unity/editor/release/v1/releases?version=6000.7.1f1&limit=1). Use this patch for development and checks. Review known issues before building and request approval before upgrades.

Open the existing [game directory](../game/) in Unity Hub with this exact editor. [EnchantedForest](../game/Assets/Scenes/EnchantedForest.unity) is the first enabled scene. See [play instructions](README.md#play-the-forest-prototype). The original [SampleScene](../game/Assets/Scenes/SampleScene.unity) remains available with its build entry disabled.

### Template and packages

The project was prepared directly from Unity's [Universal 3D template](https://docs.unity.com/en-us/engine/6000.7/manual/render-pipelines/universal-render-pipeline/introduction/installing-and-configuring-urp/creating-a-urp-project/creating-a-new-project-with-urp), package [com.unity.template.urp-blank 17.3.2](https://packages.unity.com/com.unity.template.urp-blank). The archive matched registry checksum `bfa4a72c6b50dff42113ce6ae56f4e88e369e67e`. The [template license](../game/UnityTemplateLicense.md) accompanies the source. The scene, renderer assets, profiles and their metadata retain Unity's original GUIDs. Library caches, tutorial assets, IDE integrations and the collaboration package were excluded.

The [Unity-generated lockfile](../game/Packages/packages-lock.json) resolves all four direct dependencies at the versions requested by the [manifest](../game/Packages/manifest.json). Unity Test Framework 1.9.0 and the 3D physics module are transitive dependencies.

| Package | Version | Role |
| --- | --- | --- |
| Universal Render Pipeline | 17.7.0 | Android and iOS select the Mobile quality tier. Standalone selects PC. Each tier assigns its own renderer |
| Input System | 6.7.0 | Project-wide Player and UI maps |
| Unity UI | 2.7.0 | UI input and on-screen controls |
| Vector Graphics module | 1.0.0 | Template's built-in support for vector UI |

The project-wide Player map supplies Move, gamepad Look and Interact. The UI map supplies Cancel and independent pointer events for the left movement zone, right camera zone and buttons. The right zone requires a drag, so moving the mouse over the game leaves the camera still. The project uses the Input System backend and retains the original action asset.

The prototype uses `Zuppi` for the company and product fields, a new local product GUID and `com.zuppi.prototype` for development builds. Confirm the publisher and release identifiers before distribution. Keep both landscape rotations enabled. Cloud linking, analytics submission and ads initialization are disabled in the project settings. Check device behavior before child testing.

### First import and verification

On 2026-12-23, Unity 6000.7.1f1 on Apple silicon imported the template, generated the lockfile and migrated the URP assets and editor settings. A temporary Play Mode check loaded SampleScene, checked its components, the project actions and URP global settings, and loaded both renderer assets. Standalone used PC quality. The copy reopened without further changes to project files.

Run the [rules tests](../game/Assets/Zuppi/Tests/EditMode/) in the Test Runner's EditMode tab and [ForestWalkTests](../game/Assets/Zuppi/Tests/PlayMode/ForestWalkTests.cs) in PlayMode. For a clean import, copy `Assets/`, `Packages/`, `ProjectSettings/` and the template license into a fresh `game/` directory. Copy [docs/examples/](examples/) alongside it at `docs/examples/` so Edit Mode reads the same fixture as design review. Keep the generated metadata with the assets and exclude caches and logs. For F06 select a reference phone, install the appropriate platform module, check both landscape rotations and profile the route.

### Forest exploration prototype

[ForestWalk](../game/Assets/Zuppi/Exploration/ForestWalk.cs) binds the scene references and coordinates the picker, exploration, messages, settings and pause. Each drag surface accepts one pointer until release or cancellation. Losing focus pauses the walk and clears both gestures. Resume requires fresh gestures and a neutral keyboard or stick before held inputs can move the player again.

[AvatarPicker](../game/Assets/Zuppi/Exploration/AvatarPicker.cs) frames the two forest characters in the safe area with the existing camera. [ExplorerAppearance](../game/Assets/Zuppi/Exploration/ExplorerAppearance.cs) switches hair shapes and shared materials on the explorer. The hairstyle buttons match the prefab's hairstyle groups in order. Settings and suspension preserve these choices. Explore restores the trail camera and enables walking. Saved option IDs restore the last explorer. An ID that no longer exists falls back to the starting choice.

The walker uses a CharacterController on level ground. [TrailCamera](../game/Assets/Zuppi/Exploration/TrailCamera.cs) keeps the walking direction separate from the view. Pulling the stick back turns the walking direction 180° once and the view eases around behind the explorer. Steering sideways turns both together, scaled by the camera speed setting. A look drag pauses that turn for 1.2 seconds. The camera follows a smoothed pivot, shortens its distance at obstacles and rises in tight spaces. The explorer and invisible boundaries use Unity's Ignore Raycast layer so they block movement without obstructing the camera. The river boundaries stay when the gap barrier opens.

**Simple screen** is a choice in [ForestSettings](../game/Assets/Zuppi/Exploration/ForestSettings.cs). It hides Settings and Recenter while walking, moves the goal into their corner, stops the keeper's animation and shares the still forest with reduced effects.

**Leaving the app** pauses the forest. The explorer screen stays as it is, apart from closing Settings and dropping a held press. Android can report a loss of focus while the game is still opening, and ForestWalk ignores it until the scene is ready.

**Tap to walk** is off until someone chooses it in Settings. The drag surfaces then hold back until a finger has clearly moved, and report a tap if it never does. [TrailGuide](../game/Assets/Zuppi/Exploration/TrailGuide.cs) turns the tap into a place and steers through the same path as the stick, so walking speed and camera turning match. [TrailMap](../game/Assets/Zuppi/Exploration/TrailMap.cs) finds the way over 25 cm squares checked against the scene's colliders. It is made when the choice is turned on and again when the bridge opens. On the development Mac that takes about 7 ms and a tap takes 1 to 4 ms. A small search was enough here, so Unity's navigation package was not added. The ring shows through plants up to 1 m in front of it. That distance shrinks to nothing as the explorer or Zuppi comes close, so it never covers their legs. If a walk ends with something right behind the explorer, the camera turns the least it can to find room, up to 30° beside a landmark. [BuildGuide](../game/Assets/Zuppi/Editor/BuildGuide.cs) places the ring and [BuildSettings](../game/Assets/Zuppi/Editor/BuildSettings.cs) arranges the Settings tabs. Saves from before this choice load with the stick.

[TrailWalker](../game/Assets/Zuppi/Exploration/TrailWalker.cs) and [CompanionMotion](../game/Assets/Zuppi/Exploration/CompanionMotion.cs) pass actual travel speed to the Animators. Animation never moves a character. [BuildForest](../game/Assets/Zuppi/Editor/BuildForest.cs) regenerates the visible forest under **Forest art** and leaves colliders on their original roots. Run it after changing the forest kit and expect hand edits under that object to be replaced. [FramePacing](../game/Assets/Zuppi/Exploration/FramePacing.cs) requests 60 FPS and logs frame times in development builds. [AndroidBuild](../game/Assets/Zuppi/Editor/AndroidBuild.cs) writes a test APK to `game/Builds/`. Unity 6000.7.1f1 cannot read the package list from Android command-line tools 24.0 and reports Platform Tools as 0.0. Point its Android SDK setting at an SDK whose `cmdline-tools/latest` is 21.0.

[ForestFocus](../game/Assets/Zuppi/Exploration/ForestFocus.cs) chooses the nearest visible landmark within 2 m, measured horizontally from the player to the collider center. It retains that target while visible within 2.5 m. A single gold button and four corners identify the action and its target. [TrailButton](../game/Assets/Zuppi/Exploration/TrailButton.cs) cancels a press on exit or disable. Focus checks the target again after movement before opening a message. It returns the chosen landmark. [BridgeStory](../game/Assets/Zuppi/Exploration/BridgeStory.cs) decides what the visit does.

### Mission in the forest

[BridgeStory](../game/Assets/Zuppi/Exploration/BridgeStory.cs) is the only scene component that advances the mission. It asks [BridgeSession](../game/Assets/Zuppi/Rules/BridgeSession.cs) for a candidate, saves it through [StorySaver](../game/Assets/Zuppi/Exploration/StorySaver.cs) and [ForestJournal](../game/Assets/Zuppi/Exploration/ForestJournal.cs) and then updates the scene. If the save fails it keeps the candidate, offers Retry and leaves exploration open. Pausing or leaving the app tries that save again. What the change shows, such as the finished bridge, waits until the child resumes.

- [TreasureStory](../game/Assets/Zuppi/Exploration/TreasureStory.cs) does the same for the [treasure trail](GDD.md#the-treasure-trail-walkthrough) with [TreasureSession](../game/Assets/Zuppi/Rules/TreasureSession.cs). BridgeStory passes it every visit across the bridge. Both share one StorySaver, so only one change can wait to be saved.
- [ClueCard](../game/Assets/Zuppi/Exploration/ClueCard.cs) shows a clue and reports taps. [ClueSpotView](../game/Assets/Zuppi/Exploration/ClueSpotView.cs) opens a door or chest. [BuildTreasure](../game/Assets/Zuppi/Editor/BuildTreasure.cs) places the wood's edges, clue places, basket note and card. BuildMission runs it.
- If the [clues](../game/Assets/Zuppi/Content/follow-clues.json) are missing or invalid, the wood stays open to explore and the saved trail is left as it was.
- [NotePanel](../game/Assets/Zuppi/Exploration/NotePanel.cs) shows messages with one or two answers. [PlanBoard](../game/Assets/Zuppi/Exploration/PlanBoard.cs) shows the activity and reports taps. [BundlePicture](../game/Assets/Zuppi/Exploration/BundlePicture.cs) and [BridgeDeck](../game/Assets/Zuppi/Exploration/BridgeDeck.cs) both draw their counts from the chosen plan.
- One solid surface carries the child as soon as the bridge is built. Plank animation is decoration. Reduced effects shows the finished deck at once.
- [BuildMission](../game/Assets/Zuppi/Editor/BuildMission.cs) places these objects and can run again. Expect hand edits to the objects it makes to be replaced. Rebuilding the forest art runs it too.
- The bundled [activity](../game/Assets/Zuppi/Content/equal-groups.json) is a copy of the reviewed [fixture](examples/equal-groups.json). A test fails if they differ.
- **New adventure** on Pause has its own NotePanel, so a paused message or board stays as it was. ForestJournal first saves a fresh snapshot with the current preferences. Only then does ForestWalk reload the scene. The older save slot still holds the previous adventure until the next save, which happens at Explore.
- Buttons on the board ignore presses for half a second after its screen changes or a message uncovers it, because **Hint** and **Show me** appear where the smaller plan was. The second half of a double tap does nothing.
- If the bundled plan is missing, unreadable or for another version, the forest stays open, the board offers **Try again**, and nothing is saved for that session, so the files stay as they were.
- Tests set `ForestJournal.Folder` to a temporary folder. Never run them against a real save.

[TrailCompanion](../game/Assets/Zuppi/Exploration/TrailCompanion.cs) turns toward the focused landmark or a nearby fern in the clearing. The fern has no interaction button. Zuppi checks for free space on either side and glides behind the explorer when changing sides. If separated by more than 3 m and out of sight, Zuppi rejoins from behind the explorer. The glider has no collider and cannot push the player or activate a discovery.

[ForestSettings](../game/Assets/Zuppi/Exploration/ForestSettings.cs) applies each saved choice at launch and saves it again when it changes. Opening Settings or reading a message clears walking and camera gestures. Pause preserves an open message. Backgrounding from Settings returns to Pause and requires a fresh Resume, or to the explorer screen before Explore.

### Sound

Sound never changes the game. If a sound is missing, the game logs a warning, hides that level and plays on.

- [ForestSounds](../game/Assets/Zuppi/Exploration/ForestSounds.cs) plays the dawn background, river, birds, footsteps and planks. The river source stays at the point of the water nearest the camera. TrailWalker reports a step each time the walk or run animation plants a foot, and every second step plays more quietly. BridgeDeck reports each plank as it settles.
- [ForestMusic](../game/Assets/Zuppi/Exploration/ForestMusic.cs) plays the harp tune once, rests for a minute and plays it again. It is softer while the board is open.
- [BoardVoice](../game/Assets/Zuppi/Exploration/BoardVoice.cs) reads the board's words when they change or the board opens, and again when a child taps **Listen**. PlanBoard names the line and a recording with the same name plays. A missing recording hides **Listen** for that line only. Turning **Read aloud** off in Settings leaves only Listen. Music and forest sounds step back while it speaks, unless the voice level is 0. Listening is not a hint and is not recorded. PlanBoard also lines up the button prompts to follow. BoardVoice plays them in order and drops them when the words change, the board closes or a level is tried in Settings. Which prompts were heard is kept in memory only, so a relaunch or a new adventure explains the buttons again.
- **Subtitles** use the same line names. PlanBoard lights the question or cue while BoardVoice says it, whatever the voice level, and writes the one kind of line whose words are not already on the board.
- Pause and backgrounding are quiet and freeze a spoken line. Settings keeps the forest audible so a child can hear the level they choose. Sounds ease in at launch and after a pause.
- The three levels run from 0 to 10. They are saved when Settings closes or the app is suspended, not during the drag. Read aloud and Subtitles are saved at once. Saves from before sound, Read aloud, Subtitles or the Simple screen load with the starting choices.
- [BuildSounds](../game/Assets/Zuppi/Editor/BuildSounds.cs) sets the import options and places the sources, Listen button, subtitle lights and button rings, then runs BuildSettings for the sliders and the Words tab. It can run again.
- [BuildFont](../game/Assets/Zuppi/Editor/BuildFont.cs) gives every label in the scene and explorer picker the bundled font, and makes room for it. Other builders copy the font from an existing label, so run it first after replacing the font.
- The manifest now includes Unity's built-in `com.unity.modules.audio`. Without it the project cannot play sound. No third-party package was added.

## Responsibilities and dependencies

Use one forest scene, reusable prefabs and an explicit scene entry point. Assign the player, camera, companion, keeper, stack, work board, bridge and UI through serialized references. Validate them before enabling input. Keep domain rules in plain C# so tests can exercise them without loading a scene.

| Responsibility | Owns | Boundary |
| --- | --- | --- |
| Learning | Validate a definition, select a variant, evaluate submissions and hints, return evidence | Inputs are definition, session and action. Outputs are updated session and feedback code. No Unity or mission dependency |
| Adventure | Discovery, mission eligibility, building, reward ownership | Receives an activity resolution. Never reads the number of mistakes or hints |
| Session | Route player intent, coordinate the two rule sets and save a consistent snapshot | Single writer. Exposes state to presentation only after validation |
| Unity presentation | Movement, camera, companion, interaction focus, board, settings, animation and audio | Translate gestures into actions and render state. Animation callbacks never award progress |
| Local storage and content | Load bundled definitions, persist versioned data, validate and recover | Supply data to the session. Keep paths, serialization and file operations here |

Organize code by these responsibilities under `game/Assets/Zuppi/` as features arrive. Keep editor-only validation and tests out of the player. Begin with a plain rules assembly, a Unity-facing assembly and corresponding test assemblies. Avoid a service per row. Pass a content definition and a save implementation explicitly to the session.

### Scene startup and input

Load settings before starting audio. Validate serialized references and bundled content. Load a compatible save or start avatar selection on a genuinely new installation. Apply the bridge, patch, uncovered stack and interaction prompts from saved state before placing the player at a safe landmark. Restore a suspended activity through Continue. If only the board is unavailable, retain play on the forest loop.

Only one input context owns a gesture. Exploration allows movement and a focused interaction. Dialogue and board consume UI actions. Pause suspends the active context. On focus loss cancel touches and movement before resuming. The companion follows a reachable offset and yields the path. Catch it up out of view if it gets stuck. It never blocks the player or drives mission transitions.

## Mission rules

[BridgeSession](../game/Assets/Zuppi/Rules/BridgeSession.cs) coordinates [BridgeMission](../game/Assets/Zuppi/Rules/BridgeMission.cs) and [EqualGroupsSession](../game/Assets/Zuppi/Rules/EqualGroupsSession.cs) in the plain C# `Zuppi.Rules` assembly. The prototype binds `forest.repair-the-bridge` to `math.equal-groups.total` revision 1 and the reward `patch.bridge`. The adventure derives the objective from discovery, acceptance, resolution and completion. Only the learning rules inspect hint and error counts.

Actions return a new session when something changes. Invalid actions return the current session. Keep the candidate separate until saving succeeds. Only an open board accepts answers or Build. The [forest scene](#mission-in-the-forest) follows this rule.

| Action | Precondition | Durable change |
| --- | --- | --- |
| Accept | Keeper offers help | Set `accepted`. Preserve any earlier discovery |
| Later | Keeper offers help | Return to the forest. Keep any earlier discovery |
| Uncover stack | Stack in reach | Set `foundStack` once, even before acceptance |
| Open plan | Accepted and found, bridge incomplete | Create or resume the bound activity. If resolved, show Build |
| Select, hint or check | Active unresolved plan and valid action | Apply [learning rules](LEARNING_ARCHITECTURE.md#deterministic-evaluation). Keep the pending session or one final result |
| Show me | Active unresolved plan | Record the guided result. Enable Build |
| Leave board | Board open | Close the board and keep session or result |
| Build | Both flags set, activity resolved and bridge incomplete | Commit completion and the unique bridge patch together. Retain the chosen plan |
| Revisit or replay event | Already applied or out of order | Keep current state. Never consume the stack or grant a second patch |

[TreasureSession](../game/Assets/Zuppi/Rules/TreasureSession.cs) binds `forest.treasure-trail` to `reading.follow-clues` revision 1 and the reward `patch.trail`. It needs a finished bridge. Its actions are finding the note, following it, Hint, Show me, Listen and looking at a place, under the [clue rules](LEARNING_ARCHITECTURE.md#reading--follow-the-clues). Solving a clue starts the next one in the same step, and the end of a trail waits for the child. The patch follows from the first finished trail, so it cannot be granted twice.

The walkable deck, its plank pattern, keeper dialogue and visible patch are projections of the committed state. Leaving during a celebration always restores a completed bridge. An invalid submission cannot open a crossing. A guided result can.

## Saving and recovery

`BridgeSession.Record` captures the mission, board and learning state. `TryResume` validates the binding, evidence and reward together before returning a session. An interrupted offer returns to exploration. [SaveStore](../game/Assets/Zuppi/Saves/SaveStore.cs) keeps the snapshot in two JSON slots under the app's private `Saves` folder. [SnapshotCodec](../game/Assets/Zuppi/Saves/SnapshotCodec.cs) reads and writes each field explicitly and rejects unknown values. It tells these cases apart when it opens the slots:

| Slots | What happens |
| --- | --- |
| Both files are absent | First launch. If an adventure appears later in the session, as when storage was not ready, nothing is written over it. **Save again** or **New adventure** opens it |
| One is damaged | Recover from the other and replace the damaged one |
| One cannot be opened | Recover from the other and keep saving there. The blocked file is left alone, and newer play wins once both open again |
| Either needs a newer save format or another version of the activity | Keep both files and ask for a grown-up |
| None can be read | Keep the files and ask for a grown-up |

The save format is version 2, which added the treasure trail. Version 1 saves open with the trail not started and are written as version 2 at the next change. An older build asks for a grown-up when it meets a version 2 save and leaves it alone, so don't install one over a newer adventure.

Writes run on the main thread at each checkpoint. Measure their cost on the phone.

Use one anonymous local save for the prototype. Keep data in app-private storage. Never write it to project assets or diagnostics. A later parent-managed profile model needs its own migration and privacy review.

| Part of snapshot | Minimum data |
| --- | --- |
| Envelope | Save schema version, increasing generation and bound content revision |
| Player | Avatar option IDs, last safe landmark and accessibility preferences |
| Adventure | Mission ID, acceptance, stack discovery, completion and owned reward IDs |
| Treasure trail | Mission and activity IDs, revision, whether the note was found, owned patch, the clue being followed with the places tried and help used, and one result for each solved clue |
| Learning | Definition ID, variant ID when chosen, hint step, submitted and error counts, selection and feedback while pending, outcome after resolution |
| Resume | Whether the board was open, so a child can return there or resume exploring |

- Checkpoint on avatar confirmation, preference changes, reached landmarks, mission actions, hint, selection, submission, exit and build. Flush pending writes on pause. Unexpected termination must recover from the last durable change without depending on a quit event.
- Serialize writes in generation order. Write a temporary snapshot in the same directory, flush, close and validate it. Replace the older of two save slots with the new file using a same-volume rename. Preserve the previous good slot. Test these operations on both target filesystems. Ignore unfinished temporary files at startup.
- Read both slots and validate structure and cross-field rules. A completed bridge requires both flags, a resolved plan and exactly one patch. An unfinished mission cannot own the patch. Load the highest valid compatible generation. A corrupt latest slot triggers recovery from the previous valid one with a visible notice.
- If a newer schema or missing content revision is encountered, preserve the data and offer recovery. Do not silently downgrade it. Run explicit migrations on a copy and validate before replacement. If neither existing slot is readable, keep the files and show recovery, distinct from first launch.
- On write failure retain the pending state, indicate unsaved progress and offer retry. Keep exploration available. Block further changes to the affected transaction until it is retried. Publish Build and its reward only after the save succeeds.
- Store only the current session and result needed for this prototype. Exclude identity, recordings, event streams and device identifiers. Keep the data local for the life of the playtest and clear both slots, temporary files and preferences on an authorized test reset. Verify device backup behavior before child testing. Define parent deletion and retention before introducing accounts.

## Performance and verification

[PRD §3](PRD.md#3-platforms-and-technical-targets) targets 60 FPS with a stable 30 FPS fallback. The corresponding frame intervals are about 16.7 ms and 33.3 ms. Until a physical reference device and quality tier are agreed, these are targets. There are no measured results yet.

1. Record build, model, OS, rendering resolution, quality tier and thermal conditions. Measure cold launch separately. Repeat a warmed route from trailhead through grove, board, build and crossing three times. Include a return from background.
2. Capture CPU and GPU frame time, frame pacing, peak memory and allocation spikes. Report median and 95th percentile, separate loading from play and investigate sustained misses or repeatable hitches. Set memory and loading budgets from the first captures.
3. Reduce shadow distance, foliage density and effects before compromising text, interaction zones or visible group counts. Repeat with reduced stimulation on. Keep measurements from physical devices separate from editor observations.
4. Run deterministic tests, interruption and corruption cases, Play Mode flows and device checks in the [backlog](MVP_BACKLOG.md). Check that the release build works from first launch without connectivity and never asks for credentials or microphone access.

## After the slice

When synchronization is approved, keep a trusted server responsible for authorized progress transitions. Test duplicate delivery, stale revisions, different offline histories and deletion before enabling a sync queue. A local reward ID should remain deduplicable. Do not merge learning attempts by last-write-wins or treat an uploaded save as authoritative. Resolve the identity, conflict and retention policy before designing the wire format.

Keep parent access, content publishing, educational records and any future AI orchestration logically separate within a modular backend. PostgreSQL, TypeScript services and a Next.js parent interface remain candidates. Supabase and AI providers are unselected. Any AI calls belong behind server-side controls with reviewed content and an offline fallback.

## Version history

- **0.15** — Added the treasure trail, StorySaver and save version 2.
- **0.14** — Added the camera's search for room after a tap and the ring's shrinking reach.
- **0.13** — Added the button prompts and the bundled font.
- **0.12** — Added subtitles, the Simple screen and leaving the app from the explorer screen.
- **0.11** — Added tap to walk and the Settings tabs.
- **0.10** — Documented recovery from blocked, returning and unsupported saves, saving on pause and double taps on the board.
- **0.9** — Added Read aloud.
- **0.8** — Added forest sounds, music, the board voice, their saved levels and the built-in audio module.
- **0.7** — Documented the connected mission, save slots and mission builder.
- **0.6** — Documented the bridge and learning rules, in-memory recovery and Edit Mode setup.
- **0.5** — Added the avatar preview, transition to exploration and companion behavior.
- **0.4** — Documented focus, discovery messages, input cancellation and session settings.
- **0.3** — Recorded first import, renderer checks, scene setup, controls and Play Mode verification.
- **0.2** — Pinned Unity 6000.7.1f1, recorded template provenance and project settings, and replaced creation steps with first-import checks.
- **0.1** — Proposed the local client, mission transitions, save recovery and verification plan.
