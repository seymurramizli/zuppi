# V03 · Does the forest feel like Forest A?

**24 December 2026 · Look approved by the creator · First phone run holds 60 FPS**

| [Forest A](../../concepts-v1/forest-a.png) · concept | [Before](../v02/normal-start.png) | [Now](start.png) |
| --- | --- | --- |
| ![Painted forest concept.](../../concepts-v1/forest-a.png) | ![Flat colored blockout.](../v02/normal-start.png) | ![Sculpted characters on a dappled path toward the river.](start.png) |

The blockout was replaced in one pass because small changes to it could not reach the concept. The creator reviewed these views and approved the look on 24 December 2026. Rights, attribution and build approval are still open.

**Views** — [fork](fork.png), [ferns](ferns.png), [near bank](keeper.png), [near bank with reduced effects](reduced-keeper.png) and [characters](friends.png). Unity 6000.7.1f1, macOS Editor, Mobile renderer, 1280 × 720. The poses match [V01](../v01/README.md#reproduce-the-views) with camera pitch lowered from 17° to 12°.

## What changed

- [Explorer](../../../../art/source/Characters/Explorer/ASSET.md), [Zuppi](../../../../art/source/Characters/Zuppi/ASSET.md) and [otter keeper](../../../../art/source/Characters/Keeper/ASSET.md) are sculpted, textured and animated. Zuppi walks on the path.
- The [forest kit](../../../../art/source/Forest/Kit/ASSET.md) supplies trees, plants, bridge, stones and distance. Existing colliders, landmarks and the gap barrier are unchanged. **Zuppi → Rebuild forest art** in Unity regenerates the visible layer.
- Reduced effects now also stops wind, water movement and light rays.

## Still different

Zuppi's fur, tree moss, distant trees and the snapped plank ends are simpler than the concept. The arch tree needs colliders before use. The picker's pictures were [redrawn from the models](picker.png) after this review. Compare all skin tones in shade again. Grayscale and child checks are open.

## Cost

About 400,000 triangles and 220 renderers in the scene. The Mobile tier now uses full render scale, 4x MSAA, soft 2048 shadows with two cascades, and post-processing. Lower these first if a phone misses its frame budget.

![The forest running on a Galaxy S25 FE with the movement stick held.](galaxy-s25-fe.png)

**Galaxy S25 FE** (SM-S731B, Android 17, Vulkan, 2340 × 1080), development build, first 90 seconds on 24 December 2026:

| Measure | Result |
| --- | --- |
| Frame time after loading | Median 16.7 ms, 95th percentile 16.8 ms, one 33.4 ms frame |
| GPU time | About 10 ms of the 16.7 ms budget |
| Memory (total PSS) | About 510 MB |
| Longest frame while loading | 2.1 s |

The creator then walked both trails and reported no heat or slowdown. Not yet measured: frame rate over a long session, slower phones and both landscape rotations. The battery sensor rose from 31.8 °C to 35.0 °C while charging, with no thermal throttling reported.
