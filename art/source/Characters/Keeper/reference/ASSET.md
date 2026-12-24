# Otter keeper turnaround

- Status — prototype, awaiting review
- Date — 2026-12-24
- Creator and tool — Codex for Zuppi using OpenAI’s built-in image generation tool (`image_gen`).
- File — [Keeper_Turnaround.png](Keeper_Turnaround.png), 2172 × 724 px, sRGB PNG

## References in prompt order

1. [forest-a.png](../../../../../docs/art/concepts-v1/forest-a.png)
2. [zuppi-seed-glider-v1.png](../../../../../docs/art/zuppi-seed-glider-v1.png)

## Modeling notes

Front, left-facing profile (character’s left side) and back in a relaxed A-pose. The character’s right appears on the viewer’s left in front view. These are generated modeling guides. Verify depths and joint locations during blockout.

Forest A shows the keeper waving at an angle. The tail extends straight back for this pose. The centered apron bow and neck loop are inferred. The rear tail tip projects 7 px below the foot line. Use the paws for ground alignment.

ImageMagick 7.1.2-30 aligned the three panels with less than 0.5% adjustment to scale. Measured from the top of the image, all views share a crown at y = 39 px and feet at y = 687 px. Inspected the sheet for matching features, limb count, profile, framing and stray lettering.

## Generation prompt

> Create a polished stylized 3D character modeling turnaround for Zuppi in wide landscape format. Exactly THREE unclipped full body orthographic projections of the very same model in a single horizontal row. LEFT straight-on front, MIDDLE mathematically exact 90 degree side profile facing screen left (one eye visible, far arm and far foot occluded), RIGHT perfectly straight back. No three-quarter views. One fixed relaxed A-pose rotated in place. Head level, gaze straight ahead, arms straight diagonally down and out, relaxed hands clear of torso, feet slightly apart parallel and planted. Lock uniform scale, crown, eyes, shoulders, hips and soles to precisely the same heights across all three views, generous clear gutters and thin outer margin. Plain solid warm off-white background, perfectly even diffuse studio illumination, soft tactile sculpted materials like the references. No scenery, additional characters, ground line drawing, shadows on background, watermark, text, UI, numbers, frames, notes or props. Reproduce exactly the small waving brown river otter bridge keeper standing between the rope posts in the center of image 1 (Forest A). Image 2 seed glider is a reference for soft short fur rendering ONLY, disregard that character and its features and layout. Keeper only. Use an extra-wide canvas about 3:1 to fit its broad body and tail. Squat friendly adult otter, low wide stance, little rounded ears, chestnut-brown short dense fur, slightly darker paws, warm dark eyes with whites, raised eyebrows, large cream cheeks and whisker pads, cream chin, dark broad rounded triangular nose, three fine pale whiskers each side, happy open smile with a little pink tongue. Round head about 36 percent of total height, very short neck, stout pear torso, short arms and very short legs, round bare paws. Single thick long brown otter tail tapering to a rounded end, extends straight behind along the ground, centered and foreshortened in rear, hidden from front. Only clothing is the plain brick-red canvas bib apron with two round gold fasteners at bib corners, one large rounded stitched front patch pocket, red neck loop and a thin red waist tie knotted in a small bow at center back above tail. No tools, no shoes, no teeth sticking out. Keep all features consistent.

## Usage

Internal visual development under the applicable generation service terms. Only Zuppi project art was supplied. No separate third-party license or attribution instructions were provided. Rights, attribution and design approval are pending before distribution. No Unity import or device test.

## Blender follow-up · 2026-12-24

The [Keeper prototype](../ASSET.md) uses the unchanged turnaround for the front, profile, back and face comparisons. [Forest A](../../../../../docs/art/concepts-v1/forest-a.png) guides the separate Wave pose. At 1.15 m per 648 px the soles define the ground plane. The tail touches that same plane, so its underside shows between the feet from the front. Reference pixels occur only in the comparison sheets. Design and rights review remain open.
