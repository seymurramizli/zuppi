# MVP backlog

**Draft 0.13 · First milestone · Repair the Bridge**

**First playable goal** — Start offline, customize a child avatar, explore with Zuppi, help the keeper, solve or work through one equal-groups plan, build the bridge and reopen the game with the same reward. A player who ignores the mission still has an enjoyable loop to walk.

The [PRD](PRD.md#16-mvp-scope) separates this milestone from the educational MVP and expanded release. The [mission walkthrough](GDD.md#repair-the-bridge-walkthrough) is the reference for story order.

### Prototype status · 2026-12-24

- **F01** passed [first import, package resolution, sample Play Mode and reopen](TECHNICAL_ARCHITECTURE.md#first-import-and-verification) on macOS. A fresh local Git clone of `2a1e94f` passed the JSON Schema fixture check, 42/42 Edit Mode tests and 15/15 Play Mode tests in Unity 6000.7.1f1 on macOS. Git status stayed clean after both runs.
- **F02** has a [walkable blockout](README.md#play-the-forest-prototype). The route test takes both branches and stops on the near deck. Camera views were inspected at the trailhead, ferns, bridge, bank, board and trees.
- **F03** has four passing [Play Mode tests](../game/Assets/Zuppi/Tests/PlayMode/ForestWalkTests.cs) covering traversal, camera obstruction and recentering, simulated two-thumb movement and pause, and keyboard speeds and focus loss. Physical touch, comfort and device performance remain open.
- **F04** adds [Talk, Look and Settings](README.md#play-the-forest-prototype). All 11 forest Play Mode tests passed on a clean source import in Unity 6000.7.1f1 on macOS. The seven new checks cover reach and visibility, overlapping targets, cancelled taps, pausing during a message, settings, simulated screen insets and suspension, and the walking route with 150% text, large controls and reduced effects. Offscreen renders were inspected at 960 × 720, 1280 × 720 and 1560 × 720. Verify physical target size and comfort on a phone. In the Editor, double-tapping with a third finger can open Unity's rendering debugger.
- **F05** adds the [explorer picker](art/explorer-picker-prototype.png) and Zuppi's discovery reactions. Mix five skin tones, three hairstyles, four hair colors and three outfits. All 15 [Play Mode tests](../game/Assets/Zuppi/Tests/PlayMode/ForestWalkTests.cs) passed on a clean Unity 6000.7.1f1 import on macOS. New checks cover appearance changes, picker layout and interruptions, attention at the clearing and board, obstacle avoidance and offscreen recovery. Both walking routes check for sudden jumps and crossing in front of the backpack. Inspected offscreen picker renders at 960 × 720, 1280 × 720 and 1560 × 720.
- **M01** implements [bridge rules](TECHNICAL_ARCHITECTURE.md#mission-rules) for either discovery order, Later, leaving and returning, guided completion and one patch. [Mission tests](../game/Assets/Zuppi/Tests/EditMode/BridgeSessionTests.cs) also reject early builds and inconsistent records.
- **M02** implements both [equal-groups plans](LEARNING_ARCHITECTURE.md#deterministic-evaluation). The draft passed its [JSON Schema check](LEARNING_ARCHITECTURE.md#check-the-fixture). All 42 [Edit Mode tests](../game/Assets/Zuppi/Tests/EditMode/) and 15 forest Play Mode tests passed on a clean Unity 6000.7.1f1 import on macOS. The larger plan kept the pending 12 after checking 7 and asking for a hint. Restoring the record, checking and building produced one sum error, two submissions, a hinted result and one patch. This check used in-memory records.
- **V01 / V02** — Reproduced the [five baseline views](art/reviews/v01/README.md). The [bridge and lighting comparison](art/reviews/v02/README.md) shows uneven cedar ends, a higher river, a recessed landing and a sunlit keeper. Both Mobile renderer preview walks stopped at Z = 12.49 m before and after. Reviewed normal and reduced captures and all five skin tones in shade and sun. The gap is less distinct in grayscale. A fresh source import with the final scene and meshes passed 15/15 Play Mode and 42/42 Edit Mode tests in Unity 6000.7.1f1 on macOS.
- **V03** — Replaced the blockout's visible layer with [sculpted characters and forest](art/reviews/v03/README.md). The creator approved the look. The final scene passed 15/15 Play Mode and 42/42 Edit Mode tests in an isolated Unity 6000.7.1f1 copy on macOS. The avatar test now reads the new model's parts. Reduced effects also stops wind, water and rays.
- **F06** — Reference phone chosen: Samsung Galaxy S25 FE. Android builds now target ARM64 with IL2CPP, because the previous 32-bit setting cannot install on it. The creator chose to replace the art before the phone baseline, so profile the new scene first. Android Build Support is installed and a 52 MB ARM64 development APK builds on macOS. The Medium_Phone_API_36.1 emulator installs it but cannot run it. Its `vulkan.ranchu.so` driver crashes while Unity starts, before the scene loads, and its OpenGL ES 3.0 is below the build's requirement. On the S25 FE it installed, accepted stick input and [held 60 FPS for 90 seconds](art/reviews/v03/README.md#cost). The creator then walked both trails without getting stuck and reported no heat or slowdown. They asked for the world to turn with the explorer, which the camera now does. It passed 17/17 Play Mode and 42/42 Edit Mode tests on macOS. On the phone they found the turning comfortable and chose to keep the current controls for now. Both landscape rotations, a timed heat reading and a slower phone are open. The iOS module is not installed.
- **F05 pictures** — The picker's hair and coat pictures are now drawn from the current models by [PickerPictures](../game/Assets/Zuppi/Editor/PickerPictures.cs). [Preview](art/reviews/v03/picker.png).
- **M03** — [Zuppi.Saves](../game/Assets/Zuppi/Saves/) keeps two versioned save slots. [Save tests](../game/Assets/Zuppi/Tests/Saves/SaveStoreTests.cs) cover first launch, a cut-off newest file, an unfinished draft, altered fields, a newer version, a blocked folder and retry. Full storage was simulated by blocking the folder. Android and iOS storage are untested.
- **M04–M06** — The keeper, stack and board drive the [bridge rules](TECHNICAL_ARCHITECTURE.md#mission-in-the-forest). [Mission tests](../game/Assets/Zuppi/Tests/PlayMode/BridgeMissionTests.cs) play both discovery orders, Later, a retry with a hint, guided work, leaving and returning, both plans, crossing in both directions, relaunch mid-plan and after completion, a failed save and an unreadable save. They run at 100% and at 150% text with large controls and reduced effects. A clone of the project passed 22/22 Play Mode and 54/54 Edit Mode tests in Unity 6000.7.1f1 on macOS. Views are in [V04](art/reviews/v04/README.md). On the Galaxy S25 FE the creator finished the two-bundle plan and reached the far bank. Both save slots were written with one patch. The game held 60 FPS after loading (median 16.7 ms, one 33.3 ms frame in the last 70 seconds sampled) with no logged errors. On 25 December 2026 a new build was installed over the old one on that phone. After a cold launch and Continue, the save's explorer, settings, place, finished mission and patch matched the backup taken before the update, and the repaired bridge and patch were visible. The creator then reported that reopening halfway through a plan and playing in airplane mode worked as expected. The view did not turn because the phone's Auto rotate was off, which the game respects. With it on, the creator reported that rotation works. Open: a screen-by-screen look at the layout in both rotations and child testing.
- **E02 sound, started** — The creator judged the first calculated sounds artificial and a bit annoying. They were replaced with [recorded nature sounds, footsteps and planks and an original harp tune](../art/source/Sound/ASSET.md). Settings has a [sound page](TECHNICAL_ARCHITECTURE.md#sound) with separate levels, and the board has a **Listen** button with [ten lines in a prototype computer voice](../art/source/Voice/ASSET.md). [Sound tests](../game/Assets/Zuppi/Tests/PlayMode/ForestSoundTests.cs) cover fades, pause, footsteps, one knock per plank, the tune's rests, levels kept across relaunch, Off, missing sounds, Listen and a recording for every line. A copy of the project passed 32/32 Play Mode and 58/58 Edit Mode tests in Unity 6000.7.1f1 on macOS. A rendered Editor mix at the starting levels measured −28 LUFS with a −11.6 dBFS peak. The creator then found the sounds natural. A development build on the Galaxy S25 FE (SM-S731B) opened an adventure saved before sound existed, kept it and added the levels. About 20 seconds of play after loading held a 16.7 ms median frame at 2340×1080 with an active audio stream. The creator confirmed clear sound on its speaker, comfortable headphone levels and quiet on pause. Open: a longer phone run, educator review of the wording and subtitles.
- **New adventure** — Pause now offers a [fresh start](UX_SPECIFICATION.md#settings-and-interruptions) after a confirmation. It resets the explorer, mission, place and patch and keeps the settings. Two new [mission tests](../game/Assets/Zuppi/Tests/PlayMode/BridgeMissionTests.cs) cover keeping the adventure with the button, Escape or by leaving the app, a double tap, large text and controls in an inset screen, relaunch, playing the mission again and a failed save. A copy of the project passed 34/34 Play Mode and 58/58 Edit Mode tests in Unity 6000.7.1f1 on macOS. On 25 December 2026 the creator started a new adventure on the Galaxy S25 FE. The save read afterwards held a different explorer, the same settings, the three-bundle plan finished with guided help and one patch. No errors were logged. Its failed-save message is untested on the phone.
- **Read aloud** — The creator played the mission without noticing the voice, so the board now reads each new instruction by itself. **Listen** repeats it and Settings can turn it off. [Sound tests](../game/Assets/Zuppi/Tests/PlayMode/ForestSoundTests.cs) cover every kind of change, no repeat on choosing a number, returning, relaunch, Off, On and a silent voice. A copy of the project passed 36/36 Play Mode and 59/59 Edit Mode tests in Unity 6000.7.1f1 on macOS on 25 December 2026. The update kept the save on the Galaxy S25 FE, and the creator then heard the voice there. Whether every line was heard on the phone is not recorded.
- **Wording** — An [AI review in the role of a teacher](educator-review/ai-review.md) on 25 December 2026 led to clearer words for a wrong answer and the second hint, with new recordings. A speech recognizer heard all three correctly. The creator then heard the new lines on the Galaxy S25 FE. The activity's revision stays at 1, because its numbers, hints and scoring are the same and saved plans still open. A copy of the project passed 36/36 Play Mode and 59/59 Edit Mode tests in Unity 6000.7.1f1 on macOS. Review by a human educator remains open under E01.
- **Code review** — Codex (`gpt-6.3-astra`, high) reviewed the mission and saves on 25 December 2026. Seven of its nine findings are fixed: a double tap on the smaller plan could show the answer or use a hint, a change waiting to be saved was lost on leaving the app, blocked or returning storage and another activity version could cost a saved adventure, one blocked slot stopped the other from opening, an impossible save number stopped saving, and a missing plan or voice line could stop the game. New [save](../game/Assets/Zuppi/Tests/Saves/SaveStoreTests.cs), [mission](../game/Assets/Zuppi/Tests/PlayMode/BridgeMissionTests.cs) and [sound](../game/Assets/Zuppi/Tests/PlayMode/ForestSoundTests.cs) tests cover them. A copy of the project passed 48/48 Play Mode and 70/70 Edit Mode tests in Unity 6000.7.1f1 on macOS. Codex checked the fixes twice more. Its last two small points were fixed and tested but not reviewed again. Open: Unity's bundled source suggests a failed flush to storage may go unreported on Android, which is untested. Repeated names inside a save file are not rejected, because the game never writes them. The build with these fixes is on the Galaxy S25 FE. It opened there and the save stayed the same through the update and launch. Trying the fixes by hand on the phone is open.
- **Next** — Walk the [recovery matrix](#recovery-matrix) on the Galaxy S25 FE. Relaunch halfway through a plan and airplane mode are done. Then E01.

## Priorities and dependencies

**P0** proves the playable loop. **P1** completes the evaluation build. Both are required before evaluating the slice. **Later** holds work outside this milestone. Within each group, start with the first available item whose dependencies are met.

### P0 · Walk the forest

| ID | Work | Needs | Done when |
| --- | --- | --- | --- |
| F01 | Establish the editor and project | Chosen patch, working Unity installation | Empty Universal 3D project in `game/` reopens cleanly. Record editor, packages and input setup. Keep generated metadata and exclude caches |
| F02 | Block out the [forest loop](ART_BIBLE.md#forest-layout-and-composition) | F01 | A trailhead, fork, keeper, stack, work board, river, deck and overlook fit in one scene. Walk the near-bank loop without accepting. The broken crossing is safe |
| F03 | Move and look | F02 | Walk, run, turn, rotate and recenter in landscape. Follow the loop without jumping. No clipping, forced spins or stuck movement on pause. Test with two simultaneous touches |
| F04 | Establish accessible controls | F03 | Show a single focused verb within reach. Test cancellation and edge distances. Pause and Settings work before the mission. Large controls, readable text and reduced effects leave the route usable |
| F05 | Introduce the avatar and Zuppi | F03 | Choose from inclusive skin, hair and outfit options. Zuppi follows without obstructing the view, turns toward discoveries and recovers if separated. No automatic lesson prompts |
| F06 | Check the first device build | F03, named phone | Build and run the blockout in landscape. Record model, OS, frame pacing and memory on the walking route before detailed art. Verify two-finger input and background recovery |

### P0 · Finish one mission

| ID | Work | Needs | Done when |
| --- | --- | --- | --- |
| M01 | Implement the [mission rules](TECHNICAL_ARCHITECTURE.md#mission-rules) | F01 | Edit Mode covers accept-first, stack-first, Later, repeated actions, early build rejection, guided completion and duplicate reward prevention |
| M02 | Implement the [activity rules](LEARNING_ARCHITECTURE.md#deterministic-evaluation) | F01 | Validate the [fixture](examples/equal-groups.json) against its [schema](examples/equal-groups.schema.json) and semantic rules. All [evaluation cases](LEARNING_ARCHITECTURE.md#test-cases-for-the-evaluator) pass without scene dependencies |
| M03 | Persist a versioned checkpoint | M01, M02 | Recover avatar, settings, flags, pending selection, hints, feedback, result and patch. Test first launch, interrupted write, corrupt newest slot, unsupported version, full storage and retry |
| M04 | Connect the keeper, stack and board | F04, F05, M01, M03 | The mission works in either discovery order. Talk, Later, Help, Uncover and Plan agree with saved state. Edit the objective without modifying scoring rules |
| M05 | Present [one work board](UX_SPECIFICATION.md#the-work-board) | M02, M04 | Both group layouts match their numbers. Tap to select and Check to submit. Hints, worked example, return to forest, pause and cold resume preserve evidence. No time limit |
| M06 | Build and grant the patch | M05 | Solve and build with either plan. The deck matches the chosen groups and is walkable. Save the result and grant one patch even across repeated inputs or interruption. Confirm the completed mission on relaunch |

**First integration check.** On a fresh offline install, discover the stack first, decline the mission, walk the loop, then accept. Open the larger plan. Check 7, ask for a hint, select 12 and terminate the app. Resume, check the selection and build. Reopen during the celebration. Expect one sum error, two submissions, a hinted result, a walkable twelve-plank bridge and exactly one patch.

### P1 · Prepare for evaluation

| ID | Work | Needs | Done when |
| --- | --- | --- | --- |
| E01 | Review art and content | Prototype drafts | Review the seed glider silhouette, avatar, keeper and bridge pattern. Have an educator check the objective, choices and cues. Send them the [one-page wording sheet](educator-review/bridge-wording.pdf), also as a [fillable page](educator-review/bridge-wording.html). Verify provenance and licensing for every build asset and spoken line. Track required revisions |
| E02 | Finish the [accessible presentation](UX_SPECIFICATION.md#settings-and-interruptions) | E01, F06, M06 | Approved materials, animation and instruction audio work together. Test independent volumes, subtitles, large text, simplified display, reduced movement and effects, assisted navigation and muted play. Save preferences across restart |
| E03 | Verify interruption and failure behavior | M06 | Run the recovery matrix below on test data. Missing audio, missing definition, invalid input and a failed write all have recoverable UI. No network, account or AI request is necessary |
| E04 | Measure and tune on device | E02, E03 | Follow the [profiling route](TECHNICAL_ARCHITECTURE.md#performance-and-verification). Record model, OS, tier, build, timings, memory and hitches. Resolve frame pacing and camera issues. Document untested devices |
| E05 | Review the playable experience | E04 | Run all ten checks below. Record evidence and outstanding issues. With appropriate permission, observe whether children can explore, understand the task and leave voluntarily. Revise where children need coaching |

## Recovery matrix

Use disposable saves. Test each interruption both by returning to the forest when available and by closing and relaunching the app.

| Interrupt at | Expected on return |
| --- | --- |
| Before speaking to the keeper, after finding the stack | Planks remain visible and the keeper can offer the mission |
| After selecting an answer | Same plan and selection. No submission added |
| After a wrong answer and a hint | Same board, one submission, same hint. No repeated penalty |
| After Show me, before Build | Guided outcome and complete example. Build ready without another question |
| During Build | Either the previous ready-to-build state or a complete bridge and one patch. Never a partial grant |
| After the latest slot becomes unreadable | Earlier valid generation with recovery notice. Preserve files when no valid slot remains |
| With an unavailable definition or future save schema | Preserve data. Retry or recover without silently resetting, downgrading or awarding a result |

## Evaluation checklist

Numbers match [GDD §17](GDD.md#17-game-design-acceptance-criteria). For each check, record the build, test environment, steps, observed result and any issue. Leave unrun checks open.

| GDD | Evidence required | Items |
| --- | --- | --- |
| 1 | Complete the loop by touch and stop reliably near each interaction | F02, F03 |
| 2 | Walk behind a tree, turn at the river, recenter and cross the repaired deck without uncomfortable jumps | F03, E04 |
| 3 | Identify the available action and recover from a cancelled touch without coaching | F04, M04, E05 |
| 4 | Leave and return to the board with Zuppi visible, calm and clear of the path | F05, E02 |
| 5 | Observe the initial problem, keeper's request, preparation, solution, physical change and one reward | M04–M06 |
| 6 | Start in airplane mode with no previous run and complete either plan | M02, M05, E03 |
| 7 | Compare independent, retried, hinted and guided answers. Each has appropriate feedback and the same reward | M02, M05, M06 |
| 8 | Verify the recovery matrix and avatar, settings and reward across relaunches | M03, E03 |
| 9 | Attach measurements for the agreed device and compare with the 60 FPS target or 30 FPS fallback | F06, E04 |
| 10 | Decline, discover the fern clearing and return to the keeper without a forced lesson or lost progress | F02, M04, E05 |

## Later

- **Milestone 2** adds Zuppi Village, more mathematics, reading, reviewed beginner Korean, adaptive sequencing, offline activity packs, parent controls and reporting. Resolve curriculum, language, review, data retention and sync decisions before building these features.
- **Milestone 3** expands content, worlds, languages and device coverage. Evaluate bounded server-side AI separately. Preserve the no-AI path.
- Keep multiplayer, public child interaction, combat, advertising, paid random rewards and voice capture outside the slice. The [open product decisions](PRD.md#19-open-decisions) remain with the product owner.

## Version history

- **0.13** — Recorded the code review and its fixes.
- **0.12** — Recorded New adventure and Read aloud.
- **0.11** — Recorded the forest sounds, tune, sound levels and Listen button.
- **0.10** — Recorded the picker pictures, local saves and the connected bridge mission.
- **0.9** — Recorded the approved V03 forest, the reference phone and 64-bit Android builds.
- **0.8** — Added the bridge and lighting review, route comparison and F06 baseline revision.
- **0.7** — Recorded the first Git checkout verification and V01 Editor comparison. Device testing remains open.
- **0.6** — Recorded M01 and M02 rules, fixture validation and Editor verification.
- **0.5** — Recorded F05 customization, companion behavior and Editor verification.
- **0.4** — Recorded F04 controls, Play Mode checks and remaining device verification.
- **0.3** — Added editor verification and evidence for the first forest walk.
- **0.2** — Recorded F01 repository preparation and the remaining editor checks.
- **0.1** — Ordered the first playable work and mapped the GDD checks to verification evidence.
