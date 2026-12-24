# Explorer turnaround

- Status — prototype, awaiting review
- Date — 2026-12-24
- Creator and tool — Codex for Zuppi using OpenAI’s built-in image generation tool (`image_gen`).
- File — [Explorer_Turnaround.png](Explorer_Turnaround.png), 1672 × 941 px, sRGB PNG

## References in prompt order

1. [forest-a.png](../../../../../docs/art/concepts-v1/forest-a.png)
2. [wardrobe.png](../../../../../docs/art/concepts-v1/wardrobe.png)
3. [home-day.png](../../../../../docs/art/concepts-v1/home-day.png)

## Modeling notes

Front, left-facing profile (character’s left side) and back in a relaxed A-pose. The character’s right appears on the viewer’s left in front view. These are generated modeling guides. Verify depths and joint locations during blockout.

The face, jacket front and cream wrist trim follow Wardrobe. Forest A and Home Day show the backpack and the run pose, with less visible wrist trim. The bun sits centrally in the neutral rear view.

ImageMagick 7.1.2-30 aligned the three panels with less than 0.5% adjustment to scale. Measured from the top of the image, all views share a crown at y = 25 px and feet at y = 910 px. Inspected the sheet for matching features, limb count, profile, framing and stray lettering.

## Generation prompt

> Create a polished stylized 3D character modeling turnaround for Zuppi in wide landscape format. Exactly THREE unclipped full body orthographic projections of the very same model in a single horizontal row. LEFT straight-on front, MIDDLE mathematically exact 90 degree side profile facing screen left (one eye visible, far arm and far foot occluded), RIGHT perfectly straight back. No three-quarter views. One fixed relaxed A-pose rotated in place. Head level, gaze straight ahead, arms straight diagonally down and out, relaxed hands clear of torso, feet slightly apart parallel and planted. Lock uniform scale, crown, eyes, shoulders, hips and soles to precisely the same heights across all three views, generous clear gutters and thin outer margin. Plain solid warm off-white background, perfectly even diffuse studio illumination, soft tactile sculpted materials like the references. No scenery, additional characters, ground line drawing, shadows on background, watermark, text, UI, numbers, frames, notes or props. Reproduce the explorer child from image 1 Forest A exactly. Image 2 Wardrobe is the identity reference for the face, front hairstyle, clothing and proportions. Image 3 Home Day confirms the rear silhouette. Warm medium brown skin, freckles, round cheeks, big brown eyes and small closed smile. Dark chocolate swept front wave and ONE large round high bun at back of crown. Red knit scarf with one short end centered on chest. Soft teal jacket with two golden buttons down front, two low patch pockets and narrow cream fleece wrist cuffs like Wardrobe. Navy trousers, short brown leather boots with fluffy cream cuffs. Small warm brown leather backpack as in Forest A, loop handle, stitched rounded flap, ONE central round brass stud on a short tab, two thin brown shoulder straps with brass buckles. No patch. Maintain exactly the same clothing details, anatomy, bun, proportions, backpack and colors across all views.

## Usage

Internal visual development under the applicable generation service terms. Only Zuppi project art was supplied. No separate third-party license or attribution instructions were provided. Rights, attribution and design approval are pending before distribution. No Unity import or device test.

## Blender follow-up · 24 December 2026

[Explorer prototype and review](../ASSET.md) · [Matched views](../renders/round-09.png) · [Wardrobe](../renders/wardrobe.png)

Used this guide for the front, side and back landmarks. The source drawing remains unchanged. The model uses 820 drawing pixels from the swept crown at y = 90 to the ground at y = 910 for 1.31 m. The high knot sits above that measurement. The hoodless jacket, centered scarf end and unpatched pack follow this sheet. Wardrobe supplies the expression and alternatives. Forest A supplies the rear walking target. Reference pixels appear in comparison sheets only. The resulting character remains a prototype, awaiting review.
