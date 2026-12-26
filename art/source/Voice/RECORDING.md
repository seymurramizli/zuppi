# Recording the voice

**Status** — optional. The prototype uses a [computer voice](ASSET.md), and a person's recording can replace any line. An educator should approve the wording before a final voice is recorded.

Record each line as its own file, with exactly the name below. WAV is best. MP3 and OGG also work.

| File name | Say |
| --- | --- |
| `choose-plan` | Pick a plan for the bridge. |
| `count` | How many planks are there altogether? Count all the planks. |
| `other-bundles` | Keep counting from one bundle to the next. |
| `same-number` | Point to each plank as you count. |
| `one-bundle-two-bundles` | This bundle has three planks. |
| `one-bundle-three-bundles` | This bundle has four planks. |
| `add-two-bundles` | What's three plus three? |
| `add-three-bundles` | What's four plus four plus four? |
| `answer-two-bundles` | Three and three make six. |
| `answer-three-bundles` | Four and four and four make twelve. |
| `tap-number` | Tap a number. |
| `tap-hint` | For a clue, tap Hint. |
| `tap-show-me` | To see the answer, tap Show me. |
| `tap-check` | Tap Check to see if you're right. |
| `tap-build` | Tap Build to fix the bridge. |
| `clue-read` | Read the clue. To hear it, tap Listen. |
| `clue-found` | You found the next clue! |
| `clue-missed` | Not this one. Look at the big word. |
| `clue-hinted` | The big words can help you. |
| `clue-shown` | Follow Zuppi to the gold ring. |
| `clue-round-door` | Open the round door with a bird on top. |
| `clue-river-turtle` | Look behind the turtle stone by the river. |
| `clue-tall-mushrooms` | Dig in the leaves between two tall mushrooms. |
| `clue-river-frog` | Find a stone shaped like a frog. It likes to sit by the river. |
| `clue-square-door` | Go back to the little doors. Knock on the square one. |
| `clue-old-stump` | The treasure is not by the mushrooms. Dig next to the old stump. |
| `clue-night-light` | This door is round. At night, its light shows the way. |
| `clue-shady-turtle` | Find a turtle far from the river. A tree bends over its shell. |
| `clue-bees-love` | Bees love this place. Dig where the flowers grow. |

- Use a quiet room with curtains or soft furniture. Hold the phone about a hand's length from your mouth, slightly to one side.
- Speak warmly and a little slower than usual, as if a child is sitting next to you. Leave half a second of quiet at each end.
- Run `python3 art/source/Voice/make_voice.py <folder of recordings>` to trim and level the files and put them in `game/Assets/Zuppi/Voice/`. Then run **Zuppi → Rebuild sounds** in Unity. The Console names any line that is missing and any file name it does not recognize.

**Listen** appears on the board and clue card only for lines that have a recording, and the **Voice** level and **Read aloud** appear in Settings once there is at least one. If the words on the board or in a clue change, record that line again. Before anyone else records, agree in writing how their voice may be used.
