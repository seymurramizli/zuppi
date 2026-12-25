@AGENTS.md

# Claude Code in this repository

The shared rules live in `AGENTS.md`, which Codex reads too. Change project rules there. Keep only Claude Code's own workflow here. [game/CLAUDE.md](game/CLAUDE.md) covers Unity tests and phone builds. [art/CLAUDE.md](art/CLAUDE.md) covers images and 3D.

## Work with Codex

The creator chose Codex (`gpt-6.3-astra`, high reasoning) to make images and 3D models. Claude Code writes the briefs, integrates the results and tests them.

- **Art** — Codex makes new or changed concepts, character sheets, textures and Blender models. See [art/CLAUDE.md](art/CLAUDE.md).
- **If Codex is unavailable or at its usage limit**, say so and let the creator choose whether to wait. Don't quietly do its part yourself.

## Review your own work

Codex reviews are no longer a routine step. They were slow and used up the limit needed for art. Run one only when the creator asks.

Before calling a significant change to code, saves, learning or the scene done, reread the full diff looking for bugs and run the relevant tests. For saves, check interruptions, failed writes and repeated taps. This doesn't replace the human educator, Korean, accessibility or rights reviews.
