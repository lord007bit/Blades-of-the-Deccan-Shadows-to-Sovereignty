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

Local policy validation (Python 3.11+):

```sh
python3 tools/validate_docs_and_manifest.py --repo-root .
```
