# Art work with Claude Code

Codex makes the art. Claude Code writes the brief, checks the result, brings it into Unity and tests it. Follow the [asset pipeline](../docs/ASSET_PIPELINE.md) and [art bible](../docs/ART_BIBLE.md).

1. **Brief** — Name the [concept image](../docs/VISUAL_DIRECTION.md) to match, fixed traits, size in metres, needed animations, mobile limits and the one folder Codex may write to. Tell it to leave `game/`, `docs/` and Git alone.
2. **Run** — Run from the repository root, in the background. Give parallel jobs separate folders. Add `-i image.png` to attach a reference.

   ```sh
   codex exec -m gpt-6.3-astra -c model_reasoning_effort='"high"' -s workspace-write -o "$OUT/report.md" - < "$OUT/brief.md" > "$OUT/job.log" 2>&1
   ```

3. **Expect** — A build script that runs with `blender --background`, the `.blend`, FBX, textures, renders and an `ASSET.md`. Existing folders under [source/](source/) show the layout.
4. **Check** — Open the renders beside the concept yourself. Codex's report is not evidence that it matches. Send specific differences back for another round.
5. **Test** — Import into an isolated copy of the Unity project first. Check it from the walking camera at phone size, then show the creator before and after. See [game/CLAUDE.md](../game/CLAUDE.md).

The creator approves the look. Nothing here is approved for release. Credit the actual maker in `ASSET.md`, whether Codex, Claude Code or an outside source.

For sound, use real recordings with a clear license. The creator rejected synthesized effects as artificial. The board's computer voice is a separate, approved prototype choice.
