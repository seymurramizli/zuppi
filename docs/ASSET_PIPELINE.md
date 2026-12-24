# From a concept to a playable asset

**Draft 0.1 · Blender and Unity · 24 December 2026**

Start with one modular bridge post and one low-detail, rigged Zuppi. The post tests scale, repetition and materials. Zuppi tests asymmetry, deformation and movement. These are proposed trials. The [current blockout](../game/Assets/Zuppi/Blockout/) was made in Unity. No Blender export preset, shipping model or triangle budget has been approved.

## Brief and design review

The creator chooses the character, mood and details worth keeping. Codex prepares the brief, checks references and constraints, makes a small sample, imports it and returns matched views, costs and unresolved differences. Review the result together before expanding a set. A preference for a concept approves a direction only.

1. Start from the [gallery](VISUAL_DIRECTION.md), [art bible](ART_BIBLE.md) and a current gameplay capture. Describe the intended read distance, fixed traits, permitted variation, movement, maximum instances in view and interaction clearance. Check the library for a reusable part first.
2. Use image generation for original reference studies, material exploration or a missing view when useful. Provide only approved inputs. Save the brief, generator, date and reference chain. Inspect the actual result. A generated view can reverse a wing, change a skin swatch or invent an extra plank. Resolve differences against the brief, rules and UX before modeling.
3. For a character, align front, profile and back to the same ground, eyes, shoulders and crown. Add a three-quarter silhouette and expressions for curiosity, encouragement and rest. Mark anatomical left and right explicitly. Record agreed dimensions and palette with the source. Compare any new outfit, pose or revision against this sheet.
4. Keep Zuppi's upright wing on its own right, extended wing on its left, three cream rear marks, heart mask and curled tail. Check the knee-height body and elbow-height crown beside the explorer. The [seed study](art/zuppi-seed-glider-v1.png) needs alignment. Flag mismatches for review before final modeling.

## File layout

Create these directories when a sample exists. Paths are relative to the repository root.

| Proposed location | Contents |
| --- | --- |
| `art/source/Characters/Zuppi/` | Editable `Zuppi.blend`, rig, source layers, approved turnaround, asset record and export settings |
| `art/source/Shared/Timber/` | Reusable `Bridge_Post.blend`, wood texture sources and module dimensions |
| `art/source/Forest/` | Forest-specific source assemblies. Reference shared modules by relative path |
| `game/Assets/Zuppi/Art/Characters/Zuppi/` | Reviewed sample exports such as `Zuppi_Body.fbx`, textures and a visual prefab |
| `game/Assets/Zuppi/Art/Shared/` | Reusable exported meshes, atlases, Unity materials and prefabs grouped by family |
| `game/Assets/Zuppi/Art/Forest/` | Scene-specific visual assemblies, including the two deck layouts |
| `docs/art/reviews/` | Selected comparisons, measurements and decisions outside the player build |

Keep source paths portable. Retain the editable master, linked dependencies and license evidence together. Open a clean copy before handoff. Exclude autosaves, caches, temporary bakes and intermediate exports. Use stable descriptive names and Git history for revisions. Review storage needs before adding large binaries or adopting a new service.

## First import

Use an isolated copy of [the pinned Unity project](TECHNICAL_ARCHITECTURE.md#editor-and-project-setup). Keep experiments out of distributable builds. Record the actual Blender version and export preset. Prove this proposed convention with both samples.

| Step | Procedure | Reject or revise if |
| --- | --- | --- |
| Model | Use metres, a 1 m calibration cube and a provisional 1.3 m explorer. Put feet on the ground and the post pivot at its base. Keep rig root at ground center. Apply rotation and scale before skinning. Check normals, UVs and joint loops. | A mirrored face disappears, the post floats, feet sink or the asset needs a compensating parent scale |
| Export | Select only the render mesh and required armature. Trial FBX with scale 1, −Z forward and Y up. Exclude helpers, cameras, lights and extra leaf bones. Export static props without animation. Bake only named test clips for the rig. Keep textures separate. | An unrelated action, helper bone, camera or duplicate material appears |
| Import | Use the same file path on re-export. Let Unity create metadata and retain it in Git. Check the cube spans 1 Unity unit, feet meet Y = 0, the character faces Unity +Z and local scale is one. Test a Generic rig for Zuppi. Inspect normals and bind pose under both renderers. | Root rotates unexpectedly, handedness changes, material references break or clips displace the gameplay root |
| Assemble | Bind shared Unity materials explicitly. Put visuals under a stable prefab root. Retain scripts, serialized bindings, avatar slots, interaction colliders and camera blockers. Align the visible post with the rail socket. | Replacing a mesh changes reach, camera collision, the safe edge or a customization option |
| Exercise | Place two adjacent post modules. Inspect joins while turning. Play idle, follow, stop, point and turn on the sample rig. Check wings, tail, paws, foot contact and bounds. Re-export one visible edit and reopen. | A seam, clipped limb, disappearing pose, changed GUID or missing reference appears |

Start with separate pier, rail and post pieces. Assemble both repair variants over the same span using the [validated groups](LEARNING_ARCHITECTURE.md#deterministic-evaluation). Keep the walking surface and gap barrier separate. Reuse the timber family in later locations. Test trunk, canopy, fern and rock variations by rotating and grouping a small kit before adding new meshes.

## Surfaces and cost

- Begin with shared opaque URP materials. Use broad color and bevels for shape. Keep seams off the face and the center of the backpack. Atlas props that appear together, pad UV islands for mipmaps and inspect the smallest visible level for bleeding.
- Name maps by subject and purpose, such as `Zuppi_BaseColor.png`, `Timber_Normal.png` and `Timber_Mask.png`. Use sRGB for base color, Normal Map import for tangent normals and linear sampling for data. Document mask channels with the material and verify the shader reads those channels. Omit unused maps. Test mipmaps and mobile compression on the actual device.
- Trial a 1024 px character set and 512 px shared prop atlas. Check small silhouettes before spending pixels on fur or bark. Prefer opaque leaf clusters. Compare cutout or transparent alternatives only where they improve the outline. Test at the densest view, including shadows and overdraw.
- Start with the [F06 lap](GRAPHICS_ROADMAP.md#device-comparison). Replace just one asset family. Compare one instance and the busiest intended grouping with the blockout, at identical resolution and tier. Repeat three warm laps. Compare the silhouette across distance changes and watch for visible jumps.

| Track in the asset record | Baseline, candidate and difference |
| --- | --- |
| Geometry | Imported triangles and vertices per detail level, peak visible instances, bones and skin weights |
| Rendering | Material slots, batches, shadow casters, overdraw, texture dimensions, compression and resident memory |
| Device | Median and p95 CPU/GPU frame time where measurable, frame pacing, peak memory, loading and repeatable hitches |
| Decision | Cheapest variant that passes the visual checks, measured headroom, agreed limit per family, tested device and tier |

Leave limits pending until measured. If a change misses the agreed target, retest fewer materials, simpler distant meshes, reduced shadow casters or lower foliage density. Protect labels, countable planks and interaction areas. Recheck the combined scene. Isolated costs alone cannot predict a full forest.

## Asset record and approval

Keep one `ASSET.md` beside each source family. Update it on revision. Apply the same provenance checks to generated art, fonts, icons and audio. The [existing provenance table](ART_BIBLE.md#provenance) covers the current prototype.

| Field | Required information |
| --- | --- |
| Identity | Stable asset name, purpose, creator or provider, date, source path or link, references and changes |
| Rights | License or applicable terms and evidence, permitted use, required attribution and where it appears, unresolved questions |
| Reproduction | Source dependencies, tool versions, export preset, Unity paths, materials and import settings |
| Review | Design sheet, [before and after evidence](GRAPHICS_ROADMAP.md#visual-review-workflow), tests, measured costs, limitations and requested revisions |
| Decision | Status, reviewer, date, approved revision and permitted scope |

A **study** stays outside Unity. A **prototype** can be tested in isolation after source and usage checks. Review both samples with the creator before approving the workflow for a set. Mark **revise** with the specific defect and repeat the same views. Only mark **approved for build** when design, licensing, required attribution, behavior, accessibility and device cost have been reviewed for that use. Reopen affected checks if the source, license, rig or material changes. Keep unlicensed and unreviewed production content out of builds.
