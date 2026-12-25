# ADR-0001: Pure C# Runtime on Godot 4.8 and .NET 10

- **Status:** Accepted — Wave 1A
- **Date:** 2026-12-25
- **Decision makers:** Project owner and agent

## Context

The game needs a deterministic simulation that can be tested without a Godot process, while Godot remains the presentation and engine host. Community add-ons frequently introduce GDScript or bind against different GodotSharp versions.

## Decision

1. Pin **Godot 4.8-stable**, **.NET 10**, and **Godot.NET.Sdk 4.8.0** in `global.json`.
2. Keep exactly three solution projects: `BladesOfTheDeccan.Core`, `BladesOfTheDeccan.Game`, and `BladesOfTheDeccan.Core.Tests`.
3. `BladesOfTheDeccan.Core` is a pure `Microsoft.NET.Sdk`/`net10.0` library with no `GodotSharp` reference. Deterministic rules use BCL types and `System.Numerics`.
4. `BladesOfTheDeccan.Game` is the only Godot presentation assembly. All project-authored runtime gameplay code is C#; runtime shaders use `.gdshader`.
5. Editor-only add-ons are allow-listed and excluded from exports. The export must contain zero `.gd` files. Bucket C tools and GDScript runtime autoloads are banned.
6. GoDotTest sources live in `src/BladesOfTheDeccan.Game/test/` and are excluded from `Release` and `ExportRelease`; they do not create a fourth project.
7. This sandbox is an authoring, Python-validation, and CI-submission environment. Restore, builds, tests, exports, Tier 1 fetches, and Tier 2 Blender jobs run on GitHub Actions.
8. If the pinned Godot/.NET versions cannot be resolved, CI must stop and report the exact error. Do not silently downgrade or write a fallback ADR.

## Consequences

The Core can be tested quickly and independently of engine marshaling. Godot-specific APIs remain in Game, and export filtering is a release gate rather than an assumption. Version-resolution failures are explicit project blockers, not permission to change the locked stack.
