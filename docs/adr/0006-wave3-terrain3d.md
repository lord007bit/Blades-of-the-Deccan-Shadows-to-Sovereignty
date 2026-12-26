# ADR-0006: Terrain3D 1.1 Godot 4.8 Compatibility Smoke

- **Status:** Accepted & Verified — isolated smoke run `51905305188`; Wave 3A full CI run `51906632939`
- **Date:** 2026-12-25
- **Upstream:** [Terrain3D v1.1.0-stable](https://github.com/TokisanGames/Terrain3D/releases/tag/v1.1.0-stable)

## Context

Wave 3A needs a Godot 4.8-stable/.NET 10 terrain path for the Sahyadri fort and basalt caves. Terrain3D is a native GDExtension with editor GDScript and large platform binaries. Those files must not be committed under the repository's 10 MB asset cap or allowed to leak GDScript into a shipping export.

The upstream 1.1.0 release explicitly supports Godot 4.5–4.8+ on Windows and Linux. The release archive is pinned to SHA-256 `51b78bc758f5759cbc8eaaab14e5cf4e8661717e265fdd760f5abf945f15b243`.

## Decision

1. Verify Terrain3D 1.1.0 in an isolated CI-only project under `artifacts/`; do not commit its addon or native binaries.
2. Run Linux headless editor import and a native `Terrain3D` scene, checking the Linux debug/release `.so` files.
3. Run a separate Windows x64 smoke export, checking for an executable/PCK, the GDExtension, the Windows release DLL, and zero loose `.gd` files. This is not the Wave 3 Windows Release workflow and does not produce `BladesOfTheDeccan-Wave3-win64.zip`.
4. Keep Terrain3D disabled in the shipping Wave 3A scene until the playable fort integration in Wave 3B. The current blockout modules remain ordinary Godot meshes with convex collision proxies.
5. If either smoke fails, record the exact engine/log finding here and use Godot `MeshInstance3D` plus explicit heightmap/convex collision resources as the clean fallback before proceeding. Do not hide the failure by removing the check.

## Verification

- Run `51905305188` passed both matrix jobs on Godot 4.8-stable/.NET 10. Linux verified the debug/release native libraries, editor import, and native scene. Windows verified the x64 smoke executable/PCK, GDExtension, Windows release DLL, zero loose `.gd` files, and headless launch.
- Run `51906632939` passed the complete Wave 3A CI gate: formatting, zero-warning Release build, xUnit, Godot Debug build/import, monsoon shader compilation, SceneTree/orphan tests, and asset/documentation policy.
- This Windows smoke export is isolated to Terrain3D compatibility. It is not the game's Windows Release workflow and did not create `BladesOfTheDeccan-Wave3-win64.zip`.

## Consequences

The compatibility result is evidence for a later terrain integration, not a performance or visual sign-off. Terrain3D remains disabled in the shipping Wave 3A scene. Wave 3B still needs the playable multi-route fort scene, interactive traversal, guard AI, mashal extinguishing, Wagh Nakh interactions, and the reserved Wave 3 Windows Release artifact.
