# Art bible

**Draft 0.5 · Enchanted Forest · Visual development**

Use the [visual direction and concept gallery](VISUAL_DIRECTION.md) for the preferred mood and framing. Compare [forest A](art/concepts-v1/forest-a.png) with the [repaired crossing](art/concepts-v1/forest-sunset.png). Use the rules below for scale, accessibility and countable objects. For example, the illustrated deck suggests a finished crossing. The actual repair must show the exact number of new planks from the chosen plan.

The trailhead should read in a glance. A pale path curves toward a gap in a sunlit bridge. Beyond it, a small delivery basket waits. A darker trail loops past waist-high ferns and a tied stack of planks. Zuppi's two seed wings catch the light just above the child's elbow. These three shapes tell the player where to go, what needs help and who is coming with them.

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

## Player, keeper and reward

- **Child.** Aim for friendly proportions around four heads tall. Use soft elbows, a clear hand silhouette, sturdy shoes and a small rounded backpack. Test distinct hair shapes, skin tones and interchangeable clothing in shade and sunlight. Keep all combinations available without gender labels. Verify that each hairstyle clears the camera and every outfit fits the same rig.
- **Keeper.** Try a river otter with a low, wide stance and a brick-red canvas apron. A broad paddle tail contrasts with Zuppi's tight curl. Have the keeper face the gap before the repair and the player during conversation. Keep the walkway free.
- **Patch.** Sew a gold arch over a dark river stripe onto the backpack. Show the same motif enlarged beside the keeper's thanks. The arch and stitched edge must remain legible in monochrome. Reserve that spot on every outfit.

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

The diagram shows connections. The first blockout should set distances using the real movement speed and camera. Keep a direct sightline from the fork to the broken deck. Frame the optional trail with two leaning trunks. A large fern unfurling in the clearing reveals the river view. Use an already open fern in reduced motion. No reward or assignment is needed to enjoy the view.

- **Foreground** uses broad, low leaves and soft silhouettes. Keep the walking lane clear. Check camera collision at the fork and both bridge ends.
- **Middle distance** carries the strongest contrast around the keeper, uncovered planks and broken edge. Repeat a band symbol on the cloth cover and the board. Give every interactive object a shape cue and a verb.
- **Background** uses quiet blue-green canopy masses with less texture and contrast. Let the sky reflect in a narrow ribbon on the water. Avoid moving highlights that compete with the board.
- **Before and after** use the same piers and rails. Two deck patterns span the same gap. The first plan has two sections of three broad boards. The second has three sections of four narrower boards. Countable planks must match the chosen plan. Use a single stable walking surface after repair. Test both plans without relying on animation to switch collision.

## Color and lighting

Use a warm, broad key light with cool, soft shadows. Keep faces readable under the canopy. Bake static lighting where appropriate, and test the transition of a moving avatar from sun to shade. Use matte surfaces and light edge wear on timber. Reserve the strongest gold for Zuppi, actionable choices and the small patch.

| Swatch | Hex | Role |
| --- | --- | --- |
| Pine ink | `#173B3C` | Dark type, bands around the planks |
| Parchment | `#FFF4D8` | Solid board surface, light text on teal |
| River teal | `#1F605D` | Primary button, starting point for Zuppi's back |
| Seed gold | `#FFBD57` | Wings and selected action |
| Mist | `#CEE8CF` | Quiet panel, distant foliage highlight |
| Clay | `#8D4439` | Keeper's apron, occasional sign backing |

Calculated contrast on flat colors is 11.11:1 for ink on parchment, 6.64:1 for parchment on teal and 7.33:1 for ink on gold. Check actual screenshots after lighting, scaling and compositing. Pair color with shape, outlines and text. Keep labels off busy scenery.

## Asset workflow and review

1. Start with a simple blockout using one Unity unit per metre. Use a child approximately 1.3 m tall as a provisional scale reference. Walk the loop, test camera framing and place the board where the interaction and keeper zones stay distinct.
2. After concept review, make aligned front, side and rear drawings and a low-detail test mesh. In Blender keep feet at ground level, pivots at contact points and scale applied before rigging. Export one test character and one modular prop first. Check scale, facing, normals, rig deformation and animation in Unity before batch export.
3. Keep editable sources outside Unity's imported assets. Name exports by subject and part, for example `Zuppi_Body.fbx` and `Bridge_Deck_TwoBundles.fbx`. Preserve import metadata and references on updates. Reuse trunk, fern, pier and rail modules. Keep interaction volumes separate from visible meshes.
4. Start with shared opaque URP materials, packed texture atlases and simple collision. Trial a 1024 px character texture set and 512 px shared prop atlas. Make lower-detail foliage first. Measure frame time, memory, overdraw and visible seams on the target phone before increasing complexity.
5. Review stills from the trailhead, behind the child in shade, beside the keeper and at both completed decks. Compare small, grayscale and reduced-effects views. Verify readability, scale and silhouette before commissioning final art.

### Provenance

| Asset | Source and method | Usage status |
| --- | --- | --- |
| [Eleven visual studies](VISUAL_DIRECTION.md#sources-and-use) | Built-in OpenAI image generator, 2026-12-24. The gallery records each source image and variation | Internal concept references. Forest A is the preferred direction. Production assets and rights still need review |
| [Zuppi seed glider v1](art/zuppi-seed-glider-v1.png) | Generated for this project on 2026-12-23 using the built-in OpenAI image generator from the text below. No reference asset supplied | Internal prototype under the applicable generation service terms. No third-party asset license supplied. Originality, rights and art-direction review pending before shipping |
| [Forest blockout](../game/Assets/Zuppi/Blockout/) and [scene](../game/Assets/Scenes/EnchantedForest.unity) | Created for Zuppi with Codex in the Unity Editor on 2026-12-23. Original rounded meshes, tapered trunks, curved trail meshes, shared URP swatches and Unity cubes form the editable scene and prefabs. The companion follows Concept A | Internal scale and movement study. Unity built-ins and URP are subject to their Unity terms. No external art imported. Character and rights review pending before distribution |
| [Forest HUD](../game/Assets/Scenes/EnchantedForest.unity) | Unity 6000.7.1f1 built-in LegacyRuntime font, Knob and UISprite resources, tinted in the scene. Codex added the focus corners, message card and settings on 2026-12-24 using the same resources, UI rectangles and outlines | Editor prototype under Unity's applicable terms. No separate font or sprite files distributed. Review the production UI assets before release |
| [Explorer picker](../game/Assets/Zuppi/Blockout/ExplorerPicker.prefab), [explorer](../game/Assets/Zuppi/Blockout/TrailExplorer.prefab), [glider](../game/Assets/Zuppi/Blockout/Zuppi.prefab) and [palette](../game/Assets/Zuppi/Blockout/Palette/) | On 2026-12-24 Codex used the project's pebble mesh and URP materials in Unity to add hair shapes, facial details, jacket buttons and color choices. The option pictures use the same built-in UI resources as the HUD. The [preview](art/explorer-picker-prototype.png) is an offscreen Unity Play Mode capture at 1280 × 720 | Internal prototype under the same Unity terms as the blockout and HUD. No external artwork added. Review character designs, visibility across skin tones and asset rights before release |

For every new source record its path, creator or provider, source link where applicable, license and required attribution, changes and approval status. This includes fonts and audio. Keep unreviewed or unlicensed assets out of builds.

<details>
<summary>Concept generation prompt</summary>

Design a single original companion creature called Zuppi for a children's 3D forest adventure. Wide landscape character concept study on a seamless pale warm parchment background. One large full-body three-quarter front view at left, smaller matching side and back full-body views spaced to the right, with generous clear margins. Show the same creature in all views. A small pear-shaped seed glider with a velvety deep peacock-teal back, pale cream heart-shaped face and belly, two tiny feet, short mitten-like forepaws, and two broad asymmetrical golden maple seed wings growing from the crown, one upright and one sweeping to the side. A single thick curled fern tail. Big warm dark brown eyes, a subtle smile and a curious slight forward tilt. Give it three small cream seed spots on its back. Soft sculpted shapes, tactile short velvet, matte surfaces, gentle warm key light and soft contact shadows, polished stylized 3D animated-film concept render. A clear, distinctive silhouette from behind at mobile scale. No clothes, props, other characters, lettering, logos, captions, borders or scenery.

</details>

**History** · 0.5 records the preferred forest direction and the concept gallery. 0.4 recorded the explorer picker and character changes. 0.3 recorded the interaction and settings UI sources. 0.2 recorded the forest blockout and HUD sources. 0.1 introduced the seed glider study, bridge composition, palette and first import checks.
