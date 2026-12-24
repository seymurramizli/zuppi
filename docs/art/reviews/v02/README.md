# V02 · A clearer crossing

**24 December 2026 · Codex visual review · Keep for the prototype**

Can we see the keeper, the break and the optional path from the walking camera? Compare [Forest A](../../concepts-v1/forest-a.png) with these Unity views at small size.

| Original trailhead | Current trailhead |
| --- | --- |
| ![The board is bright and the two decks almost meet.](../v01/normal-start.png) | ![The keeper stands in sunlight and water separates the broken ends.](normal-start.png) |
| ![From the fork the far shore fills most of the opening.](../v01/normal-fork.png) | ![At the fork the river continues through the gap.](normal-fork.png) |

## What changed

1. **Shape.** With the old lighting, [irregular ends alone](../v01/gap/edges-only.png) helped at the bank but revealed little extra water from the start. The sandy landing showed through the far edge. Moving it back 0.99 m removed the overlap. Raising the river and its highlights together by 0.29 m exposed blue between the decks. Compare [start](../v01/gap/normal-start.png), [fork](../v01/gap/normal-fork.png) and [bank](../v01/gap/normal-keeper.png) before changing the light. Keep the level broken ends. Upturned splinters competed with the opening.
2. **Light.** An [initial sun rotation](sun-only.png) of (47°, 72°, 0°) moved the board into shade. The selected rotation (51°, 65°, 0°) catches the keeper and part of the approach. Cooler sky light and blue fog separate the trees. After trying a darker ambient fill, I raised the equator and ground colors to keep faces legible in shade.
3. **Contrast.** Compare [light timber](light-timber.png) with [cedar](cedar.png) at the same 18 m fog start. The darker edges frame the water more clearly in grayscale. Moving the fog start to 21 m, with the end at 43 m, brought out the far edge. The shaded board stays quieter than it did in the [original fog trial](../v01/trial-normal-start.png).

## What reads on the walk

| Cue | Start and fork at small size, normal and reduced |
| --- | --- |
| Keeper | Clear. Sun catches the face and red apron to the right. |
| Gap | Clear in color. Less obvious in grayscale, especially at the start. The view is still more head-on than Forest A. |
| Side trail | Clear. The shaded left path bends around the trunk to the covered stack. |

The blue band grew from **5 to 14 rows at start** and **9 to 16 at the fork** in the 1280 × 720 images, including [reduced start](reduced-start.png) and [reduced fork](reduced-fork.png). To reproduce the color check, count rows 184–244 where at least 36 of columns 616–663 have B−R ≥ 50, B−G ≥ 4 and G−R ≥ 30 in 8-bit RGB, origin top left. This measures visible blue. Child recognition still needs a playtest.

Both wings separate from the backpack in shade at the start. They overlap in profile at the [ferns](normal-ferns.png). The dark board remains visible at the [bank](normal-keeper.png). The break remains visible at the [deck](normal-deck.png) with [highlights off](reduced-deck.png). Eyes and mouths remained visible across all five tones when facing the camera at (0, −4) and (3, 8.9) in X,Z, yaw 205°. The darkest tone has the least mouth contrast in shade.

## Reproduction, cost and next check

- Unity 6000.7.1f1 on macOS, clean copy of `61a2adb` plus the [scene](../../../../game/Assets/Scenes/EnchantedForest.unity) and two new [blockout meshes](../../../../game/Assets/Zuppi/Blockout/). Follow the [five poses and Mobile renderer override](../v01/README.md#reproduce-the-views). Fresh normal baseline captures matched all five originals pixel for pixel. Compare without HUD at about 380 pixels wide and in grayscale.
- Temporary Play Mode tests used the [walking route](../../../../game/Assets/Zuppi/Tests/PlayMode/ForestWalkTests.cs) before and after, with default settings and again with reduced effects, 150% text and large controls. Sampled every 12th update through both branches. Both configurations stopped at Z = 12.49 m before and after. The camera, interaction zones, controls and collisions are unchanged.
- The two meshes replace two cubes, 138 triangles in place of 24. No extra renderers, materials, lights or passes were added. Use the existing straight ends again when building the repaired deck so the broken tips cannot cover countable planks. Recheck both plans at M06.
- Original meshes and unedited captures by Codex for Zuppi, internal prototype under the [blockout terms](../../../ART_BIBLE.md#provenance). No external assets or new attribution. Creator and rights review pending before distribution.
- Run [F06](../../../MVP_BACKLOG.md#p0--walk-the-forest) on the original blockout at `61a2adb` and repeat on this revision. Check the gap, wing contrast and faces in both rotations. Physical comfort, memory and frame timing are open.
