# Treasure trail · Enchanted Forest

**Status** — Prototype, awaiting review.  
**Creator** — Codex (gpt-6.3-astra) for Zuppi, 26 December 2026.

[Concept sheet](reference/Trail_Props.png) · [Houses](renders/houses.png) · [Stones](renders/stones.png) · [Clearing](renders/clearing.png) · [Phone size](renders/phone.png) · [Patch](sprites/TrailPatch.png)

## Rebuild

From this directory, with Blender 5.3.1 on the path and Pillow and NumPy available to Python 3, run

```sh
blender -b --factory-startup --python-exit-code 1 -P build_trail.py
python3 build_patch.py
```

[build_trail.py](build_trail.py) creates [Trail.blend](Trail.blend), one mesh per [FBX](fbx/) and four Cycles previews. The saved file arranges the editable objects at metre scale. Each export is made at the origin before staging. Keep [the kit textures](../Kit/textures/) beside this folder. The Blender file references them with relative paths. [build_patch.py](build_patch.py) draws the transparent 512 × 512 badge at four times its output resolution and downsamples it. The generated concept is a separate visual reference.

## Placement

Blender uses metres, +Z up, **−Y front**, +X to the viewer's right. WorkBoard's front panel in [build_kit.py](../Kit/build_kit.py) is the face at Y = −0.012. Coordinates below are local Blender XYZ before FBX conversion. Place ground props at their base centre. Start with all rotations zero.

| Parent | Child | Offset (x, y, z) in metres | Motion |
| --- | --- | --- | --- |
| StumpHouseRound | DoorRound | (−0.430, −0.640, 0.250) | Rotate −100° about Z |
| StumpHouseSquare | DoorSquare | (−0.430, −0.640, 0.250) | Rotate −100° about Z |
| Either house | TopBird or TopLantern | (0, 0.035, 1.700) | Place the feet or base on the short stub |
| LeafPileOpen | Chest | (0, 0, 0) | Replace the closed heap at the same point |
| Chest | ChestLid | (0, 0.275, 0.400) | Rotate −108° about X for the open pose |
| Chest | One treasure | (0, 0, 0.262) | Stand on the cloth with the lid open |

Both doors turn from the bottom of the left hinge line as viewed from outside. The closed plank faces align with the front trim. A round door uses the bottom left corner of its bounding square. The lid turns at the centre of the rear hinge line. Its underside meets the rim at 0.400 m. The prizes stand above the closed lid's interior height, so show the full-size prize after opening. The note rests horizontally along X.

## Mesh inventory

Sizes include hardware and are rounded to the nearest centimetre. Each triangle count includes all material slots.

| Piece | W × D × H (m) | Triangles | Limit |
| --- | --- | ---: | ---: |
| [StumpHouseRound](fbx/StumpHouseRound.fbx) | 1.60 × 1.50 × 1.70 | 4952 | 5000 |
| [StumpHouseSquare](fbx/StumpHouseSquare.fbx) | 1.60 × 1.50 × 1.70 | 4888 | 5000 |
| [DoorRound](fbx/DoorRound.fbx) | 0.86 × 0.21 × 0.86 | 896 | 900 |
| [DoorSquare](fbx/DoorSquare.fbx) | 0.86 × 0.21 × 0.86 | 816 | 900 |
| [TopBird](fbx/TopBird.fbx) | 0.42 × 0.41 × 0.45 | 1600 | 1800 |
| [TopLantern](fbx/TopLantern.fbx) | 0.33 × 0.30 × 0.50 | 1296 | 1500 |
| [StoneTurtle](fbx/StoneTurtle.fbx) | 1.50 × 1.20 × 0.80 | 2810 | 3500 |
| [StoneFrog](fbx/StoneFrog.fbx) | 1.20 × 1.10 × 0.95 | 3356 | 3500 |
| [MushroomTall](fbx/MushroomTall.fbx) | 0.70 × 0.70 × 1.25 | 1564 | 1600 |
| [OldStump](fbx/OldStump.fbx) | 0.90 × 0.90 × 0.55 | 1328 | 1500 |
| [LeafPile](fbx/LeafPile.fbx) | 1.10 × 1.00 × 0.35 | 2336 | 2500 |
| [LeafPileOpen](fbx/LeafPileOpen.fbx) | 1.50 × 1.40 × 0.20 | 2416 | 2500 |
| [Chest](fbx/Chest.fbx) | 0.80 × 0.55 × 0.40 | 1872 | 3000 |
| [ChestLid](fbx/ChestLid.fbx) | 0.80 × 0.55 × 0.23 | 1008 | 1800 |
| [TreasureLantern](fbx/TreasureLantern.fbx) | 0.31 × 0.22 × 0.45 | 1248 | 2500 |
| [TreasureShell](fbx/TreasureShell.fbx) | 0.42 × 0.30 × 0.40 | 1860 | 2000 |
| [TreasureBell](fbx/TreasureBell.fbx) | 0.43 × 0.22 × 0.40 | 1338 | 2000 |
| [NoteScroll](fbx/NoteScroll.fbx) | 0.38 × 0.13 × 0.13 | 580 | 600 |

The kit's `Piece` builder writes smooth custom normals, UVs and the `Paint` corner attribute. RGB holds sRGB paint. On Bark, Stone and Timber the alpha controls paint over texture. Clean paint has alpha 1. Leaf alpha is wind weight, kept at 0 throughout. Both lanterns suggest warm glass with opaque paint. Neither needs emission, a light or an extra material. FBX uses −Z forward, Y up, FBX_SCALE_UNITS, LINEAR colors, relative paths, mesh smoothing OFF and no animation.

## Review notes

- The perspective camera is 6 m from the house row at about 1.19 m eye height. The small comparison normalizes the assemblies to roughly 90 px tall. At that size in grayscale, the round frame, straight lintel, bird's cheeks and lantern's square cage remain distinct. The low plate dome contrasts with the two high eyes and wide haunches. The stone close-ups include rear views.
- The clearing shows a pair of mushrooms, the low cut stump and both heap states. The ring leaves about 0.96 m clear. The final row adds a closed chest and enlarged views of the three prizes and note. The patch was checked alongside BridgePatch at 80 px.
- The build checks the budgets and samples both door swings and the lid at 1° intervals. It allows 0.1 mm at the lid and cloth contact surfaces. The closed and open fits were also inspected in the renders. All 18 FBXs were reimported into Blender and checked for dimensions, triangle counts, material names, custom normals, UVs and Paint.
- These are Blender studies. Unity import, in-motion recognition at 6 m, child testing and physical phone cost remain open.

## Sources and rights

Original procedural meshes modeled from the [sheet](reference/Trail_Props.png), guided by [Forest A](../../../../docs/art/concepts-v1/forest-a.png), [Zuppi's seed wings](../../../../docs/art/zuppi-seed-glider-v1.png), the [art bible](../../../../docs/ART_BIBLE.md) and [bridge view](../../../../docs/art/reviews/v04/bridge.png). The bird faces forward and the doors hinge on the viewer's left. Each ornament sits on a central stub.

The builder adapts the project's [forest kit](../Kit/ASSET.md) helpers, shader preview, lighting and export settings. Bark, Stone and Timber reuse its color-corrected [shared prototypes](../../Shared/textures/ASSET.md) unchanged. The badge adapts the border, 30 stitches and flat palette from [build_interface.py](../../Interface/build_interface.py) and [BridgePatch](../../Interface/sprites/BridgePatch.png) with an original winged lantern. No external meshes, images or texture maps were added.

The concept sheet was generated once with OpenAI's built-in image generator from the following prompt, with Forest A supplied in the brief. The PNG is unmodified. Generated work is subject to the applicable service terms. Internal project prototypes only. No separate third-party asset license or additional attribution identified. Creator, rights and distribution review pending.

<details>
<summary>Concept prompt</summary>

Create ONE original landscape 3D prop design sheet for Zuppi’s Enchanted Forest treasure trail. Use the supplied Forest A as style inspiration only. Rounded hand-sculpted toy-like shapes, chunky bevels, stylised bark and pillowy moss, honey sunlight from upper left, soft cool contact shadows. Charming, readable at tiny scale. Seamless pale parchment background, no scenery, lettering, borders, UI or characters. Organise separate complete objects in three airy rows like a model maker’s catalogue, views near front, slightly above.
Top row: two squat fat tree stump cottages with spreading roots, flat thick moss caps, little steps and short top stubs. First has a ROUND teal plank door in a chunky circular honey wood frame, brass round knob on right and plump blue songbird with cream bib and beak perched on top. Second has a SQUARE teal plank door with straight lintel and the same knob and a wooden box lantern with warm glass and loop on top. Beside these show one door swung out to reveal a dark recess. 
Middle row: two contrasting mossy grey stone landmarks, first a low sleeping turtle boulder with big domed polygonal shell plates, protruding head and stub feet, second a tall seated frog boulder with two high eye bumps, broad smile, folded legs. Then one tall red spotted mushroom, a low ringed cut stump, and an autumn heap of broad loose golden, orange and green leaves.
Bottom row: a parted ring of leaves around an OPEN little curved-lid treasure chest of rounded warm planks, dull gold straps and cream cloth lining. Show each prize separately at generous size: a gold lantern with honey glass and exactly two broad golden maple seed wings on its crown (one upright at viewer left and one sweeping right), a pearly cream spiral river shell striped with teal, a silver-blue bell hanging in a tiny wooden arch topped by a green leaf, and a rolled parchment note lying horizontally tied with a teal ribbon.

</details>
