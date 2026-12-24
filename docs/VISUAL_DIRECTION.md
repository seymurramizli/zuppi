# Zuppi · A world worth coming home to

**Visual review · 24 December 2026**

The creator chose **A, the warm cinematic forest**, and especially loved the **explorer's home** in daylight and on a rainy night. Keep the thrill of finding a new path and the comfort of returning somewhere familiar. Zuppi should feel like a friend who was there for both.

These eleven images are generated concept studies. For the actual Unity prototype, see the [current picker capture](art/explorer-picker-prototype.png) and [play instructions](README.md#play-the-forest-prototype).

## The invitation to explore

![Forest A. The child and Zuppi face a sunlit broken bridge and a shady side trail under arching trees.](art/concepts-v1/forest-a.png)

**Start here for gameplay.** Even with the interface hidden, a child can see someone to meet, a problem to solve and another path to take just because it looks interesting. Give that second path as much care as the mission route.

- Frame the world from just behind the child. Leave room to see the backpack, Zuppi's two golden seed wings and the path between them. Keep the companion's silhouette distinct as the camera turns.
- Group the trees into broad, rounded shapes. Let the foreground leaves frame a quiet walking lane. Use warm patches of sunlight, cool shade and softer distant color to separate the keeper and the gap from the valley.
- Put small details where the player looks closely. A worn plank edge, a stitched patch and Zuppi's curled tail do more here than another layer of moving effects. Keep essential cues readable with motion and effects reduced.

## The feeling of coming home

![The explorer's room in daylight. The village clock is visible through a round window above the quilt. A tiny seed bed sits beside the wardrobe.](art/concepts-v1/home-day.png)

The room belongs to two explorers. The child has a window seat and a red quilt. Zuppi has a wooden seed pod and a mossy cushion. The winged clock tower outside connects this small room to the [village square](art/concepts-v1/village.png).

![Rain streaks the round window. Zuppi sleeps beside the wardrobe. Lamplight falls on the bridge model and the child's backpack.](art/concepts-v1/home-rain.png)

The same landmarks still work at night. Cool rain on the glass makes the amber light inside feel warmer. The bridge on the desk and the patch on the bag quietly recall a day spent helping someone.

**Ideas for later discussion.** The desk could collect souvenirs and the map could reveal places the child has visited. A child could choose to put Zuppi to bed and end the session peacefully. Home decoration, weather and bedtime routines remain ideas for the future. Keep stopping and resuming easy anywhere.

## The first adventure

![The repaired bridge at sunset. The keeper waves beside the open path and a bridge patch appears on the backpack.](art/concepts-v1/forest-sunset.png)

**Compare this view with A.** The keeper steps aside, the gap becomes a route and the player can imagine crossing it. That change should read just as clearly in daylight, with no animation or sound. Sunset is a lighting study. The [mission](GDD.md#repair-the-bridge-walkthrough) works at the child's pace.

| Open the study | What to carry forward |
| --- | --- |
| [Explorer wardrobe](art/concepts-v1/wardrobe.png) | See the result of each choice on the child immediately. Keep Zuppi close. The pictured explorer is one possible appearance. |
| [Bridge work board](art/concepts-v1/bridge-board.png) | Two bundles of three, with every plank visible. Zuppi points without covering the wood. The highlighted 6 shows a selection before checking. Follow the [UX specification](UX_SPECIFICATION.md#the-work-board) for controls and feedback. |
| [Zuppi Village](art/concepts-v1/village.png) | The brass seed wings on the clock tower let a child recognize the square from a distance. |
| [Knowledge Castle](art/concepts-v1/knowledge-castle.png) | The owl, open atlas and paper birds invite a closer look. The staircase gives another way to explore. |
| [Korean Village](art/concepts-v1/korean-village.png) | A winding lane, open courtyard and neighbor with persimmons suggest a reason to meet someone. Seek cultural and language review before developing this setting for release. |

Two earlier studies preserve the alternatives we considered. [B, hand-painted fantasy](art/concepts-v1/forest-b.png) explored stronger color and graphic water ripples. [C, tactile storybook](art/concepts-v1/forest-c.png) explored felt, stitching and carved wood. Use A as the reference when the styles differ.

## Where to resume

The [MVP backlog](MVP_BACKLOG.md) tracks implementation. The first milestone stays in the Enchanted Forest. The home and other destinations guide the mood without expanding that milestone.

For the next **graphics session**, open the [approved forest review](art/reviews/v03/README.md) beside A and the [mission views](art/reviews/v04/README.md) beside the [work board study](art/concepts-v1/bridge-board.png). The picker's pictures match the current models. The creator chose to keep the walking controls as they are. Keep the center of the trail quiet and preserve the camera, collision and interaction zones. Follow the [visual review workflow](GRAPHICS_ROADMAP.md#visual-review-workflow) and walk both branches in both directions.

Use the [art bible](ART_BIBLE.md#asset-workflow-and-review) for asset tests. Measure the new forest on the Galaxy S25 FE before adding more detail. The images establish no performance results. Check the real mobile renderer and reduced effects before judging the result.

## Sources and use

All eleven [original PNGs](art/concepts-v1/) were generated for Zuppi on 2026-12-24 with the built-in OpenAI image generator and copied here unchanged under descriptive names. The descriptions above summarize the creative briefs. The source chain is local to this project.

| Output | Reference inputs |
| --- | --- |
| Forest A | [Seed glider study](art/zuppi-seed-glider-v1.png) and [Unity explorer picker](art/explorer-picker-prototype.png) |
| Forest B and C | Forest A, restyled separately |
| Village, daylight home, wardrobe, work board, castle, Korean village and sunset crossing | Forest A and the seed glider study |
| Rainy home | Daylight home and the seed glider study |

Internal visual development under the applicable generation service terms. No external reference art or separate third-party license was supplied for this set. See the [original inputs and terms](ART_BIBLE.md#provenance). Review originality, rights and any attribution obligations before distribution. Keep these studies outside Unity builds.
