# Forest sounds and tune · Bridge mission

**Status** — prototype. The creator found the recorded sounds natural on 24 December 2026. They also sounded good on the Galaxy S25 FE's speaker and headphones. No release approval.
**Prepared by** — Claude Code for Zuppi, 24 December 2026.

The creator found the first version, calculated from scratch, too artificial. It was removed. Every sound now starts from a recording of something real. [sources.tsv](sources.tsv) lists the exact address and checksum of each one.

| Sound | Recording | Creator | License |
| --- | --- | --- | --- |
| `River` | [Stream on the Black Canyon Trail](https://www.nps.gov/romo/learn/photosmultimedia/sounds-ambient-soundscapes.htm), Rocky Mountain National Park | National Park Service | Public domain |
| `ForestAir` | [Dawn on the Sun Valley Trail](https://www.nps.gov/romo/learn/photosmultimedia/sounds-ambient-soundscapes.htm), same park | National Park Service | Public domain |
| `Bird…` | Hermit thrush, fox sparrow and song sparrow from the same [sound library](https://www.nps.gov/romo/learn/photosmultimedia/soundlibrary.htm) | National Park Service | Public domain |
| `StepTrail…`, `StepBoards…`, `Plank…` | Impact Sounds, from a [GitHub copy](https://github.com/Boyquotes/kenney-impact-sounds-for-godot) | Kenney | CC0 |
| `PlanksUncovered` | The same planks with cloth from RPG Audio, from a [GitHub copy](https://github.com/Boyquotes/kenney-rpg-audio-for-godot) | Kenney | CC0 |
| `HarpTune` | Folk harp notes from the [Versilian Community Sample Library](https://github.com/sgossner/VCSL) | Versilian Studios | CC0 |

**Credit** — The [park's sound library](https://www.nps.gov/romo/learn/photosmultimedia/soundlibrary.htm) says its recordings “are in the public domain and may be downloaded and used without limitation” and asks for credit to the National Park Service. Jacob Job, a researcher with Colorado State University and the park service, recorded them. CC0 needs no credit, but naming Kenney and Versilian Studios is courteous. The bottom of **Settings, Sound** names all three organizations.

**Changes** — [make_sounds.py](make_sounds.py) cuts out clean moments, removes rumble, blends the loops and evens the loudness. It also lifts the part of each step and knock that a phone speaker can play. The 87-second harp tune was composed for Zuppi by Claude Code. The script plays it on the recorded notes with a little room echo.

**Checked on 26 December 2026** — Both cloth sounds are identical to the files in [Kenney's own upload](https://opengameart.org/content/50-rpg-sound-effects), whose license file says CC0. The harp library's license file is CC0.

**Open question** — The steps and planks came from a copy of Impact Sounds that states CC0. Kenney's site refuses automated downloads. Before release, download the [original](https://kenney.nl/assets/impact-sounds) in a browser and compare it with [sources.tsv](sources.tsv).

Run `python3 art/source/Sound/make_sounds.py <download folder>` to download, check and prepare the sounds. It needs FFmpeg, oggenc, NumPy and SciPy, and downloads about 160 MB. Then run **Zuppi → Rebuild sounds** in Unity.
