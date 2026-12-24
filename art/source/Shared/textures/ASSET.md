# Enchanted Forest surface textures

- Status — prototype, awaiting review
- Date — 2026-12-24
- Creator and tool — Codex for Zuppi using OpenAI’s built-in image generation tool (`image_gen`).
- Format — 1024 × 1024 px opaque 8-bit RGB PNGs. Use the base colors as sRGB with repeat wrapping in both directions. Each preview shows four copies at half scale.

## Files and repeat checks

The last two columns show the mean absolute change per RGB channel across each wrap in 8-bit values. Each falls below the 99th percentile of the corresponding interior row or column changes. I inspected each tile and 2×2 preview and found no hard lines at the repeat boundaries.

| Base color | Preview | Left to right | Top to bottom |
| --- | --- | ---: | ---: |
| [TwistingBark](TwistingBark_BaseColor.png) | [2×2](TwistingBark_2x2.png) | 1.99 | 1.11 |
| [WornBridgePlanks](WornBridgePlanks_BaseColor.png) | [2×2](WornBridgePlanks_2x2.png) | 1.02 | 3.02 |
| [Moss](Moss_BaseColor.png) | [2×2](Moss_2x2.png) | 2.07 | 2.42 |
| [ShortGrass](ShortGrass_BaseColor.png) | [2×2](ShortGrass_2x2.png) | 1.57 | 1.77 |
| [SandyPath](SandyPath_BaseColor.png) | [2×2](SandyPath_2x2.png) | 1.10 | 1.38 |
| [GreyRiverStone](GreyRiverStone_BaseColor.png) | [2×2](GreyRiverStone_2x2.png) | 1.04 | 1.38 |

The bark waves and plank knots make the repetition easiest to spot. The planks vary slightly in width. For countable bridge pieces, map one board per mesh so the painted joins do not suggest extra boards. Check scale and mipmaps on the intended meshes.

## References and processing

Every generation used [Forest A](../../../../docs/art/concepts-v1/forest-a.png). The planks also used [Bridge Board](../../../../docs/art/concepts-v1/bridge-board.png). The first plank tile produced a double-width board at the wrap. The revision used that draft as image 1 followed by the two project references.

After generation, Node.js 24.12.0 and ImageMagick 7.1.2-30 prepared the repeats. A cosine blend overlapped opposing edges of each 1254 px square by 12 px on both axes, or 48 px horizontally and 40 px vertically for the plank grain. A wrap-aware Lanczos resize produced the base colors. Each preview repeats the final PNG twice per axis without mirroring, then reduces the result to 1024 px.

## Generation prompts

Each initial prompt combined this paragraph with its material description.

> Generate ONE square 1:1 perfectly seamless tileable 3D game base color texture, flat unlit albedo. Use image 1 Forest A as material and soft painted style reference only. Extract the character of the requested surface into a new continuous texture covering the entire square edge to edge. Orthographic perpendicular close view, a flat UV swatch in even neutral light with absolutely no baked shadows, occlusion, specular highlights, bevel lighting, gradients, light patches, vignette, outline or perspective. Quiet hand-painted gouache marks, soft shapes, gentle hue shifts and restrained contrast, appealing at mobile scale. No frame, text, labels, UI, objects, characters or scenery. A single full-bleed tile, no grid preview. Design true periodic wrap in both directions so every stroke flows uninterrupted through opposite borders, no mirroring.

### TwistingBark

> The warm chestnut brown bark of the large twisting tree trunk at the forest fork. Broad flowing upward sinuous S-shaped ribbons in warm cedar, cocoa and soft russet, fine broken vertical fibrous brushwork and slender organic furrows that fork and rejoin. Smooth stylized bark, relaxed uneven rhythm. No holes, knots, spirals, leaves, moss or branches. Grain flows vertically, exits and reenters at identical x positions.

### WornBridgePlanks

> Worn honey cedar deck planks from the bridge. Image 2 Bridge Board is a reference for the warm honey wood and flowing grain only. Six broad horizontal parallel boards stacked vertically, uninterrupted wood running all the way left to right. Hairline muted brown joins at regular intervals, first and last half boards meet through the wrap. Slightly worn, soft fine painted wavy grain with a few understated small oval knots and pale scuff strokes. Friendly mellow golden tan hues. No end joints, metal, nails, ropes, bands, cracks, black lines, or dark gaps.

### Moss

> A continuous plush carpet of tiny velvety woodland moss like the growth on the tree roots and boulders in Forest A. Soft cloudlike interlocking flecks of muted yellow-green, olive, pear and fern green. Delicate stippled tips with a few loose curls and subtle clusters of many sizes, all equally lit. No grass blades, dirt, plants, flowers or exposed rocks.

### ShortGrass

> A continuous carpet of soft short green meadow grass as seen right at the trail edges. Top down. Small playful groups of tapered short blade brushstrokes lying in varied directions, broad loose quiet patches between. Leaf green with subtle cooler clover green, spring green and light yellow-green tips. Ground completely covered, no exposed earth, flowers, stones or tall tufts.

### SandyPath

> The open sandy footpath in the foreground. Smooth warm apricot buff and soft beige fine packed sandy earth. Quiet broad soft painted washes with subtle irregular small flecks, some scattered tiny rounded pale grains and sparse little flat tan pebble marks. The whole tile is sand, no edges, grass, footprints, stripes, stones bigger than a grain of rice, or cast shadows.

### GreyRiverStone

> The smooth water-worn grey stone surface of a single large river boulder in Forest A. Continuous quiet mineral surface, soft irregular brushy patches of dove grey, cool slate grey and a trace of warm grey, faint cloudy mineral streaks with scattered very fine flecks. Low contrast grey. No individual rocks, cobbles, cracks, water, moss or edges of the boulder.

### Plank revision

> Edit the seamless square painted wood game texture in image 1. Correct only the board spacing and wear. To fix a double-width board at the repeat boundary, show SIX evenly spaced thin horizontal join lines running left to right at 8.3%, 25%, 41.7%, 58.3%, 75%, 91.7% of height. This gives five whole boards and one HALF board along EACH of the top and bottom edges which together make one normal board across the wrap. Top grain continues perfectly into the bottom edge. Grain flows horizontally and matches across left and right. Keep this one continuous square UV tile of edge-to-edge warm worn honey cedar. Gently weather the surface with a few more subtle, short, pale worn streaks and little fine grain scratches in the soft muted honey tan wood. Image 2 Forest A is reference for style and bridge wood tone, image 3 Bridge Board for grain only. Unlit base color, even flat lighting without shadows, no bevel or dimensional shading or vignette. No extra objects, nails, rope, bands, text, border, or UI.

## Usage

Internal visual development under the applicable generation service terms. Only Zuppi project art was supplied. No separate third-party license or attribution instructions were provided. Rights, attribution and design approval are pending before distribution. No Unity import or device test.
