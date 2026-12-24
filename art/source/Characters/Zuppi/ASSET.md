# Zuppi · Seed glider

**Status** — prototype, awaiting review  
**Creator** — OpenAI Codex for the Zuppi project, 24 December 2026  
**Scope** — isolated character study. Human design and rights review pending. No build approval.

[Final comparison](renders/round-08.png) · [Portrait](renders/portrait.png) · [Profile](renders/profile.png) · [Rear](renders/rear.png) · [Walking view](renders/trail.png) · [Motion samples](renders/motion.png)

## Source and rights

[build_zuppi.py](build_zuppi.py) generates the editable [Blender scene](Zuppi.blend), [skinned FBX](Zuppi.fbx), maps and preview poses. Original procedural geometry, UVs, material maps, weights and motion were created here from the project brief. The [seed study](../../../../docs/art/zuppi-seed-glider-v1.png) supplied the character design. [Forest A](../../../../docs/art/concepts-v1/forest-a.png) supplied the walking angle and warmth. Only review sheets contain reference pixels.

The project records the reference generation in the [art bible](../../../../docs/ART_BIBLE.md#provenance) and [concept gallery](../../../../docs/VISUAL_DIRECTION.md). Internal prototype use under applicable OpenAI service terms. No external mesh, scans, image textures, fonts or motion libraries were used. No separate third-party asset license or attribution requirement was supplied. Confirm rights and any credits before distribution.

## Rebuild and inspect

Run from this folder in a fresh background process. The first command replaces the generated source, export, maps and four individual renders. Save manual edits separately. The second starts empty and checks the saved FBX.

```sh
blender --background --factory-startup --python-exit-code 1 --python build_zuppi.py
blender --background --factory-startup --python-exit-code 1 --python build_zuppi.py -- verify
```

Blender 5.3.1, bundled NumPy 2.3.4, Cycles CPU, fixed texture and tuft seeds. Previews use 512 × 512 and 16 samples in the final pass. Optional sheets use ImageMagick 7.1.2-30. Run the commands separately. The comparison reads the two repository references. Rounds 01–07 are historical.

```sh
blender --background --factory-startup --python-exit-code 1 --python build_zuppi.py -- compare
blender --background --factory-startup --python-exit-code 1 --python build_zuppi.py -- motion
```

Use the Action Editor on Zuppi to switch between Idle and Walk. The studio floor, camera and three lights stay in Blender. The selected armature and single character mesh export at scale 1 with FBX unit conversion, −Z forward, Y up, triangulation, no extra leaf bones and both actions baked every frame. Keep the textures folder beside the FBX and Blender file. The source faces Blender −Y for the intended Unity +Z import. Anatomical right is Blender −X. Confirm the Generic rig, axes and material assignments in Unity before integration.

## Construction and measurements

The pear starts as a single loft with cheek volume, recessed sockets and a neck pinch. A 4 mm voxel remesh and six smoothing passes precede radial resurfacing into 45 rings of 56 vertices. The cream heart, bib and belly share the coat UVs. The eyes use concentric lid and cornea contours. The wings have paired curved outlines, tapered roots, camber and painted veins. A five-bone sweep carries the coiled tail. Short mesh tufts appear only at the crown and tail. No particle hair.

| Empty Blender scene after FBX import | Result |
| --- | --- |
| Geometry | 7,845 vertices and 14,054 triangles. Body alone is one connected closed surface with 2,520 vertices and two incident triangles per edge |
| Rest dimensions | Feet at Z = 0 within floating point tolerance. Body crown 0.548 m. Highest wing 0.841 m |
| Materials | Zuppi Velvet and Zuppi Eyes. [Base color](textures/Zuppi_BaseColor.png) in sRGB and [tangent normal](textures/Zuppi_Normal.png) as non-color data, both 1024 × 1024. Eyes use the color atlas only |
| Skin | 16 bones, normalized weights, at most two influences per vertex. Root, body, head, two arms, two feet, two bones per wing and five for the tail |
| Idle | 30 fps, frames 1–91 in source, 0–90 after import. Three-second breath and wing sway |
| Walk | 30 fps, frames 1–31 in source, 0–30 after import. One-second in-place waddle |
| Clip checks | Every integer frame sampled. Both clips moved, both had zero measured endpoint vertex difference, and the lowest foot stayed within 0.000001 m of ground. Blender prefixes the imported clip names with the rig name |

## Comparison log

Each pair shows the reference on the left. The top row covers the portrait and profile. The bottom row covers the back and walking view. The portrait and profile use temporary head, wing and tail poses to approximate the drawings. The rear uses Idle frame 1 and the trail uses Walk frame 3 in studio light. The motion sheet shows four samples of each authored clip, Idle above Walk.

| Pass | Observation and decision |
| --- | --- |
| [01](renders/round-01.png) | The open coil, edge-on upright wing and distant eye weakened the silhouette. Tighten the sweep, twist the wing and turn the head. |
| [02](renders/round-02.png) | The mask read clearly but highlights clipped and the coil remained open. Separate the background light from the character and tighten the inner radius. |
| [03](renders/round-03.png) | The face gained contrast. The tail hid behind the shoulder. Lift it and pose the profile independently. |
| [04](renders/round-04.png) | A gap appeared in the lifted curl. The markings turned with the face. Thicken the inner sweep and shift nape weights toward the spine. |
| [05](renders/round-05.png) | The gap closed. A crease in the turned neck and a pointed wingtip remained. Spread the weight transition and round the tip. |
| [06](renders/round-06.png) | The wing narrowed sharply in profile. Change its pose and give the tail more clearance from the head. |
| [07](renders/round-07.png) | The front silhouette separated cleanly. The coil center still receded. Add depth to the inner turn and branch the veins. |
| [08](renders/round-08.png) | Keep this pass for review. The inner curl reads from behind and the front eyes stay visible. The upright wing stays on Zuppi’s right and the extended wing on the left, reversing Forest A’s illustrated rear arrangement. |

The fur is smoother than the paintings, the eye rims more defined, and the tail rises on a longer diagonal in profile. The trefoil stays centered on the back, so fewer marks show in the portrait. The walking comparison uses a character crop and studio floor. Unity facing, shading, clip playback, movement speed, contact during gameplay, in-forest visibility, compression and device performance remain unverified.
