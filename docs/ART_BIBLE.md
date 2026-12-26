# Art bible

**Draft 0.6 · Enchanted Forest · Visual development**

Use the [visual direction and concept gallery](VISUAL_DIRECTION.md) for the preferred mood and framing. Compare [forest A](art/concepts-v1/forest-a.png) with the [repaired crossing](art/concepts-v1/forest-sunset.png). Use the rules below for scale, accessibility and countable objects. For example, the illustrated deck suggests a finished crossing. The actual repair must show the exact number of new planks from the chosen plan.

The trailhead should read in a glance. A pale path curves toward a gap in a sunlit bridge. Beyond it, a small delivery basket waits. A darker trail loops past waist-high ferns and a tied stack of planks. Zuppi's two seed wings catch the light just above the child's elbow. These three shapes tell the player where to go, what needs help and who is coming with them.

![Forest A. A shaded path curls left while the keeper and the broken ends of the bridge stand out against blue water.](art/concepts-v1/forest-a.png)

*Forest A · Gameplay benchmark.* Cover the flowers, sunbeams and waterfall. The red apron, blue opening between two edges of timber and bend in the path still tell the story. Spend the first pass on those shapes. The [Unity comparison](art/reviews/v01/README.md) shows where the blockout loses that information.

## Zuppi, the seed glider

![Prototype concept of a round teal creature with a cream face, two asymmetric golden seed wings and a curled green tail, shown from the front, side and rear](art/zuppi-seed-glider-v1.png)

*Concept A · Design study only. The views suggest shape and materials. They are drawn at different scales and require an aligned turnaround before modeling.*

| Read distance | Keep visible | Check |
| --- | --- | --- |
| Across a clearing | Pear-shaped body, one upright and one outstretched seed wing, curved tail | Fill the silhouette black. Keep space between wings and between tail and body in three-quarter view |
| Following the player | Dark teal back, three cream seed marks, moss-green curl, golden crown | Look from the gameplay camera against shadow, ferns and water. Keep the crown clear of the player's head |
| At the work board | Heart-shaped cream mask, warm eyes, short paws, small smile | A head tilt and an open paw should direct attention to a group without covering a plank |

Start with Zuppi's body at roughly knee height, with the crown reaching toward the child's elbow. Keep the upright wing on Zuppi's right and the extended one on the left as it turns. The tail follows the body on a slow arc. Suggest short velvet through broad color and lighting. Model the curl and wing contours, paint the seed spots, and omit individual hairs and leaf veins at gameplay distance.

### Poses and timing

| Moment | Default performance | Reduced motion |
| --- | --- | --- |
| Idle and follow | A slow breath, short steps, a small pause when the player stops | Still idle and steady travel |
| Curious | Turn once toward a discovery, tuck the nearer paw | Face the point of interest |
| Thinking and encouraging | Tilt the crown, open a paw toward the first bundle | Static pointing pose and a board outline |
| Celebration | Raise both paws once, settle and leave the path clear | A smile and the finished crossing |

Avoid repeated bouncing, anxious expressions and attention loops. Wrong answers never trigger a disappointed pose. Keep the face readable without relying on a spoken line.

Use the eyes to lead a turn, then the face and shoulders. Let the heavy curl settle last. A raised brow and a slight lean invite a closer look. For encouragement, bring the gaze back to the explorer and relax the mouth. At idle the wings should hold their distinct angles. Check the pose at the beginning, middle and end of a turn from behind.

The seed study and Forest A reverse the wings in some views. Follow the character's own right and left as described above. Use Forest A for staging and light. Resolve the turnaround with the creator before rigging.

## Player, keeper and reward

![Wardrobe concept. A soft jacket, simple hair masses, large eyes and two readable figures beside pictured choices.](art/concepts-v1/wardrobe.png)

*Read the face first.* Model hair as a few locks with a clean outer contour. Keep the whites of the eyes, lids and small highlights visible at picker size. Use broad, soft light on skin and cloth, a tighter highlight on the leather flap and a single bright point on the clasp. Check the same child in canopy shade before adjusting a skin swatch. The wardrobe setting and pictured options are illustrative. Preserve the [working picker](art/explorer-picker-prototype.png).

- **Child.** Aim for friendly proportions around four heads tall. Use soft elbows, a clear hand silhouette, sturdy shoes and a small rounded backpack. Test distinct hair shapes, skin tones and interchangeable clothing in shade and sunlight. Keep all combinations available without gender labels. Verify that each hairstyle clears the camera and every outfit fits the same rig.
- **Keeper.** Try a river otter with a low, wide stance and a brick-red canvas apron. A broad paddle tail contrasts with Zuppi's tight curl. Have the keeper face the gap before the repair and the player during conversation. Keep the walkway free.
- **Patch.** Sew a gold arch over a dark river stripe onto the backpack. Show the same motif enlarged beside the keeper's thanks. The arch and stitched edge must remain legible in monochrome. Reserve that spot on every outfit.

**Movement.** Plant the explorer's heel, roll the weight forward and lift the toe. Match stride to actual travel. Check starts, stops and turns for sliding, including a walk at small stick deflection. Let the pack follow the torso with a little delay. Give the keeper a grounded weight shift, one open-handed invitation and room to step aside. A wave can acknowledge the repair while the player crosses. Never hold movement until a gesture finishes or trigger a rule change from a clip.

## Forest layout and composition

```text
                   small overlook
                         │
                   bridge over water
                         │
     covered stack ── work board ── keeper
           ╲                         ╱
       fern clearing             fork
                 ╲                ╱
                     trailhead
```

The diagram shows connections. Check distances in the blockout at walking speed with the gameplay camera. Keep a direct sightline from the fork to the broken deck. Frame the optional trail with two leaning trunks. Try a large fern unfurling in the clearing to reveal the river view. Use an already open fern in reduced motion. No reward or assignment is needed to enjoy the view.

- **Foreground** uses broad, low leaves and soft silhouettes. Keep the walking lane clear. Check camera collision at the fork and both bridge ends.
- **Middle distance** carries the strongest contrast around the keeper, uncovered planks and broken edge. Repeat a band symbol on the cloth cover and the board. Give every interactive object a shape cue and a verb.
- **Background** uses quiet blue-green canopy masses with less texture and contrast. Let the sky reflect in a narrow ribbon on the water. Avoid moving highlights that compete with the board.
- **Before and after** use the same piers and rails. Two deck patterns span the same gap. The first plan has two sections of three broad boards. The second has three sections of four narrower boards. Countable planks must match the chosen plan. Use a single stable walking surface after repair. Test both plans without relying on animation to switch collision.

### Ground and vegetation

Shape the two paths as worn ground. Keep a quiet center and vary the edges with short grass, exposed soil and roots. Sink rounded stones into the bank and let moss follow the damp side. A root that looks like a step across the lane invites a jump. Keep that shape outside the walkable strip.

Build a tree from a tapered trunk, a few forked branches and overlapping lobes of foliage. Leave windows between trunks. Alternate the lean and spacing to lead the eye round the bend. Group ferns by height, then break a group with a bare patch or low rock. Use a few coral and cream flowers near a turn. Keep the keeper's apron the clearest red shape at the crossing. In shade, check that leaves stay distinct from Zuppi's back and tail.

### River and bridge

![Sunset study. The keeper stands to one side of a continuous deck. A stitched arch appears on the backpack.](art/concepts-v1/forest-sunset.png)

*Use the change in silhouette and the patch.* Keep the same time of day for the actual comparison. From the fork, show water between two different timber edges. Give broken ends an irregular outline. Retain the same posts after the repair so children can see what they changed. Let spacing between groups read more strongly than seams within each group. Keep decorative boards outside the repaired span.

Use a broad turquoise current, cooler at the deep edge, with short pale strokes downstream of rocks. Try an opaque surface first. Test any transparent layer against overdraw on the phone. Keep a still color boundary at the bank and beneath the gap when highlights are off. Avoid bright travelling stripes that resemble a walkway. Keep the collision boundary independent of waves, reeds and foam.

## Color and lighting

Use a warm, broad key light with cool, soft shadows. Keep faces readable under the canopy. Bake static lighting where appropriate, and test the transition of a moving avatar from sun to shade. Use matte surfaces and light edge wear on timber. Reserve the strongest gold for Zuppi, actionable choices and the small patch.

Start with three large areas of light. A shaded foreground frames the child, a warm opening catches the keeper and the far bank recedes toward blue. Keep contact shadows under shoes, paws and posts. Break sunlight into a few broad patches. Avoid narrow bands moving across eyes or labels. Check a still in grayscale before grading. If the near and far deck overlap, change their visible shapes first. Fog cannot separate two edges that occupy the same pixels.

Grade the distant canopy more gently than the playable bank. Check sky and pale wood for lost highlights and hair for lost detail. Compare the same exposure across all outfits and skin tones. Leave room for the gold wings against sunlit ground. Try haze or shafts only after the ordinary Mobile view works without them.

| Swatch | Hex | Role |
| --- | --- | --- |
| Pine ink | `#173B3C` | Dark type, bands around the planks |
| Parchment | `#FFF4D8` | Solid board surface, light text on teal |
| River teal | `#1F605D` | Primary button, starting point for Zuppi's back |
| Seed gold | `#FFBD57` | Wings and selected action |
| Mist | `#CEE8CF` | Quiet panel, distant foliage highlight |
| Clay | `#8D4439` | Keeper's apron, occasional sign backing |

Calculated contrast on flat colors is 11.11:1 for ink on parchment, 6.64:1 for parchment on teal and 7.33:1 for ink on gold. Check actual screenshots after lighting, scaling and compositing. Pair color with shape, outlines and text. Keep labels off busy scenery.

## Interface, type and icons

![Work board study. Two bundles each contain three visible planks. Six has a raised selection border.](art/concepts-v1/bridge-board.png)

Use the rhythm of an illustrated work surface. A quiet parchment center holds the question, groups and numbers. Put grain on the frame and keep it behind the margins. Let Zuppi point from outside the counting area. At maximum text size, give up the decorative figure before losing a plank, label or action.

- Use a rounded, open sans serif. Compare 1, 4, 6, 7 and 12 in the actual buttons. Prefer sentence case, a strong question, medium-weight verbs and generous line spacing. Test Azerbaijani characters such as Ə, ə, İ and ı and intact Hangul syllables in any proposed fallback. Review font rights and language coverage before adoption.
- Use one solid silhouette per icon with a short verb. Keep back arrows, the speaker and pause bars consistent between screens. Distinguish pressed, selected and unavailable states by outline and shape. A gold 6 means selected. Only **Check** can report an answer result.
- Use the [UX fit checks](UX_SPECIFICATION.md#fit-and-playtest-checks) for targets, edge spacing and reflow. Confirm both plans at 100%, 125% and 150%, with larger controls and muted audio. Keep **Hint**, **Show me** and an exit within reach.

## Architecture, interiors and weather

*Future settings.* Borrow materials and motifs for the forest. The village, room, changing weather and bedtime belong to [later design](GDD.md#the-explorers-home).

![The village clock and golden seed wings above a curved timber roof.](art/concepts-v1/village.png)

Give each place one recognizable landmark. Let a child find the clock by its wings above the roofs and recognize it through the bedroom window. Repeat curved beams, painted teal joinery and rounded stone footings at different scales. Keep doorways distinct from painted trim. In the forest, the shape of a post cap or a rope binding can suggest the same craft.

![Daylight home. A seed bed, a desk with a model bridge and a quilt beneath a round window.](art/concepts-v1/home-day.png)

Leave open floor between the two beds. At child height the desk holds the story of an adventure. At Zuppi's height a moss cushion fits the curl of a tail. Repeat the three seed marks quietly in the quilt or shutters. A stitch on the explorer's backpack can carry this warmth into the first forest.

![Rainy home. Amber lamps pick out the bridge and backpack against the cool window.](art/concepts-v1/home-rain.png)

Keep the same furniture and paths through changes in light. Pool warm light round the desk and use cool reflections near the window. Suggest rain with a few streaks on the glass. In a still version keep the blue outside and warm pools inside. In the forest, try a slow sway at the tips of a few branches. Keep silhouettes steady near choices. No flashes, abrupt exposure changes or required moving cues.

## Visual acceptance

| Review | Pass condition |
| --- | --- |
| First impression | At phone size without prompts, point out the keeper, the gap and the other trail in one frame. Record each miss separately. Check again in grayscale and reduced effects. |
| Walking | Walk both routes, turn in shade and recenter by a trunk. No camera penetration, lost path, blocked interaction or companion crossing the backpack. |
| Characters | Both wings separate in rear and three-quarter views. The keeper's gesture, explorer's face and patch read in sun and shade. Check every available appearance option. |
| Repair | In a still, count 2 × 3 or 3 × 4 on the board and the corresponding repair. One patch remains clear with animation and sound off. Check once M05 and M06 are playable. |
| Delivery | Attach [matched captures and device evidence](GRAPHICS_ROADMAP.md#visual-review-workflow). Record untested states and regressions. A concept or Editor still cannot establish touch comfort, child comprehension or phone performance. |

## Asset workflow and review

Follow the [Blender and Unity pipeline](ASSET_PIPELINE.md) for source layout, trial exports, budgets and sign-off. These starting sizes are experiments.

1. Start with a simple blockout using one Unity unit per metre. Use a child approximately 1.3 m tall as a provisional scale reference. Walk the loop, test camera framing and place the board where the interaction and keeper zones stay distinct.
2. After concept review, make aligned front, side and rear drawings and a low-detail test mesh. In Blender keep feet at ground level, pivots at contact points and scale applied before rigging. Export one test character and one modular prop first. Check scale, facing, normals, rig deformation and animation in Unity before batch export.
3. Keep editable sources outside Unity's imported assets. Name exports by subject and part, for example `Zuppi_Body.fbx` and `Bridge_Deck_TwoBundles.fbx`. Preserve import metadata and references on updates. Reuse trunk, fern, pier and rail modules. Keep interaction volumes separate from visible meshes.
4. Start with shared opaque URP materials, packed texture atlases and simple collision. Trial a 1024 px character texture set and 512 px shared prop atlas. Make lower-detail foliage first. Measure frame time, memory, overdraw and visible seams on the target phone before increasing complexity.
5. Review stills from the trailhead, behind the child in shade, beside the keeper and at both completed decks. Compare small, grayscale and reduced-effects views. Verify readability, scale and silhouette before commissioning final art.

### Provenance

The [rights review](RIGHTS_REVIEW.md) of 26 December 2026 lists what must change before a store release.

| Asset | Source and method | Usage status |
| --- | --- | --- |
| [Eleven visual studies](VISUAL_DIRECTION.md#sources-and-use) | Built-in OpenAI image generator, 2026-12-24. The gallery records each source image and variation | Internal concept references. Forest A is the preferred direction. Production assets and rights still need review |
| [Zuppi seed glider v1](art/zuppi-seed-glider-v1.png) | Generated for this project on 2026-12-23 using the built-in OpenAI image generator from the text below. No reference asset supplied | Internal prototype under the applicable generation service terms. No third-party asset license supplied. Originality, rights and art-direction review pending before shipping |
| [Forest blockout](../game/Assets/Zuppi/Blockout/) and [scene](../game/Assets/Scenes/EnchantedForest.unity) | Created for Zuppi with Codex in the Unity Editor on 2026-12-23. Original rounded meshes, tapered trunks, curved trail meshes, shared URP swatches and Unity cubes form the editable scene and prefabs. The companion follows Concept A | Internal scale and movement study. Unity built-ins and URP are subject to their Unity terms. No external art imported. Character and rights review pending before distribution |
| [Broken deck edges](art/reviews/v02/README.md) | Codex created [near](../game/Assets/Zuppi/Blockout/Near%20fracture.asset) and [far](../game/Assets/Zuppi/Blockout/Far%20fracture.asset) meshes in Unity on 2026-12-24 for Zuppi. Irregular profiles replace two cubes and reuse the Cedar material. The review contains original Unity captures | Internal blockout under the same Unity terms. No external source or additional attribution. Design, device and rights review pending before distribution |
| [Forest HUD](../game/Assets/Scenes/EnchantedForest.unity) | Unity 6000.7.1f1 built-in Knob and UISprite resources, tinted in the scene. Codex added the focus corners, message card and settings on 2026-12-24 using the same resources, UI rectangles and outlines | Editor prototype under Unity's applicable terms |
| [Andika Bold](../art/source/Interface/ASSET.md#font) | SIL International's font, copyright 2004–2022, downloaded from [Google Fonts' repository](https://github.com/google/fonts/tree/main/ofl/andika) on 2026-12-26 and not changed. Used for every label, so the Editor and phones show the same letters | SIL Open Font License 1.1, with the [license](../game/Assets/Zuppi/Art/Interface/Font/Andika-OFL.txt) beside the font. The creator chose it from [three options](art/font-options.png) on 2026-12-26. Show the license on a legal notices page before a store release |
| [Explorer picker](../game/Assets/Zuppi/Blockout/ExplorerPicker.prefab), [explorer](../game/Assets/Zuppi/Blockout/TrailExplorer.prefab), [glider](../game/Assets/Zuppi/Blockout/Zuppi.prefab) and [palette](../game/Assets/Zuppi/Blockout/Palette/) | On 2026-12-24 Codex used the project's pebble mesh and URP materials in Unity to add hair shapes, facial details, jacket buttons and color choices. The option pictures use the same built-in UI resources as the HUD. The [preview](art/explorer-picker-prototype.png) is an offscreen Unity Play Mode capture at 1280 × 720 | Internal prototype under the same Unity terms as the blockout and HUD. No external artwork added. Review character designs, visibility across skin tones and asset rights before release |
| [Characters](../art/source/Characters/) and [forest kit](../art/source/Forest/Kit/ASSET.md) | On 2026-12-24 Codex generated turnarounds and textures with the built-in OpenAI image generator and modeled the three characters in Blender. Claude Code adjusted the explorer's idle, modeled the forest kit and assembled the Unity scene and shaders. Each folder has an asset record | Look approved by the creator for the prototype. Rights, attribution and store release review pending |
| [Interface pictures](../game/Assets/Zuppi/Art/Interface/) and [sources](../art/source/Interface/ASSET.md) | On 2026-12-24 Claude Code drew the work board, planks, tie, outline and bridge patch with a script and rendered the hair, coat and Zuppi pictures from the project's models. The wood reuses the forest kit's timber texture | Prototype. Creator review, rights and release review pending |
| [Walking ring](art/tap-to-walk.png) | On 2026-12-25 Claude Code made a flat ring mesh and its [shader](../game/Assets/Zuppi/Art/Forest/Shaders/Marker.shader) in Unity with [BuildGuide](../game/Assets/Zuppi/Editor/BuildGuide.cs). No outside source | Prototype. The creator's look, rights and release review pending |
| [Forest sounds and tune](../art/source/Sound/ASSET.md) | On 2026-12-24 Claude Code prepared public-domain National Park Service recordings and CC0 sounds from Kenney, and composed a tune played on CC0 harp notes from Versilian Studios. On 2026-12-26 CC0 footsteps by Fantozzi and PMarcy replaced Kenney's | Prototype. Settings credits all five makers on the Sound tab. The creator approved how they sound in the Editor and on the phone on 2026-12-24, and chose the new footsteps from samples on 2026-12-26. Rights and release review pending |
| [Treasure trail props and patch](../art/source/Forest/Trail/ASSET.md) | On 2026-12-26 Codex generated a prop sheet with the built-in OpenAI image generator, modeled 18 pieces in Blender from it and drew the second patch with a script. They reuse the forest kit's textures. Claude Code placed them in Unity | Prototype. [Creator review](art/reviews/v05/README.md), rights and release review pending |
| [Board voice](../art/source/Voice/ASSET.md) | On 2026-12-24 Claude Code generated ten lines with Amazon Polly's Amy voice in the creator's AWS account, and five button prompts and 14 clue lines on 2026-12-26 | Prototype computer voice, chosen by the creator. Educator wording review, rights and release review pending |

For every new source record its path, creator or provider, source link where applicable, license and required attribution, changes and approval status. This includes fonts and audio. Keep unreviewed or unlicensed assets out of builds.

<details>
<summary>Concept generation prompt</summary>

Design a single original companion creature called Zuppi for a children's 3D forest adventure. Wide landscape character concept study on a seamless pale warm parchment background. One large full-body three-quarter front view at left, smaller matching side and back full-body views spaced to the right, with generous clear margins. Show the same creature in all views. A small pear-shaped seed glider with a velvety deep peacock-teal back, pale cream heart-shaped face and belly, two tiny feet, short mitten-like forepaws, and two broad asymmetrical golden maple seed wings growing from the crown, one upright and one sweeping to the side. A single thick curled fern tail. Big warm dark brown eyes, a subtle smile and a curious slight forward tilt. Give it three small cream seed spots on its back. Soft sculpted shapes, tactile short velvet, matte surfaces, gentle warm key light and soft contact shadows, polished stylized 3D animated-film concept render. A clear, distinctive silhouette from behind at mobile scale. No clothes, props, other characters, lettering, logos, captions, borders or scenery.

</details>

**History** · 0.6 adds illustrated direction, visual checks and the production workflow. 0.5 records the preferred forest direction and the concept gallery. 0.4 recorded the explorer picker and character changes. 0.3 recorded the interaction and settings UI sources. 0.2 recorded the forest blockout and HUD sources. 0.1 introduced the seed glider study, bridge composition, palette and first import checks.
