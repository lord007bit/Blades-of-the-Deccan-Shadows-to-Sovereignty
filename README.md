# Blades-of-the-Deccan-Shadows-to-Sovereignty

Maratha Empire game — Godot 4.8-stable (.NET 10), Pure C# runtime.

## Wave 1A foundation

The authoritative documents are now under `docs/`:

- `docs/CONCEPT_AND_ARCHITECTURE_BLUEPRINT.md`
- `docs/AI_AGENT_SKILLS_MCP_AND_STACK_AUDIT.md`
- `docs/adr/` — architecture decisions
- `docs/assets/` — asset manifest and license register

The solution contains exactly three projects: `BladesOfTheDeccan.Core`, `BladesOfTheDeccan.Game`, and `BladesOfTheDeccan.Core.Tests`. GoDotTest lives inside `Game/test/` and is excluded from Release and ExportRelease builds.

The authoring container does not provide .NET, Godot, Blender, NuGet, or asset-CDN egress. Restore, compilation, xUnit, SceneTree tests, Windows exports, Tier 1 fetches, and Tier 2 Blender bakes run on GitHub Actions. Use the manual workflows for asset automation. Per-wave Windows Release artifacts require a human playtest on the GTX 1650 reference PC before performance or combat-feel sign-off.

## Wave 2B sparring courtyard

The courtyard supports deterministic 1v1 and 1v3 sparring with directional guards, gold parryable and red unblockable telegraphs, posture breaks, recovery, and shared attack tokens. The procedural humanoids use `AnimationTree`, native `TwoBoneIK3D`, weapon sockets, and `Trail3D`; the Blender 4.5.0 weapon and courtyard GLBs are registered under `docs/assets/`.

- **Keyboard/mouse:** WASD moves; Q/E/R/F attacks left/right/overhead/thrust; Z/C/X/V guards those directions; Space parries; G toggles lock-on; Tab cycles targets; T toggles Streamlined Guard; 1/3 selects 1v1/1v3; P resets; B cycles weapons. Mouse left/right/middle buttons provide left/right/overhead attacks, and the courtyard buttons/weapon selector are also available.
- **Gamepad:** left stick moves, right stick looks, X/Y/LB/RB attack, D-pad guards, B parries, left stick toggles lock-on, right stick cycles targets, Back toggles guard, A selects 1v1, Guide selects 1v3, Start resets, and RT cycles weapons.
- **Telemetry:** F3 shows frame/render statistics, managed heap, GC collections, and GC bytes allocated per update.

Wave 2B is ready for review on this branch. No Wave 2 Windows ZIP, real Windows export, performance sign-off, or GTX 1650 playtest has been produced. The real Windows export remains a post-merge, user-approved stop-gate step.

Local policy validation (Python 3.11+):

```sh
python3 tools/validate_docs_and_manifest.py --repo-root .
python3 tools/validate_wave2_assets.py --repo-root .
```
