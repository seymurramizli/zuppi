# Forest kit · Enchanted Forest

**Status** — prototype, awaiting review. No build approval.
**Creator** — Claude Code for Zuppi, 24 December 2026.

[build_kit.py](build_kit.py) generates every mesh, [Kit.blend](Kit.blend), the FBX files and previews in Blender 5.3.1. Shapes follow [Forest A](../../../../docs/art/concepts-v1/forest-a.png). Textures are color-corrected copies of the [shared prototypes](../../Shared/textures/ASSET.md). No outside meshes or textures were used. Confirm rights and credits before distribution.

PlankCover, DeckPlankBroad, DeckPlankNarrow, DeckBand and DeckBeams were added for the bridge mission. PlankStack no longer includes its cloth.

Vertex color holds the paint in sRGB. Alpha is wind weight on leaves and paint opacity over the texture elsewhere.

[Unity views](renders/unity/) come from an isolated copy of the project in the macOS Editor with the Mobile renderer. About 400,000 triangles and 220 renderers sit in the whole scene. Phone cost is unmeasured. The preview raises render scale to 1, MSAA to 4x, shadows to 2048 with two cascades, and turns on soft shadows and post-processing. ArchTree is unused until it has colliders.
