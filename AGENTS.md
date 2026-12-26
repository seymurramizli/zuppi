# Zuppi · Working in this repository

Zuppi is a third-person 3D adventure for children aged 6–12 on iOS and Android. A child should want to explore even if they walk past the lesson. Give them a place worth discovering, a companion they care about and a reason to come home. School subjects (initially mathematics and reading) and language learning (initially Korean) are equally important.

## Resume the work

This guide applies throughout the repository unless a more specific `AGENTS.md` overrides it. Continue from the existing Unity prototype and the user's latest goal. Skip introductory audits unless requested.

1. Check `git status --short --branch`, applicable nested instructions and the files involved. Preserve local work, including untracked files.
2. Open [project status](docs/PROJECT_STATUS.md) for the handoff and the [project guide](docs/README.md) for play instructions and decisions. Check **Prototype status**, dependencies and acceptance criteria in the [MVP backlog](docs/MVP_BACKLOG.md). Verify relevant claims against the checkout.
3. Read the [PRD](docs/PRD.md) and [GDD](docs/GDD.md) before product or implementation decisions. Consult the task-specific references below. Treat proposals and open questions as such.
4. Follow the requested scope. For “continue”, resume the active task. If the user asks for the next implementation task without specifying one, use the first ready backlog item. A graphics session follows the [visual handoff](docs/VISUAL_DIRECTION.md#where-to-resume). Keep discussion and concept work separate from implementation unless requested.
5. For changes across files or systems, share a short plan. Make small, complete, reviewable changes. State reversible assumptions and carry the work through verification.

The user's current instructions take priority, followed by the most specific applicable `AGENTS.md`, approved project documents, existing conventions and then assumptions. Ask about material conflicts or significant new decisions affecting product behavior, architecture, data, security, cost or compatibility. Preserve settled decisions unless the user changes them.

## The playable goal

The first milestone is [Repair the Bridge](docs/GDD.md#repair-the-bridge-walkthrough) in one small Enchanted Forest scene. A reading [treasure trail](docs/GDD.md#the-treasure-trail-walkthrough) continues across the bridge. Both must work from first launch in airplane mode with bundled content.

- Let the child customize their explorer, walk either trail with Zuppi and enjoy the fern clearing without accepting a mission. Support finding the planks before talking to the keeper and leaving the board mid-task.
- Offer two equal-group plans, optional hints and guided completion. Show the same counts on the board and repaired deck. Let the child choose to build, cross immediately and receive one backpack patch, including after help or retries.
- Preserve the avatar, settings, discoveries, unfinished activity, learning evidence and reward across interruptions and relaunch. Test recovery and duplicate actions.

Keep evidence specific. The [playable scene](game/Assets/Scenes/EnchantedForest.unity) includes the explorer picker, movement, companion, settings, the bridge mission and the treasure trail. [BridgeStory](game/Assets/Zuppi/Exploration/BridgeStory.cs) connects [BridgeSession](game/Assets/Zuppi/Rules/BridgeSession.cs) to the scene and [Zuppi.Saves](game/Assets/Zuppi/Saves/) stores progress. Verify Editor behavior, durable saves and physical device behavior separately before claiming any of them work. Track progress and test results in the backlog.

## Visual direction

For art, camera, UI or experience design, read the [concept gallery](docs/VISUAL_DIRECTION.md) and [art bible](docs/ART_BIBLE.md). Open the actual images relevant to the task.

For each significant graphics change, follow the [visual review workflow](docs/GRAPHICS_ROADMAP.md#visual-review-workflow). Capture the current game at the [recorded poses](docs/art/reviews/v01/README.md#reproduce-the-views), identify the biggest difference from the reference and test one change. Repeat the captures, compare at phone size, refine and verify behavior and device cost. Save selected pairs and the decision in a review. Update the [short handoff](docs/PROJECT_STATUS.md) and record implementation evidence in the backlog. Leave untested checks open.

- **[Forest A](docs/art/concepts-v1/forest-a.png) is the gameplay benchmark.** Favor soft sculpted forms, warm light, cool shadows and clear silhouettes. From the walking camera, can a child see the keeper, the broken span and the inviting side trail without a marker? Keep Zuppi's golden seed wings distinct from the explorer.
- **The explorer's home [by day](docs/art/concepts-v1/home-day.png) and [in the rain](docs/art/concepts-v1/home-rain.png) is the user's favorite.** Carry its warmth into small details, such as a stitched reminder of a completed adventure. The home, weather and other worlds remain future ideas outside this slice.
- Treat generated images as art references. Use the [UX specification](docs/UX_SPECIFICATION.md) for interaction and the rules for counts. For in-game visual changes, compare actual Unity captures at phone size before and after. For forest changes, walk both paths and check the view in motion, in shade and with reduced effects.
- Follow the [asset workflow](docs/ART_BIBLE.md#asset-workflow-and-review) and [Blender and Unity pipeline](docs/ASSET_PIPELINE.md). Keep editable Blender sources outside Unity imports. Test scale, materials and movement on a small sample before producing a set. Reuse modular assets, keep interaction volumes separate from visible meshes and measure mobile cost. Record the F06 phone baseline before detailed art.
- Create original designs. Record source, creator, changes, license, attribution and approval status for generated or sourced assets, including fonts and audio. Keep unlicensed assets, copied designs and unreviewed production content out of builds. Label prototypes clearly. Confirm art direction and the import workflow before producing final assets in volume.

## Project map and engineering

Use [Unity 6.7 LTS](game/ProjectSettings/ProjectVersion.txt) `6000.7.1f1`, C#, URP, Input System and uGUI in [game/](game/). Open **EnchantedForest** for play. Preserve the disabled SampleScene and asset GUIDs. Check the [technical architecture](docs/TECHNICAL_ARCHITECTURE.md), [manifest](game/Packages/manifest.json) and [resolved versions](game/Packages/packages-lock.json) before changing configuration or relying on package APIs.

| Area | Where to work | Keep this boundary |
| --- | --- | --- |
| Exploration | [ForestWalk and related components](game/Assets/Zuppi/Exploration/) | Bind scene references explicitly. Input and animation present state. Only validated rule transitions grant progress. |
| Mission and learning | [Zuppi.Rules](game/Assets/Zuppi/Rules/) | Plain C# with no Unity dependency. Keep adventure decisions separate from assessment. |
| Content | [Learning architecture](docs/LEARNING_ARCHITECTURE.md) and [fixtures](docs/examples/) | Use versioned, validated definitions independent of scenes. Keep one source of truth for evaluation. |
| Persistence | [Saving and recovery](docs/TECHNICAL_ARCHITECTURE.md#saving-and-recovery) | Keep file operations outside presentation and rules. Validate versioned snapshots, preserve recoverable data and handle failed writes explicitly. |
| Prototype art | [Blockout](game/Assets/Zuppi/Blockout/) | Preserve working prefabs, customization options, camera clearance and interaction zones while refining appearance. |

Prefer focused components, meaningful names and explicit dependencies. Validate serialized references and external input. Avoid hidden global state, fragile scene searches, duplicated rules, silent failures and placeholders that appear finished. Preserve `.meta` files. Prefer Unity tooling for generated assets and metadata.

Explain the reason and check side effects before changing rendering, input, project settings or packages. Require approval for engine upgrades. Establish a current need before adding dependencies or services. Backend, parent app, sync and live AI are outside this milestone. See [later architecture](docs/TECHNICAL_ARCHITECTURE.md#after-the-slice) before proposing them.

## Design for children

- Keep landscape exploration uncluttered. Use left-side movement, right-side contextual actions, forgiving targets and one clear task at a time. Design for assisted navigation, larger text and controls, spoken and written instructions, subtitles, separate music, effects and voice levels, reduced motion and effects, simplified presentation and safe pause/resume. Keep essential information available without sound.
- Avoid flashing, startling cues, time pressure, forced repetition, shame, punitive streaks, manipulative notifications and paid random rewards. Never require stillness or penalize involuntary movement or vocalization. Respect parent controls and voluntary stopping. Time spent is not the success measure.
- Use transparent deterministic learning rules. Grade and subject skill can differ. Distinguish independent work, hints, retries and retention where relevant. Avoid judging ability by speed. Require human review of AI-generated instruction. Preserve Unicode Hangul and use qualified Korean review and curated pronunciation audio.
- Keep combat, multiplayer, competitive PvP, unrestricted chat and public child profiles out of initial scope. Never present Zuppi as medical treatment or diagnosis.

## Privacy and AI

Minimize data, separate parent and child permissions and define retention and deletion. Keep secrets out of source, builds and logs. Never log private child data. Review SDKs and analytics before adding them. Require explicit review for public interaction, location, voice capture, behavioral profiling, advertising or third-party sharing. Sensitive storage needs justification, appropriate consent and approved retention.

If online services are approved, use secure transport and server-side authorization and progress validation. Keep credentials, prompts, model configuration and safety controls on trusted servers. Validate untrusted outputs and limit AI to age-appropriate assistance. Never delegate mastery, diagnosis, purchases, contacting people, publishing or account changes to AI. Core play, assessment and progress must work offline.

## Verify and hand off

Choose checks that exercise the change. For a [clean Unity import](docs/TECHNICAL_ARCHITECTURE.md#first-import-and-verification), preserve the layout of `game/{Assets,Packages,ProjectSettings}`, the template license and sibling `docs/examples/`. Exclude local caches and logs.

- **Rules and saves** — Run relevant [Edit Mode tests](game/Assets/Zuppi/Tests/EditMode/) and [fixture checks](docs/LEARNING_ARCHITECTURE.md#check-the-fixture). Include invalid data, interruptions, retry and recovery where applicable.
- **Gameplay and UI** — Run [Play Mode tests](game/Assets/Zuppi/Tests/PlayMode/) and inspect the affected flow in Unity. Check touch, safe areas, text scaling, pause and reduced stimulation. Compilation alone cannot establish visual quality.
- **Devices** — Separate Editor observations from [physical measurements](docs/TECHNICAL_ARCHITECTURE.md#performance-and-verification). Check the mobile quality tier and both landscape rotations. Treat 60 FPS and stable 30 FPS fallback as targets until measured on named hardware.
- **Documentation** — Verify links, referenced paths and consistency with the current project.

Update relevant docs and decision history when behavior, interfaces, architecture or approved direction change. Keep the backlog current when implementation advances. Review the final file set. Preserve user work and avoid unrelated reorganization. Keep secrets, generated caches and build outputs out of Git. Create, amend or rewrite commits only on explicit request.

Report what changed and where, checks actually run, checks skipped and why, limitations and remaining work.
