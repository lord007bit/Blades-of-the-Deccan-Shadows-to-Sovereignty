# ADR-0006: Terrain3D 1.1 Godot 4.8 Compatibility Smoke

- **Status:** Proposed — Wave 3A CI verification pending
- **Date:** 2026-12-26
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

## Consequences

The compatibility result is evidence for a later terrain integration, not a performance or visual sign-off. Wave 3B still needs the playable multi-route fort scene, interactive traversal, guard AI, mashal extinguishing, Wagh Nakh interactions, and the reserved Wave 3 Windows Release artifact.
