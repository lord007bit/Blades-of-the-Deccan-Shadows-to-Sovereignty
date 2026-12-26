# Wave 4A — squad tactics, concentric crowd, and VAT foundation

## Scope

Wave 4A establishes the engine-independent foundation for four-command *Mavla* squad tactics and concentric crowd presentation. It does not include the playable Wave 4B siege arena, interactive squad HUD controls, live F3 stress toggles, or a Windows Release ZIP.

## Core contracts

- `Squad/` contains deterministic Hold Chokepoint, Flank/Ambush, Volley, and Shadow Stealth orders, reusable formation anchors, a fixed-capacity order bus, volley cadence, analytical LightRegistry exposure, AcousticBus cues, GuardPerceptionSystem updates, and shared AttackTokenCoordinator delegation.
- `Crowd/` contains fixed A/B/C pool contracts and deterministic combat, clip, lane, reserve, banner, and arrow state. Tier A is hard-capped at 20; the default pool contains 20 full-AI, 120 instanced, and 40 reserve slots. Promotion and demotion require continuous hysteresis timers.
- Core uses `System.Numerics` and caller-owned spans/arrays for hot paths. It has no GodotSharp dependency.

## Godot presentation

`Rendering/VatCrowdMultiMesh3D.cs` owns one preallocated `MultiMeshInstance3D` with 180 slots and a fixed `capacity × 20` float buffer: 12 transform floats, 4 tint floats, and 4 VAT custom-data floats per instance. Tier B work is dispatched through a reusable Godot `WorkerThreadPool` group callable. Workers only read/write plain arrays and perform math; SceneTree, nodes, resources, and buffer uploads remain on the main thread. Pending workers are awaited during teardown, and combat does not instantiate or queue-free fighter nodes.

`shaders/vat_crowd.gdshader` reads clip phase/frame data from `INSTANCE_CUSTOM` and tint from instance color. `shaders/bhagwa_banner_wind.gdshader` provides the saffron cloth wind. Both avoid viewport textures and GPU readback for the GTX 1650 target.

## Blender and assets

The manual bake is dispatched through the existing `.github/workflows/tier2-blender-bakes.yml` with `recipe=tools/blender_wave4a.py` and `commit_output=true`; `.github/workflows/wave4a-blender-bakes.yml` is the dedicated definition for use after it is registered on the default branch. `tools/blender_wave4a.py` creates four original UV-mapped, animated archetypes (Mavla swordsman/ranged and enemy swordsman/spearman), deterministic 24-frame VAT atlases, Bhagwa banners, and siege props. `tools/register_wave4a_assets.py` measures exported triangle counts, texture dimensions, byte sizes, and SHA-256 hashes before writing `docs/assets/ASSET_MANIFEST.md` and `docs/assets/WAVE4A_BAKES.md`. Every binary is capped at 10 MiB; each archetype is constrained to 1,500–3,000 triangles. Each 24-frame atlas uses a 4×6 grid of 128-pixel cells, producing a measured 512×768 PNG.

The normal CI checker permits the pre-bake state and validates all outputs once the manual bake has committed them. Raw authoring inputs remain in gitignored `incoming/`; no LFS or GDScript shipping dependency is introduced.

## Validation and hard stop

CI covers formatting, Release with `TreatWarningsAsErrors=true`, the pinned Meziantou analyzer, Core-only CS1591 documentation, xUnit squad/crowd tests including 120+ fighters and zero-allocation ticks, Godot Debug build/import, shader compilation, GoDotTest SceneTree/worker/orphan teardown, and documentation/asset validation.

After full CI passes, leave the Wave 4A PR unmerged for review. Wave 4B remains: a playable 120+ fighter siege stress arena, interactive Mouse+KB/Gamepad squad controls and HUD, F3 live A/B/C stress toggles, and the authorized Wave 4 Windows Release ZIP. Do not run `.github/workflows/release-windows.yml` for Wave 4A.
