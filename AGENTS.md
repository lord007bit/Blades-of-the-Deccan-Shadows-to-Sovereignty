# Agent Operating Instructions

## Current phase

Wave 3A (Foundation for Vertical Stealth, Modular Sahyadri Fort Grammar & Caves) is the active scope. Do not start the Wave 3B playable fort infiltration scene or produce its Windows Release ZIP in the same task. After Wave 3A passes full CI, leave the PR unmerged for review and report the remaining Wave 3B work.

## Authority and paths

- `docs/CONCEPT_AND_ARCHITECTURE_BLUEPRINT.md` — narrative, architecture, combat, rendering, and roadmap authority.
- `docs/AI_AGENT_SKILLS_MCP_AND_STACK_AUDIT.md` — tooling and plugin authority.
- `docs/adr/` — accepted decisions; read before changing an invariant.
- `docs/assets/ASSET_MANIFEST.md` and `docs/assets/LICENSES.md` — required asset provenance registers.

The two documents formerly at repository root have been moved; do not recreate duplicate root copies.

## Language and architecture boundaries

1. Shipping gameplay is Pure C# on Godot 4.8-stable/.NET 10. Core has zero `GodotSharp` dependency. Use `System.Numerics` for Core math.
2. Keep exactly three projects: Core, Game, and Core.Tests. GoDotTest belongs in `Game/test/`, not a fourth project.
3. Bucket A is the shipping runtime; Bucket B is editor/offline authoring and must be allow-listed/stripped on export; Bucket C is banned from runtime. Never introduce GDScript into a shipping export.
4. Do not install all skills/MCPs at once. Activate only tools needed by the current wave. Pin third-party skill/MCP integrations to a commit SHA and fall back to headless Python `bpy` or official Godot 4.8 documentation if a community integration fails.

## Compiler and test guardrails

- Keep `Nullable=enable`, `TreatWarningsAsErrors=true`, built-in analyzers, and pinned `Meziantou.Analyzer`.
- CS1591 XML documentation is required only for public APIs in `BladesOfTheDeccan.Core`; do not add documentation-file generation to Game or test projects.
- Never weaken rules or use `#pragma warning disable` to obtain a green build.
- Run xUnit for Core and GoDotTest SceneTree/orphan checks for Game. Keep test sources out of Release and ExportRelease.
- The sandbox is for authoring and Python validation. Compilation, NuGet restore, Godot tests, Windows exports, Tier 1 fetches, and Tier 2 Blender jobs run in GitHub Actions.
- Read failed CI with `gh run view <run-id> --log-failed` or `gh api`; ask the user to paste logs if API access is insufficient.

## Assets and releases

- Plain Git only; zero GitHub LFS. Default file cap: 10 MB; baked `assets/baked/**/*.exr`: 32 MB maximum with a 20 MB target; total tracked repository cap: 2 GB.
- Keep raw authoring inputs in gitignored `incoming/` and never commit them.
- Log every committed asset and license in `docs/assets/`. Human-approved Mixamo/commercial runtime exports are allowed by ADR-0003, but still require provenance and approval metadata.
- Tier 1 and Tier 2 asset jobs are manual-trigger GitHub Actions workflows. Do not perform those downloads/bakes on the Windows playtest PC.
- At the end of every completed playtest-gated Wave, produce a Windows Release `.zip` on GitHub Actions and stop for human playtesting on the GTX 1650 PC. Wave 3A is explicitly reserved for CI review only: do not produce the Wave 3 ZIP until Wave 3B. Never claim FPS/VRAM/lighting/combat-feel sign-off from headless Linux.
