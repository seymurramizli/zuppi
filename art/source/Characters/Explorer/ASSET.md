# Explorer · Enchanted Forest

**Status** — prototype, awaiting review  
**Creator** — OpenAI Codex for Zuppi, 24 December 2026  
**Decision** — Internal character study. Human design and rights review pending. No build approval.

[Final comparison](renders/round-09.png) · [Portrait](renders/portrait.png) · [Wardrobe](renders/wardrobe.png) · [Motion](renders/motion.png)  
[Blender](Explorer.blend) · [FBX](Explorer.fbx) · [Rebuild script](build_explorer.py)

## Source and use

The [turnaround](reference/Explorer_Turnaround.png) sets the scale, neutral stance and clothing landmarks. Its [record](reference/ASSET.md) preserves the generation prompt and source chain. [Wardrobe](../../../../docs/art/concepts-v1/wardrobe.png) guides the face and options. [Forest A](../../../../docs/art/concepts-v1/forest-a.png) guides the view over the pack. See [project provenance](../../../../docs/VISUAL_DIRECTION.md#sources-and-use).

The generator adapts the project's [Zuppi workflow](../Zuppi/build_zuppi.py) for a new sculpt, strand sweeps, UVs, procedural maps, weights and motion. It reuses the studio and FBX conventions. Reference pixels appear only in comparison sheets. No outside mesh, texture, typeface or motion library was added. Internal prototype use under applicable OpenAI service terms. No separate third-party attribution or license was supplied. Confirm terms and credits before distribution.

## Inspect and reproduce

Open Explorer.blend with textures beside it. Select the Explorer armature and choose a clip in the Action Editor. Use frames 1 through the last frame in the table below. For a loop, play through the frame immediately before the repeated endpoint. The floor, lights and camera stay in Blender.

Run these commands one at a time from this directory. The first replaces the model, maps and previews, so preserve manual edits separately. The second assembles the final comparison from the renders and three-view sheet plus Forest A. The third starts empty and tests the saved FBX. Comparisons 01–08 record earlier geometry.

```sh
blender -b --factory-startup --python-exit-code 1 -P build_explorer.py
blender -b --factory-startup --python-exit-code 1 -P build_explorer.py -- compare 9
blender -b --factory-startup --python-exit-code 1 -P build_explorer.py -- verify
```

Blender 5.3.1 with bundled NumPy 2.3.4. ImageMagick 7.1.2-30 assembles sheets. Cycles CPU, 12 final samples, denoising and a 512 px long edge per view. Optional modes include `export`, `views`, `motion`, `wardrobe`, `face N` and `round N`. Use an unused number for new comparisons.

The head starts with a continuous loft in the drawing's coordinates. Cheeks, eye sockets, nose and smile corners are shaped in the same surface before voxel remeshing, five smoothing passes and radial resurfacing. Denser rings follow the nose and mouth. Eyelids, irises, brows, highlights and smile follow that surface. Fluted sweeps form the gathered hair, forelocks and tied sections. Each alternative has its own complete hair mesh. The palm tapers into four pads with shallow grooves and a separate thumb. The coat hem follows the thighs, and a two-link leg solve accounts for the sole angle.

Claude Code relaxed the Idle arms on 24 December 2026 and re-exported the FBX. The clip checks passed again. The standing renders other than the motion sheet show the earlier arm pose.

## Customization

Each object uses one slot. All eight meshes share one armature. Show **one** of Curls, Bun or Puffs with both viewport and render visibility, starting with Bun. All three share Explorer Hair. The Blender source stores both switches. The FBX carries visibility for the alternatives. Set the active style explicitly in any importer or renderer that ignores those flags.

Use [Explorer_BaseColor](textures/Explorer_BaseColor.png) as sRGB and [Explorer_Normal](textures/Explorer_Normal.png) as a tangent normal map with linear sampling. Both are 1024 × 1024. The first four materials multiply pale detail islands by a base color in linear space. Skin includes local cheek warmth and freckles. The fixed islands hold the non-tinted palette. The Blender Tint node exposes the multiplier. FBX stores the texture and diffuse color separately. Recreate the multiplication when binding replacement materials in an engine.

| Mesh or slot | Preview base colors in sRGB hex |
| --- | --- |
| Skin, including ears and hands | 78432F · AB633F · DB905D · F4AE79 · FFCF9F |
| Hair | 302426 · 503332 · A6532D · E4AB55 |
| Jacket | 306673 · AC4141 · F1AC2D |
| Scarf, paired by outfit | BD402D · C94838 · FFBF39 |
| Trail | Fixed palette for expression lines, trousers, boots, fleece, hardware and pack |
| Eyes | Fixed whites, iris, pupil and catchlights |

The [15-look sheet](renders/wardrobe.png) reads from dark to light across each row. Rows are Curls, Bun and Puffs. The center is the default. Every hairstyle appears with every outfit and all four hair colors. These are concept-based preview colors. The sheet samples 15 of 180 permutations. The palette choices share geometry.

## Empty-scene FBX measurements

Metres, feet at Z = 0 within 0.000001 m, front toward Blender −Y and anatomical right at −X. The swept crown measures 1.310 m after excluding the 520-vertex knot. The FBX uses scale 1, FBX unit conversion, −Z forward, Y up, triangulation, relative external textures, no leaf bones and all four actions baked each frame without simplification or NLA strips. Export isolates the character so hidden hair variants are included.

| Visible style | Vertices | Triangles | Highest point |
| --- | ---: | ---: | ---: |
| Curls | 10,614 | 20,888 | 1.310 m |
| Bun | 10,484 | 20,656 | 1.416 m |
| Puffs | 10,524 | 20,732 | 1.335 m |

The importer found one armature, 20 bones, normalized weights with at most two influences, six materials and two maps. Bun alone was enabled in the imported viewport. The horizontal ground root keeps the hips independently translatable. A vertical root initially caused the importer to connect the hips and lose their displacement, sinking a running foot by 20 mm. Reorienting the root resolved this.

| Clip at 30 fps | Source | Re-import | Largest endpoint difference |
| --- | --- | --- | ---: |
| Idle | 1–91 | 0–90 | 0 m |
| Walk | 1–31 | 0–30 | 0 m |
| Run | 1–21 | 0–20 | 0 m |
| Wave | 1–73 | 0–72 | 0 m |

The [motion sheet](renders/motion.png) follows that row order. Wave returns to rest. Imported names have rig prefixes. Every integer frame was evaluated across all meshes. Root position stayed fixed. Ground error was below 0.000001 m, allowing the run's airborne phase with up to 0.00491 m under the lower boot. Triangle overlap tests found no contact between each hairstyle and the scarf or upper pack region, or between hands and central coat. Fitted parts overlap internally at joins. These checks do not rule out all intersections or subframe clipping.

## Visual review

References are on the left of each pair. The first three rounds compare the face to the turnaround and wardrobe. The next six use the same [front](renders/front.png), [profile](renders/side.png), [back](renders/back.png), [face](renders/face.png) and [walking](renders/trail.png) crops. The trail uses Walk frame 25 in the final studio pass.

| Round | Largest differences and decision |
| --- | --- |
| [01](renders/round-01.png) | Irises filled the openings, the nose disappeared and the cheeks were narrow. Increase white space, round the cheeks and strengthen the nose. |
| [02](renders/round-02.png) | The eyes read more clearly. The nose still looked flat, the smile heavy and the upper lids bare. Reshape the bridge, thin the mouth and roll the lids. |
| [03](renders/round-03.png) | The lit lid edge was too thick. The fringe touched the brow and a pale break showed above it. Recess the lids, lift the wave and cover the part. |
| [04](renders/round-04.png) | The rear scalp was exposed, the stud stood off the flap, and the wrong boot lifted. Extend the hair, seat the tab and stud, and change the stride phase. |
| [05](renders/round-05.png) | Hair became dark and ridged. The ankle showed little sole and the hands lost their grooves. Soften the ridges, roll the boot and deepen the pads. |
| [06](renders/round-06.png) | The sole read better. The pack clasp lacked a highlight, and the raised knee crossed the coat in Run. Weight the hem to the thighs and reduce the lift. |
| [07](renders/round-07.png) | The nape crossed the scarf in motion. The nose shadow and flat brass competed with the smile. Trim the nape, shade the clasp and soften the nose. |
| [08](renders/round-08.png) | A strip of neck opened up, and the nose was pointed in profile. Lower the nape slightly, add facial rings and round the tip. Add pocket stitching and round the boots. |
| [09](renders/round-09.png) | Retain for review. The sweeping fringe, eyes, short scarf tail and central pack read together. The nose and ears have less relief, the hair and fleece have broader detail, and the walking arms hang straighter than in the paintings. |

The studio walking crop does not reproduce the forest lighting or ground. The face has a fixed expression. Unity material binding, visibility, Humanoid mapping, root and stride behavior at gameplay speeds, forest shade, compression and phone cost remain untested. No game files or project documents were changed for this study.
