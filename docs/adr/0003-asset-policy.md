# ADR-0003: Plain-Git Asset Commit Policy Override

- **Status:** Accepted — supersedes the conflicting v1.0 Tier 3 wording
- **Date:** 2026-12-25

## Decision

1. Use plain Git with zero GitHub LFS. The tracked repository cap is 2 GB; the default tracked-file cap is 10 MB.
2. `assets/baked/**/*.exr` is exempt from the 10 MB default up to **32 MB per file**. The 20 MB target is a warning, not a failure. The 2 GB repository cap and disk-headroom check still apply.
3. Raw/heavy inputs (`.blend`, raw `.fbx`, `.psd`, TIFF, uncompressed `.wav`, and other incoming sources) stay in gitignored `incoming/` or designated raw-authoring directories. They are never committed.
4. Track lean runtime files and `.uid` files. Track baked EXR outputs only below `assets/baked/`.
5. Every committed asset has a row in `docs/assets/ASSET_MANIFEST.md` and its exact license label in `docs/assets/LICENSES.md`.
6. Tier 1 autonomous fetches are CC0/permissive only, capped at 1K–2K where applicable. The OFL Noto Sans Devanagari font is a Tier 1 font fetch from the versioned `notofonts/devanagari` release.
7. Tier 2 procedural assets and VAT bakes run through manual-trigger GitHub Actions jobs with Blender 4.5 LTS downloaded on the runner. Lean outputs are committed with provenance.
8. Human-approved Mixamo merged `.glb` animation libraries and commercial-license runtime assets may be committed under `assets/`. Raw inputs remain gitignored. The validator must not hard-fail CI solely because those runtime entries carry human-approved Mixamo/commercial license tags; it still enforces provenance, approval tags, sizes, and disk headroom.
9. Tier 3 hero rigs and animation clips are procedural/blockout placeholders through Waves 2–4. They become hard blockers before Wave 5B/6A. Weapon sockets are Tier 2 agent-owned work. A headless Blender merge helper will be added when raw Mixamo clips are required.
10. Tier 1 and Tier 2 automation is manual-trigger (`workflow_dispatch`), not a requirement to install tools or perform bakes on the Windows playtest PC. The Windows PC is reserved for per-wave playtesting and Wave 6 GPU LightmapGI bakes.

## Consequences

The override resolves the contradiction between the original public-repo firewall and the approved production pipeline. Provenance remains mandatory, and no human-approved tag exempts an asset from the repository caps.
