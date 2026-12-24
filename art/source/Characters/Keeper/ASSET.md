# Keeper · River otter bridge keeper

**Status** — prototype, awaiting review  
**Creator** — OpenAI Codex for Zuppi, 24 December 2026  
**Decision** — isolated character study. Human design, rights and build approval pending.

[Final comparison](renders/round-10.png) · [Front](renders/front.png) · [Side](renders/side.png) · [Back](renders/back.png) · [Face](renders/face.png) · [Wave](renders/wave.png) · [Motion samples](renders/motion.png)

## Design and source

[Keeper.blend](Keeper.blend) is the editable master. [build_keeper.py](build_keeper.py) generates the geometry, atlas, skin, actions, studio and [Keeper.fbx](Keeper.fbx). It adapts the project’s [Zuppi build method](../Zuppi/build_zuppi.py), including voxel remeshing, resurfacing, directional texture noise, studio and export settings. The [turnaround](reference/Keeper_Turnaround.png) sets the dimensions, expression and clothing. [Forest A](../../../../docs/art/concepts-v1/forest-a.png) guides the invitation pose, angled view and light. Only the review sheets contain reference pixels.

See the [turnaround generation record](reference/ASSET.md) and [Forest A provenance](../../../../docs/VISUAL_DIRECTION.md#sources-and-use). Internal prototype use under applicable OpenAI service terms. No external model, motion, scanned surface, font or other third-party asset was added. No separate third-party license or credit requirement was supplied. Confirm rights and attribution before distribution.

The sculpt uses the 648 px crown-to-sole distance as 1.15 m. A shaped loft with orbital recesses, cheeks and chin goes through a 2.6 reference-pixel voxel remesh and six smoothing iterations. The resurfaced head, mouth cavity, torso, upper paws, haunches and paddle tail share one closed surface of 3,494 vertices. The lips roll back into the smile. The tongue, eye contours, highlights, cupped ears, brows, nose, three solid whiskers per cheek, digits and feet are fitted details. Short mesh tufts break the crown outline. No particle hair.

The separate skinned Apron object contains closed bib and pocket shells with 5 reference pixels of depth, a neck loop, waist band, back bow and two brass fasteners. The weave and stitches are painted into the atlas. Both objects share Keeper Velvet. Keeper Eyes and Keeper Brass supply the two other finishes.

## Rebuild and inspect

Run one process at a time from this folder. Blender 5.3.1 with bundled NumPy, Cycles CPU, 512 × 512, 16 samples. The first command replaces the generated source, export, maps and five stills. Save manual edits separately. The second starts empty and checks the exported file.

```sh
blender -b --factory-startup --python-exit-code 1 --python build_keeper.py
blender -b --factory-startup --python-exit-code 1 --python build_keeper.py -- verify
```

Optional review sheets require ImageMagick 7.1.2-30. The first command reads the stills and project references and writes a new comparison. The second renders 8-sample motion thumbnails. Rounds 01–09 are historical.

```sh
blender -b --factory-startup --python-exit-code 1 --python build_keeper.py -- compare latest
blender -b --factory-startup --python-exit-code 1 --python build_keeper.py -- motion
```

Use the Action Editor on Keeper. Play Idle over 1–91 or Wave over 1–73 at 30 fps. Set the playback end to match the action. Wave loops with the otter’s left arm raised. The motion sheet shows Idle frames 1, 23, 46 and 68 above Wave frames 1, 10, 19 and 28. The studio floor, three lights and camera remain in Blender.

Keep the textures folder alongside both files. [Base color](textures/Keeper_BaseColor.png) is sRGB and [tangent normal](textures/Keeper_Normal.png) is non-color data. The source faces Blender −Y with anatomical right at −X. Export uses scale 1, FBX unit conversion, −Z forward, Y up, selected meshes and rig only, triangles, relative texture paths, no extra leaf bones and one baked key per frame. Intended Unity facing is +Z.

## Verification · Blender 5.3.1

The saved master reopened with both relative texture paths and actions. A separate empty scene imported the FBX with zero animation offset.

| Measurement | Result |
| --- | --- |
| Rest bounds | Height 1.151714 m including tufts. Both soles at Z = 0 within 0.000001 m |
| Meshes | Otter 6,124 vertices and 11,992 triangles. Apron 1,964 vertices and 3,884 triangles. Total 8,088 vertices and 15,876 triangles. Two triangles per edge on each closed component |
| Materials and maps | Three distinct materials and two 1024 × 1024 maps. One UV layer per mesh |
| Skin | 11 bones. Root, Body, Head, paired arms, hands and feet, Tail and Tip. Normalized weights with at most two influences |
| Idle | 3 seconds, imported frames 0–90. 181 samples. Maximum endpoint coordinate difference 1.04 × 10⁻¹⁷ m or less |
| Wave | 2.4 seconds, imported frames 0–72. 145 samples. Maximum endpoint coordinate difference 1.02 × 10⁻¹⁸ m or less |
| Contact | No root transform change. Maximum sole and tail contact errors below 0.0000001 m. No apron-to-otter triangle intersections in 326 samples |

Blender prefixes both imported action names with `Keeper|Keeper|`. Checks cover each integer frame and midpoint, including endpoints. The verifier also checks nonadjacent triangles within each connected otter surface for folds. Fitted detail pieces overlap at their attachments. Sampling does not establish continuous clearance at arbitrary times, during transitions or under retargeting.

## Comparison log

The reference is on the left of each pair. Top row shows front and profile, middle row back and Forest A, bottom row face. Orthographic comparisons use the same scale and ground line. The angled view uses Wave frame 1 and a warm studio rim. The first four views use Idle frame 1.

| Round | Largest difference and decision |
| --- | --- |
| [01](renders/round-01.png) | A square color break surrounded the mouth and the whiskers collapsed in profile. Continue cheek UVs into the lips and sweep the whiskers back. |
| [02](renders/round-02.png) | The cheek hid the mouth from the side. The tail join was angular and the closed paw lost the gesture. Recess the cheek, relax the tail root and separate the digits. |
| [03](renders/round-03.png) | The eyes stretched inward and the smile corners pinched. Repaint the iris coordinates and trace a deeper lip contour. |
| [04](renders/round-04.png) | The tongue appeared in profile. Small cheek dimples and a strap over a button remained. Redistribute cheek vertices and move the neck loop. |
| [05](renders/round-05.png) | The apron looked clear but the imported ties and collar crossed the coat. Fit both edges of each band and shorten the bow ends. |
| [06](renders/round-06.png) | Collar corners flared and the wave lifted too much of the tail. Round the collar, delay the tail bend and adjust the wrist. |
| [07](renders/round-07.png) | The waving paw turned edge-on. Rebalance shoulder and wrist rotation and spread the tail weights to avoid folds. |
| [08](renders/round-08.png) | The digits still merged and the tail barely cleared the hip. Open the paw toward the camera, extend the tail sweep and deepen the pupils. |
| [09](renders/round-09.png) | The invitation read more clearly. The eyes sloped forward and the upper lip was angular in profile. Deepen the sockets and round the pads. |
| [10](renders/round-10.png) | Retain for review. The broad cream face, six whiskers, smile and waving silhouette carry through the two poses. |

The fur and fabric look smoother than the drawings. The muzzle is more pointed in profile, the toes are less defined and the grounded tail shows between the feet from the front. The free paw reaches farther forward than in Forest A. The character has a fixed smile. Human recognition, gameplay distance, Unity import and playback, mobile shading, compression and device cost remain unverified.
