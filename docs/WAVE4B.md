# Wave 4B — playable siege stress arena

## Scope and launch

Wave 4B adds the playable siege stress arena on top of the merged Wave 4A crowd, squad, combat, perception, and VAT foundations. Launch `SiegeArena.tscn` through the Godot bootstrap with `--siege` (or `--wave4`). The existing Wave 3 default and `--wave2` bootstrap remain available.

The arena reuses `SparringCourtyardController` for the playable Mardani Khel player/enemy duel, four data-driven weapons, directional guards, Streamlined Guard, enemy duelists, and shared attack tokens. A fixed Core `SiegeCombatPool` gives the 20 Tier A slots independent combat/AI state, alternating Mavla/enemy teams, four weapon loadouts, nearest-target selection, and shared-token hit resolution without allocating Godot nodes. The four-unit Mavla squad uses the existing Hold Chokepoint, Flank/Ambush, Volley, and Shadow Stealth state machine with formation anchors, analytical lighting, acoustic cues, and Wave 3 guard perception.

## Fixed stress pool and tiers

The siege engine owns a fixed 220-slot pool, configured for 20 Tier A slots, 100 Tier B slots, and 100 Tier C slots. The initial 20 A + 60 B fighters are reused; pooled C slots are activated to produce exactly 120 or 180 active fighters. No fighter or tier node is allocated during combat or a preset reset.

The siege configuration uses the requested bands and continuous hysteresis:

- Tier A: 0–18 m, hard cap 20, full courtyard combat handoff and Mavla squad presentation.
- Tier B: 18–55 m, approximately 40–80 active fighters in the stress presets, worker-group MultiMesh/VAT buffer processing, and guarded promotion/demotion.
- Tier C: 55–150 m, battalion updates at 2 Hz, saffron banner anchors, pooled volley arcs, manual occluders, and visibility-range culling.

Wave 4A's original configuration retains its legacy thresholds for compatibility. `CrowdConfiguration.UseSiegeBands` opts the arena into the Wave 4B boundaries.

## Presentation and controls

`SiegeArenaSceneBuilder` performs GLB ingestion and setup-time mesh combination only. Four archetype VAT renderers handle A/B presentation, with a fixed Tier C renderer, four banner anchors, a 64-slot arrow batch, siege props, and debug range rings/labels. `VatCrowdMultiMesh3D` supports shared engines, archetype/tier filters, configurable fixed pool sizes, and worker draining on reset/exit. The arena measures its own physics-callback managed allocations, and HUD text is throttled rather than formatted in the physics path.

Mouse+Keyboard and Gamepad defaults are installed by `CombatInputMap`:

- **1 / mouse button 4 / gamepad button 25:** Hold Chokepoint.
- **4 / mouse button 5 / gamepad button 26:** Flank/Ambush.
- **5 / mouse button 6 / gamepad button 27:** Volley.
- **6 / mouse button 7 / gamepad button 28:** Shadow Stealth.
- **7 / gamepad 29:** Reset Siege.
- **8 / gamepad 30:** Toggle 120/180 fighter presets.
- **9 / gamepad 31:** Toggle tier bounds and labels.
- **B / T:** cycle weapons or toggle Streamlined Guard; the same operations are available as Pure C# HUD buttons.

The Pure C# `SiegeHud` displays the active command, four-unit squad/combat status, live A/B/C counts, order anchor/target zone, salvo count, and a cross-device controls legend. Release `F3TelemetryOverlay` retains FPS, frame/CPU/GPU timing, draw calls, objects/primitives, VRAM, managed GC allocations/frame, live tier counts, and promotion/demotion counters. Low–Ultra graphics presets remain available.

## Validation and hard stop

CI covers formatting, zero-warning Release compilation with the required analyzers, Core xUnit tests (including fixed-pool reset/activation, Tier A combat/token/GC behavior, 2 Hz Tier C updates, and siege bands), Godot Debug/import, headless shader compilation, GoDotTest 120/180 crowd-arena smoke and orphan teardown, and `validate_docs_and_manifest.py`.

The Wave 4B PR must remain unmerged for human review after full CI passes. Do not run `.github/workflows/release-windows.yml` or produce the Wave 4 Windows Release ZIP in this task. No FPS, VRAM, lighting, or combat-feel sign-off is claimed from headless Linux.
