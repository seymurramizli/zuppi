# Graphics roadmap

**Draft 0.1 · Repair the Bridge · 24 December 2026**

Start with [one walking view](art/reviews/v01/README.md) and [Forest A](art/concepts-v1/forest-a.png). The first goal is a child who can see a friend, a broken crossing and a tempting detour from the same path. Work outward from the fork only when that view survives a walk in both directions.

The [MVP backlog](MVP_BACKLOG.md) owns implementation and device status. These are proposed visual checks for the same slice. V01 and the [V02 bridge and light comparison](art/reviews/v02/README.md) have Editor evidence. The phone baseline remains open. The later phases are plans. Small blockout experiments can inform the baseline. Record F06 before detailed art, and review the [sample imports](ASSET_PIPELINE.md#first-import) before producing a set. Keep work on independent phases possible when a mission state is unavailable.

## Eleven phases

**Every row requires a before and after pair** for each named view, plus the shared review below. Click through to full-size PNGs from the review record. For the initial baseline, compare a second capture or a controlled trial to the untouched scene. Keep failed experiments labelled.

| Phase | Work and dependencies | Matching captures | Acceptance check |
| --- | --- | --- | --- |
| V01 | Current blockout and F06 | [Trailhead pair](art/reviews/v01/README.md), fork, ferns, bank, deck | Reproduce all five poses. Score the three cues separately. Record one cold launch, three warm laps on a named phone, both rotations, two-thumb input and background return. A baseline can record failures. |
| V02 | Light, depth, shadows and grading after the first comparison | Start, fork, shaded explorer and near bank | All three cues identifiable at start and fork with normal and reduced effects. Both wings distinct in shade. Check all five skin tones in sun and shade for lost facial features. |
| V03 | Ground, stone and worn paths under the chosen light | Fork, fern turn and waterline | Walk both branches in both directions. Zero new snags, floating seams or surfaces that appear to cross the gap. Preserve the stopping point in the route test. |
| V04 | Modular trees, grass, ferns and flowers after a sample import | Start, both sides of the framing trunk and clearing | Retain all three cues. Turn and recenter at the trunk without clipping. The stack and return path stay visible. Measure peak visible instances, batches and overdraw against V03. |
| V05 | River, bank and modular bridge. Final states need M05–M06 | Same angle at the broken crossing and each repaired deck, board alongside | Gap readable with ripples off. Both repairs show the chosen 2 × 3 or 3 × 4, exactly matching the board. Zero early crossings. Walk across either repair immediately after Build. |
| V06 | Zuppi model after turnaround review and rig sample | Front, side, rear, shaded follow and board pose | Confirm both asymmetric wings, three back marks and one fern curl against the turnaround. No overlap with countable planks or the backpack during both route tests. |
| V07 | Explorer and customization on one rig | Picker, rear walking view, sun and shade, patch close-up | Exercise five tones, three hairstyles, four hair colors and three outfits. Check each hairstyle with every outfit. No hair or bag clipping, lost choices or hidden patch on any outfit. Verify patch after M06. |
| V08 | Motion and expressions on reviewed rigs | Matched contact, turn, curiosity, encouragement and celebration frames plus motion playback | No foot sliding on a planted step, attention loops, reaction of disappointment or forced wait. Pause and resume each action. Still alternatives convey the same cue. Verify guided and independent endings after M06. |
| V09 | Wind, water motion and quiet details | Clearing and bank, effects on and reduced | With decorative motion off, retain both routes, gap and focus cues. Zero flashes or forced camera movement. Log frame time and overdraw difference for each effect. |
| V10 | UI, type and feedback using [UX](UX_SPECIFICATION.md) and M04–M06 | Picker, Talk, both boards, Pause, Settings and reward with HUD | At 100/125/150% text with large controls, no clipped labels, hidden planks or unreachable actions on the three aspect ratios below. Check cancellation, mute, pause and both rotations. Selection alone gives no result. |
| V11 | Mobile optimization and review with E02–E05 | Repeat V01 and both repairs before and after tuning at each tested tier | Meet agreed memory and frame budgets on each named device. Document hitches and stability at 60 FPS or the agreed stable 30 FPS fallback. Retain the three cues and both counts. Review all ten [evaluation checks](MVP_BACKLOG.md#evaluation-checklist). |

## Visual review workflow

1. **Open the references.** Read the relevant [illustrated direction](ART_BIBLE.md) and inspect the actual PNGs. Write one question a still or walk can answer.
2. **Capture the current game.** Use the [fixed poses](art/reviews/v01/README.md#reproduce-the-views) or record the new transform. Match build settings, avatar, mission state, camera, lighting, quality, output size, HUD and accessibility settings. Include an ordinary walking view even when reviewing a close-up.
3. **Name the biggest problem.** At phone size, cover prompts and point out the keeper, gap and side trail. Record each as clear or unclear. Compare silhouette, light and depth with Forest A. State which single change should help.
4. **Try the change.** Work on one prop, pose or setting. Explain rendering cost and possible side effects first. Protect movement, collision, interaction and counting. Keep the previous version available.
5. **Repeat the captures.** Use the identical camera and input route. If changing the camera itself, record both rigs from the same player positions. Review in motion on both branches, in shade and with reduced effects. For UI include 960 × 720, 1280 × 720 and 1560 × 720, safe insets and both landscape rotations.
6. **Compare and refine.** Place the two captures beside the reference. Check small and grayscale views. State what improved, what became harder to read and what still differs. Rework or drop regressions and recapture. Separate reviewer impressions from observed child feedback.
7. **Verify and hand off.** Run relevant tests and the device comparison below. Record the decision, remaining risks and next experiment. Link the review from [project status](PROJECT_STATUS.md) and add implementation evidence to the backlog. Leave blocked checks open.

## Device comparison

Use the [profiling protocol](TECHNICAL_ARCHITECTURE.md#performance-and-verification). Before M06, walk via ferns to the stack, board and keeper, stop at the gap and return by the other trail. Repeat after warming up, three laps per configuration. Record cold launch separately. Add the board, Build and crossing when available. Keep the original lap for comparison.

Record phone model, OS, build revision, renderer, resolution, thermal conditions and test mode. Report median and p95 frame times, CPU and GPU times where available, peak memory, allocation spikes and repeatable hitches. Repeat with reduced effects. Compare against 16.7 ms at 60 FPS or 33.3 ms at 30 FPS and inspect pacing over time. Record unavailable counters explicitly. Establish budgets from measurements with the creator. Never substitute Editor timing for a phone result.

## Review record

Keep selected evidence under `docs/art/reviews/vNN/` outside the build. Use a distinct folder per later experiment and retain original pairs. Leave raw profiler traces, temporary renders and identifying information out of Git.

| Field | Record for each experiment |
| --- | --- |
| Question | Phase, reference link, one weakness, predicted improvement |
| Reproduction | Date, revisions, device or Editor, renderer, pose, options, exact change |
| Evidence | Before and after links, motion observations, reduced view, size and cue checks |
| Cost and behavior | Measurements and differences, route and test results, unavailable checks |
| Decision | Keep, revise or discard, reason, reviewer, next action and any pending approval |
