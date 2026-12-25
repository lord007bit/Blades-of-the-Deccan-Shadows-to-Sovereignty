# ADR-0004: Three-Project Testing Strategy

- **Status:** Accepted — Wave 1A
- **Date:** 2026-12-25

## Decision

1. `BladesOfTheDeccan.Core.Tests` uses xUnit for sub-second pure C# tests.
2. SceneTree integration tests use **Chickensoft.GoDotTest 2.0.54** inside `src/BladesOfTheDeccan.Game/test/`.
3. GoDotTest is a Debug/Test dependency only. Test sources and the package are excluded from `Release` and `ExportRelease`, preserving three solution projects and a clean shipping runtime.
4. The initial SceneTree smoke test creates, attaches, and frees a node and asserts that Godot's orphan-node count returns to its baseline.
5. CI runs formatting, zero-warning Release build, xUnit, a Debug Godot build, headless SceneTree tests, the asset validator, and the zero-`.gd` export assertion.
6. The sandbox cannot restore NuGet packages or run Godot locally. GitHub Actions is the authoritative build/test environment. Failed logs can be read with `gh run view <run-id> --log-failed` or the GitHub Actions API; the user may also paste them.
7. gdUnit4Net `5.1.0-rc7+` is only a fallback if the GoDotTest 4.8 smoke test fails; any switch requires a reported CI result and an explicit decision.

## Consequences

Pure rules and engine integration failures have separate, fast feedback paths. Test code cannot silently leak into Release exports.
