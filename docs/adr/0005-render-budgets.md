# ADR-0005: GTX 1650 Render Budgets and Playtest Stop-Gate

- **Status:** Accepted — Wave 1A
- **Date:** 2026-12-25

## Decision

The reference target is Windows + NVIDIA GTX 1650 (4 GB GDDR6), 1080p, 60 FPS Release:

- frame time ≤ 16.6 ms;
- VRAM ≤ 3.0 GB;
- draw calls ≤ 700 for fort scenes and ≤ 1,000 for large battles;
- visible triangles ≤ 1.2–2.0 million;
- one directional shadow light plus at most 2–4 local shadow lights;
- zero steady-state managed allocations per frame in `_PhysicsProcess` hot paths.

Use Forward+, AgX/Filmic tonemapping, 1K props and 2K hero/fort surfaces, mip-level texture streaming, baked LightmapGI for supported interiors/courtyards, and concentric Tier A/B/C battlefield pooling with hysteresis. Terrain3D does not receive static lightmaps; bake its occlusion workflow instead.

The headless Linux container and GitHub runners cannot sign off FPS, VRAM, lighting, combat feel, or cinematic quality. Every completed Wave produces a downloadable Windows Release `.zip` through GitHub Actions and **stops for human playtesting on the GTX 1650 PC**. Wave 6 LightmapGI bakes also require a physical GPU machine.

## Consequences

No container-only performance claim is allowed. A green CI build is necessary but not sufficient for Release sign-off.
