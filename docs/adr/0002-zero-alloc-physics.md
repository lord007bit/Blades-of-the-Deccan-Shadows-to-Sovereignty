# ADR-0002: Zero-Allocation Physics Hot Paths

- **Status:** Accepted design; GodotSharp 4.8 signature verification remains a Wave 1C gate
- **Date:** 2026-12-25

## Context

Combat hit sweeps run in `_PhysicsProcess`, where allocating query parameters or result lists would violate the frame-allocation budget. The exact generated GodotSharp 4.8 C# signatures must be verified rather than guessed.

## Decision

1. Use pre-allocated reusable query parameter/result objects and non-allocating Godot 4.8 physics APIs where available.
2. Inspect the restored `GodotSharp 4.8.0` XML metadata/API in CI and record the exact signatures before implementing the Wave 1C combat bridge.
3. If the blueprint's example `IntersectRayInto`/`IntersectShapeInto` names are unavailable, use the documented non-allocating alternative and record that decision here; never use `#pragma warning disable` or weaken compiler rules to hide the issue.
4. Dispose reusable native query wrappers deterministically and keep all Godot node mutation on the main thread.
5. Core math and simulation remain independent of GodotSharp.

## Consequences

Wave 1A establishes the rule and CI scaffold, but does not claim that physics signatures or combat feel have been verified. Wave 1C must attach the actual 4.8 API evidence and pass the Windows playtest gate.
