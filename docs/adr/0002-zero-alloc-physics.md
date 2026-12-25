# ADR-0002: Zero-Allocation Physics Hot Paths

- **Status:** Accepted & Verified
- **Date:** 2026-12-25
- **API evidence:** Restored GodotSharp 4.8.0 XML metadata and the reflection/disposal smoke test in CI run `51817603421` (commit `759691a`).

## Context

Combat hit sweeps run in `_PhysicsProcess`, where allocating query parameters or result lists would violate the frame-allocation budget. The exact generated GodotSharp 4.8 C# signatures must be verified rather than guessed.

## Verified GodotSharp 4.8 API

CI locates the restored `GodotSharp.xml` and requires all six 3D reusable-query member declarations. The verified C# return and parameter types are:

```csharp
bool IntersectRayInto(PhysicsRayQueryParameters3D, PhysicsIntersectRayResult3D);
bool IntersectPointInto(PhysicsPointQueryParameters3D, PhysicsIntersectPointResult3D);
bool IntersectShapeInto(PhysicsShapeQueryParameters3D, PhysicsIntersectShapeResult3D);
bool CastMotionInto(PhysicsShapeQueryParameters3D, PhysicsCastMotionResult3D);
bool CollideShapeInto(PhysicsShapeQueryParameters3D, PhysicsCollideShapeResult3D);
bool GetRestInfoInto(PhysicsShapeQueryParameters3D, PhysicsGetRestInfoResult3D);
```

For example, the restored XML member ID is
`M:Godot.PhysicsDirectSpaceState3D.IntersectRayInto(Godot.PhysicsRayQueryParameters3D,Godot.PhysicsIntersectRayResult3D)`.
The corresponding result types are `PhysicsIntersectPointResult3D`, `PhysicsIntersectShapeResult3D`, `PhysicsCastMotionResult3D`, `PhysicsCollideShapeResult3D`, and `PhysicsGetRestInfoResult3D`.

## Decision

1. Reuse query parameter and typed result objects; use the `*_into` methods above instead of allocating `Dictionary`/`Array` query results in hot paths.
2. Create query/result/shape wrappers on the main thread and dispose caller-owned wrappers deterministically with `using` declarations or `IDisposable.Dispose`. Do not dispose the engine-owned `PhysicsDirectSpaceState3D` or `World3D`.
3. Keep exclusion collections and other query state stable unless they change; do not rebuild them every physics frame.
4. Keep Core math and simulation independent of GodotSharp, and keep all Godot node mutation on the main thread.
5. The locked reusable pattern is exercised by `Game/test/PhysicsQuerySmokeTest.cs`: reflection checks all six signatures and `bool` return types, both ray and shape queries are called, and the test asserts that every scoped wrapper has `NativeInstance == IntPtr.Zero` after disposal. The Debug test assembly compiles with warnings treated as errors.

```csharp
using var parameters = new PhysicsRayQueryParameters3D { From = from, To = to };
using var result = new PhysicsIntersectRayResult3D();
bool hit = space.IntersectRayInto(parameters, result);
```

## Consequences

Wave 1C verifies the GodotSharp 4.8 API metadata and the reusable ray/shape compilation/disposal pattern. Wave 2 combat code may use this pattern without changing the locked signatures. This does not claim Windows FPS, VRAM, lighting, or combat-feel sign-off; those remain playtest gates.
