@AGENTS.md

# Claude Code in this repository

The shared rules live in `AGENTS.md`, which Codex reads too. Change project rules there. Keep only Claude Code's own workflow here. [game/CLAUDE.md](game/CLAUDE.md) covers Unity tests and phone builds. [art/CLAUDE.md](art/CLAUDE.md) covers images and 3D.

## Work with Codex

The creator chose Codex (`gpt-6.3-astra`, high reasoning) to make images and 3D models and to review work. Claude Code writes the briefs, integrates the results and tests them.

- **Art** — Codex makes new or changed concepts, character sheets, textures and Blender models. See [art/CLAUDE.md](art/CLAUDE.md).
- **Review** — Before calling a significant change to code, saves, learning or the scene done, get a Codex review. Small fixes and documentation edits don't need one.
- **If Codex is unavailable or at its usage limit**, say so and let the creator choose whether to wait. Don't quietly do its part yourself.

Write the brief to a file outside the repository, then run in the background:

```sh
codex exec -m gpt-6.3-astra -c model_reasoning_effort='"high"' -s read-only -o "$OUT/review.md" - < "$OUT/brief.md" > "$OUT/review.log" 2>&1
```

A review brief states the intent, files in scope, what to look hardest for and the revision. Ask for traced findings with file and line, a trigger, a fix and a one-line verdict. Never ask for approval as such, and say that finding nothing is a valid result.

Check each finding against the code before acting on it. Report the ones you reject and why. Codex's opinion doesn't replace the human educator, Korean, accessibility or rights reviews.
