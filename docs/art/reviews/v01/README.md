# V01 · What can we see from the trailhead?

**24 December 2026 · Editor baseline · Phone checks open**

See the [follow-up review](../v02/README.md) for the new bridge edges, water and lighting.

| [Forest A](../../concepts-v1/forest-a.png) · concept | [Unity](normal-start.png) · current walking view |
| --- | --- |
| ![An angled break exposes blue water between timber edges.](../../concepts-v1/forest-a.png) | ![The fork is visible but the ends of the deck line up behind the explorer.](normal-start.png) |

**Two of three cues are visible in this review.** I can follow the optional left path and pick out the keeper to the right. The gap is difficult to identify. The two decks overlap in the view and the brightest rectangle belongs to the work board. By the [near bank](normal-keeper.png) the water clearly divides the decks. This is a visual inspection, with no child playtest or physical device measurement.

## One change at a time

| Before · fog starts at 11 m | Trial · fog starts at 20 m |
| --- | --- |
| ![Current light fog at the bridge.](normal-start.png) | ![Clearer keeper and brighter board with later fog.](trial-normal-start.png) |
| [Reduced effects before](reduced-start.png) | [Reduced effects trial](trial-reduced-start.png) |

**Keep the original for now.** Delaying linear fog made the keeper's face and apron easier to distinguish, but also strengthened the work board. The narrow strip of water still fails to explain the broken crossing in both settings. The trial changed only the fog start in memory for the paired renders. The end stayed at 49 m. No scene or renderer edit was saved.

**Next experiment.** Try a staggered, broken outline on the two visible timber ends. Leave a window of blue between them. Keep the same posts, walkable limits, keeper, interaction areas and camera. Compare start and fork at small size without prompts. Keep the change only if all three cues read and the break still makes sense at the bank. Walk both branches before accepting any change.

## Reproduce the views

Unity 6000.7.1f1, macOS Editor, [EnchantedForest](../../../../game/Assets/Scenes/EnchantedForest.unity) at Git revision `2a1e94f`. Codex captured these original PNGs in an isolated checkout with a temporary Play Mode test. They are unedited internal review images of the [prototype assets](../../../ART_BIBLE.md#provenance) under the same terms, with no new external assets or attribution. Review before distribution.

1. Use the default explorer, tap Explore and let the picker close. Compare the [Standalone PC control](pc-start.png) separately. Standalone excludes the Mobile tier in [QualitySettings](../../../../game/ProjectSettings/QualitySettings.asset). For these Editor previews the test temporarily assigned [Mobile_RPAsset](../../../../game/Assets/Settings/Mobile_RPAsset.asset) to `QualitySettings.renderPipeline`, checked the active pipeline name and restored the previous value afterward. This previews the renderer only.
2. Use the positioning method in [ForestWalkTests](../../../../game/Assets/Zuppi/Tests/PlayMode/ForestWalkTests.cs) (`StandAt`) in the order below. Ground level is Y = 0, facing +Z. Snap the normal trail camera and settle for 60 updates at a simulated 1/30 s. Pitch 17°, yaw 0°, vertical field of view 49°. At start the camera is at (0, 2.725, −8.399).
3. Render the main camera to a 1280 × 720 target without the overlay canvas. Capture each before and trial from the same pose, then restore fog. Repeat the route after choosing Settings → Reduced → Done. Zuppi can change sides after returning from the deck. Compare within each pair. For HUD review use separate captures with controls visible.

| View | Player X, Z in metres | Inspect |
| --- | --- | --- |
| [Start](normal-start.png) | 0, −4 | Both trails, keeper, gap, gold wings |
| [Fork](normal-fork.png) | 0, −2 | Timber edges and the bright board |
| [Ferns](normal-ferns.png) | −7, 3 | Covered planks, side view of Zuppi and return path |
| [Near bank](normal-keeper.png) | 0, 9.6 | Separation of keeper, board and water |
| [Deck](normal-deck.png) · [reduced](reduced-deck.png) | 0, 11.8 | Gap stays visible without white river highlights |

These are fixed poses. The separate clean checkout passed the two walking route tests with default and reduced settings. The fog trial has no motion, touch or performance sign-off. Complete [F06](../../../MVP_BACKLOG.md#p0--walk-the-forest) before detailed art.
