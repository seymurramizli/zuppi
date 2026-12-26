# Forest sounds and tune · Bridge mission

**Status** — prototype. The creator found the recorded sounds natural on 24 December 2026. They also sounded good on the Galaxy S25 FE's speaker and headphones. After longer play on 26 December, the creator said the footsteps sounded like knocking hard on wood, and chose the new ones from recorded samples. The creator accepted the new steps after trying them on the Galaxy S25 FE the same day. No release approval.
**Prepared by** — Claude Code for Zuppi, 24 December 2026.

The creator found the first version, calculated from scratch, too artificial. It was removed. Every sound now starts from a recording of something real. [sources.tsv](sources.tsv) lists the exact address and checksum of each one.

| Sound | Recording | Creator | License |
| --- | --- | --- | --- |
| `River` | [Stream on the Black Canyon Trail](https://www.nps.gov/romo/learn/photosmultimedia/sounds-ambient-soundscapes.htm), Rocky Mountain National Park | National Park Service | Public domain |
| `ForestAir` | [Dawn on the Sun Valley Trail](https://www.nps.gov/romo/learn/photosmultimedia/sounds-ambient-soundscapes.htm), same park | National Park Service | Public domain |
| `Bird…` | Hermit thrush, fox sparrow and song sparrow from the same [sound library](https://www.nps.gov/romo/learn/photosmultimedia/soundlibrary.htm) | National Park Service | Public domain |
| `StepTrail…` | The six sand steps in [Fantozzi's Footsteps](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone), originally from [Freesound](https://freesound.org/people/Fantozzi/packs/10338/) | Fantozzi | CC0 |
| `StepBoards…` | Eight steps from [Footsteps, wood deck, sneakers](https://freesound.org/s/399309/). The source is Freesound's high-quality MP3 preview, because the original needs an account | PMarcy | CC0 |
| `Plank…` | Impact Sounds, from a [GitHub copy](https://github.com/Boyquotes/kenney-impact-sounds-for-godot) | Kenney | CC0 |
| `PlanksUncovered` | The same planks with cloth from RPG Audio, from a [GitHub copy](https://github.com/Boyquotes/kenney-rpg-audio-for-godot) | Kenney | CC0 |
| `HarpTune` | Folk harp notes from the [Versilian Community Sample Library](https://github.com/sgossner/VCSL) | Versilian Studios | CC0 |

**Credit** — The [park's sound library](https://www.nps.gov/romo/learn/photosmultimedia/soundlibrary.htm) says its recordings “are in the public domain and may be downloaded and used without limitation” and asks for credit to the National Park Service. Jacob Job, a researcher with Colorado State University and the park service, recorded them. CC0 needs no credit, but naming the other makers is courteous. The bottom of **Settings, Sound** names all five.

**Changes** — [make_sounds.py](make_sounds.py) cuts out clean moments, removes rumble, blends the loops and evens the loudness. It also lifts the part of each plank's knock that a phone speaker can play. Footsteps keep their own soft start, and the game plays every second one more quietly. The first footsteps mixed in a knock on wood and landed about five times a second in a run, so they sounded like knocking. The 87-second harp tune was composed for Zuppi by Claude Code. The script plays it on the recorded notes with a little room echo.

**Checked on 26 December 2026** — Both cloth sounds are identical to the files in [Kenney's own upload](https://opengameart.org/content/50-rpg-sound-effects), whose license file says CC0. The harp library's license file is CC0.

The creator then downloaded the [original Impact Sounds](https://kenney.nl/assets/impact-sounds). All 20 files used at the time are identical to it, and its license file says CC0. The five planks are still in use. A [rights review](../../../docs/RIGHTS_REVIEW.md) cleared every sound in use then. The footsteps were replaced later that day, and their pages on OpenGameArt and Freesound say CC0.

Run `python3 art/source/Sound/make_sounds.py <download folder>` to download, check and prepare the sounds. It needs FFmpeg, oggenc, bsdtar, NumPy and SciPy, and downloads about 160 MB. Then run **Zuppi → Rebuild sounds** in Unity.
