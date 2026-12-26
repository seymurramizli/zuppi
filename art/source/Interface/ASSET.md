# Interface pictures · Bridge mission

**Status** — prototype, awaiting review. No build approval.
**Creator** — Claude Code for Zuppi, 24 December 2026.

[build_interface.py](build_interface.py) draws the [sprites](sprites/) with Pillow and NumPy: the work board, one plank, the tie, the highlight outline and the bridge patch. The wood comes from the [forest kit](../Forest/Kit/ASSET.md) timber texture. The board follows the [work board study](../../../docs/art/concepts-v1/bridge-board.png). No outside artwork was used. Confirm rights and credits before distribution.

Copy the sprites to `game/Assets/Zuppi/Art/Interface/`, then run **Zuppi → Rebuild bridge mission** in Unity. That step also renders the Zuppi picture from the companion model.

## Font

**Status** — chosen by the creator on 26 December 2026 from [three options](../../../docs/art/font-options.png). Prototype only, no store release approval.

Every label uses **Andika Bold** by SIL International, a font designed for people learning to read. It was downloaded on 26 December 2026 from [Google Fonts' repository](https://github.com/google/fonts/tree/main/ofl/andika).

- **License** — SIL Open Font License 1.1, copyright 2004–2022 SIL International. The [license](../../../game/Assets/Zuppi/Art/Interface/Font/Andika-OFL.txt) sits beside the font. A legal notices page must show it before a store release.
- **Changes** — none. "Andika" and "SIL" are reserved names, so a changed or trimmed copy would need another name.
- **In Unity** — **Zuppi → Rebuild font** gives it to every label without extra thickening. Lines sit closer than the font's own spacing, so long messages fit at 150%.
- **Letters** — it covers English and Azerbaijani, not Hangul. Korean will need a second font.
