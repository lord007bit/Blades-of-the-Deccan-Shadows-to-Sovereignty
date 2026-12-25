# Blades of the Deccan — AI-Agent Skills, MCP Servers & Engine Stack Audit (v1.0)

> **Aligned Authority:** `docs/CONCEPT_AND_ARCHITECTURE_BLUEPRINT.md` (v1.0)
>
> **Target Engine & Runtime:** Godot 4.8-stable (.NET 10) — Pure C# Runtime, Zero GDScript
>
> **Reference Playtest Hardware:** Windows PC — NVIDIA GeForce GTX 1650 (4 GB GDDR6 VRAM), 1080p @ 60 FPS Release Target
>
> **Workspace & CI Environment:** Cloud Linux Container (15–17 GB Total Disk Cap) + GitHub Actions Per-Wave Windows Release Builds — Public Plain Git (Zero GitHub LFS)
>
> **Document Status:** Authoritative Tooling, MCP, Skill, and Plugin Audit

---

## 1. Executive Audit Summary & Resolved Blueprint Traps

This audit evaluates every engine plugin, AI-agent skill, Model Context Protocol (MCP) server, and offline asset tool required to build *Blades of the Deccan* in a cloud-hosted Linux development environment while shipping automated **Windows x64 Release `.zip`** builds at the end of every Wave. Every selection enforces the Blueprint's non-negotiable invariants: **Pure C# runtime (zero GDScript)**, **Hexagonal Core/Game separation**, **public-repo redistributable-only plain-Git storage (no GitHub LFS)**, **GTX 1650 4 GB VRAM safety**, and **strict 15–17 GB cloud disk hygiene**.

### 1.1 Five Critical Ecosystem Traps Resolved

1. **SceneTree Integration Testing (`CS0117` Trap):** Assemblies built against 4.7 bindings that declare Godot script classes (such as `gdUnit4.api` up to `5.1.0-rc6`) trigger `godot#124939` on Godot 4.8. **Resolution:** `gdUnit4.api` **`5.1.0-rc7`** carries the fix. Keep `xUnit` for `Core.Tests`; at Wave 1 choose **`Chickensoft.GoDotTest` v2.0.49+** (tests live inside `src/BladesOfTheDeccan.Game/test/`, keeping a 3-project `.sln`) or `gdUnit4Net` `5.1.0-rc7+`, and smoke-test the choice on 4.8-stable with an explicit orphan-node assertion.
2. **Vertex Animation Textures (`OpenVAT` Failure):** The `OpenVAT` Blender exporter suffers from widespread export failures and breaks on Blender 5.x. **Resolution:** Pin **Blender 4.5 LTS + `Godot_VAT_Blender_Tool`** (< 8,192 vertex tool ceiling; target 1.5k–3k triangles per Tier B soldier archetype for GTX 1650 headroom). Extract only the `.gdshader` and baked VAT textures/JSON (`assets/baked/*.exr`), and drive `MultiMeshInstance3D` from Pure C# (`VatCrowdMultiMesh3D`) with `PhysicsInterpolationMode = Off`.
3. **Runtime GDScript Leakage:** Popular add-ons—including `Sky3D`, `ProtonScatter`, `Phantom Camera`, and `effekseer-vfx-skill`'s generated `Vfx` autoload—execute GDScript at runtime. **Resolution:** Enforce the **Three-Bucket Boundary** (Section 2) in `AGENTS.md`, `ADR-0001`, and `export_presets.cfg`.
4. **Cloud Storage, Export Templates & LFS Drift (15–17 GB Cap):** Installing desktop IDEs, Godot export templates inside the dev container, uncompressed 4K/8K textures, or GitHub LFS blobs will exhaust container storage or break CI. **Resolution:** Use headless CLI binaries only, keep Godot export templates strictly on **GitHub Actions** runners (for per-Wave Windows Release `.zip` builds), cap runtime textures at 1K–2K, compress audio to `.ogg`, back up `.blend`/`.psd` sources externally before deleting local copies, and never enable `lfs: true` in GitHub Actions.
5. **Public-Repo Licensing & Unverified Community Skills:** Committing non-redistributable assets (e.g., Adobe Mixamo raw FBX or commercial packs) to a public GitHub repo violates third-party licenses, and unpinned community MCPs/skills can silently break or introduce security risks. **Resolution:** Enforce a CI license gate (`tools/validate_docs_and_manifest.py`) allowing only **CC0 / MIT / Apache 2.0 / self-authored** assets in Git, pin every third-party skill/MCP to a verified commit SHA, and fall back to plain Python `bpy` / official Godot 4.8 docs whenever a community skill misbehaves.

---

## 2. The Three-Bucket Pure C# Runtime Boundary

Codify this boundary directly in `AGENTS.md` and `docs/adr/0001-pure-csharp-godot-4-8.md` so automated agents never introduce GDScript into shipping builds:

| Boundary Bucket | Authorized Tools & Components | Enforcement Rule |
| :--- | :--- | :--- |
| **Bucket A: Shipping Runtime (Zero GDScript)** | Godot 4.8 (.NET 10) Pure C# (`Core` + single `Game` assembly), bundled Jolt Physics 5.6.0, native `Trail3D`, `IKModifier3D`, `NavigationServer3D`, `Terrain3D` v1.1.0 C++ GDExtension (C# bindings), `DotRecast` NuGet (optional inside `Core`), `.gdshader` (wet basalt, saffron banners, VAT crowd shader), Pure C# `CinematicDirector` + `F3` telemetry overlay, and a thin C# wrapper over `EffekseerForGodot4` *(only after Wave 5 Windows desktop smoke test)*. | Zero `.gd` files in exported builds (`export_presets.cfg` strips all editor-only `addons/` allow-listed script folders). All `_PhysicsProcess` hot paths enforce non-allocating physics queries (exact 4.8 C# signatures verified at Wave 1) and cached `static readonly` `NodePath`/`StringName` constants. |
| **Bucket B: Editor-Only & Offline Authoring** | `Terrain3D` editor dock (`editor_plugin.gd`, allow-listed and stripped on export), Godot MCP editor bridge, headless Blender 4.5 LTS `bpy` scripts, `blender-agent-kit`, `EL4CTEO/blender-skills`, `blender-game-skills`, Official Blender Lab MCP / `blender-mcp`, `Ymir` / `TopoTopo`, `Material Maker` + `MaterialPilot`, `sozai-search-mcp`, `vid2anim`, Blender 4.5 LTS `Godot_VAT_Blender_Tool`, `effekseer-vfx-skill` Lab (`tools/vfx_lab/` — authoring only in cloud; render review on Windows/macOS GPU). | Strictly offline or Editor-only. Outputs land in `res://assets/` exclusively as redistributable, lean `.glb` (≤ 10 MB), `.tres`, `.png`/`.webp` (1K–2K), `.ogg`, `.gdshader`, `.efkefc`, or runtime bakes (`.lmbake`/`.exr` under `assets/baked/`) logged in `docs/assets/ASSET_MANIFEST.md` and `LICENSES.md`. |
| **Bucket C: Banned from Runtime** | `Zylann/godot_voxel` (no native C# API; unnecessary given Terrain3D holes + modular kits), `ProtonScatter` (Godot 4.8 + Terrain3D breakage), `TokisanGames/Sky3D` (GDScript runtime, night/wind bugs), `Phantom Camera` (GDScript runtime nodes), `OpenVAT` (broken Blender 5.x exports), and `effekseer-vfx-skill`'s GDScript `Vfx` autoload inside `res://`. | Never install or reference in shipping gameplay scenes or CI runtime targets. |

---

## 3. Core Engine Stack Audit (Godot 4.8 .NET 10)

### 3.1 Physics: Bundled Jolt Physics 5.6.0 — **ADOPT**
* **Status:** Default 3D physics engine in Godot 4.8; zero plugins required.
* **Mandatory 4.8 Pitfalls to Guard Against:**
  1. Enable `physics/jolt_physics_3d/simulation/areas_detect_static_bodies` (renamed in 4.8) if any `Area3D` must detect `StaticBody3D`.
  2. `HeightMapShape3D` collides only from the top—punched caves and tunnels require solid interior static collision meshes.
  3. Jolt applies a convex radius margin; account for it on tight fort corridors and doorframes.
  4. Never use `SoftBody3D` for saffron *Bhagwa* banners or cloaks; use deterministic vertex `.gdshader` wind displacement.
  5. Inspect `GodotSharp 4.8.0` XML metadata at Wave 1 to confirm exact non-allocating `PhysicsDirectSpaceState3D` query signatures before locking `ADR-0002`.
* **Recommended Agent Skills (Verify & Pin SHA Before Use):**
  * `godot-physics` (`gamedev-skills/awesome-gamedev-agent-skills`)
  * `physics-system` (`jame581/GodotPrompter`)

### 3.2 Terrain, Monsoon Wetness & Foliage: Terrain3D v1.1.0 — **ADOPT**
* **Status:** `TokisanGames/Terrain3D` (MIT), v1.1.0-stable supports Godot 4.5–4.8+ with **Generated C# Bindings** (PR #686). Runtime executes as a compiled C++ GDExtension; C# queries elevation, region bounds, and `get_texture_id()` (for basalt vs. mud footstep audio and stealth acoustics) with zero GDScript bridges.
* **Four Mandatory Operational Guardrails (GTX 1650 4 GB VRAM Safe):**
  1. **No Lightmaps + Mandatory Occlusion Baking:** Terrain3D lacks static UV2 channels, so baked `LightmapGI` is impossible on terrain. Use dynamic lighting and always bake Terrain3D's **Occlusion Culling** so ridges and fort walls cull distant enemies.
  2. **Terrain3D-Specific NavMesh Baking:** Stock `NavigationRegion3D` baking ignores Terrain3D geometry; paint Navigable areas and bake via Terrain3D's navigation workflow.
  3. **GTX 1650 / Low-Medium Preset Guardrails:** Size mission terrains tightly (256 m–1,024 m) and delete unused regions. On Low/Medium presets, disable Auto Shader, Dual Scaling, and WorldBackground NOISE; keep Tessellation Level = 0; enable `free_editor_textures` and color-map compression; author stealth grass with **alpha-scissor** clumps rather than alpha-blend.
  4. **Skip `ProtonScatter`:** Use `Terrain3DInstancer` for foliage and headless Blender/C# placement for fort props.
* **Recommended Agent Skill:** `godot-terrain3d` (`Mimogu/opencode-zenith` — enforces v1.1 APIs instead of legacy 0.9 storage classes).

### 3.3 Caves, Tunnels & Fort Breaches — **ADOPT HYBRID / REJECT VOXEL**
* **Decision:** Use **Terrain3D `FLT_MAX` hole punching** + **modular Blender 4.5 LTS basalt cave/tunnel kits** (with solid static colliders) + **Jolt pre-fractured breach meshes** for concealed sally ports (*Chor Darwaja*), cliff caves, and *Toffkhaana* vaults.
* **Rejected:** `Zylann/godot_voxel` (no native C# API, and the design does not require volumetric terrain editing).

### 3.4 Navigation & Crowd Avoidance — **ADOPT NATIVE + OPTIONAL `DotRecast`**
* **Baseline:** Built-in `NavigationServer3D` (Recast + RVO2) with async navmesh baking and `NavigationLink3D` for ladders, stairs, and ramparts.
* **Optional Pure C# Upgrade:** `DotRecast.Detour` (NuGet) runs inside `BladesOfTheDeccan.Core` with zero Godot dependencies if dynamic TileCache streaming is needed for future siege expansions.

### 3.5 VFX, Weapon Trails & Shaders — **ADOPT NATIVE + CONDITIONAL EFFEKSEER**
* **Baseline (Always Active):** Godot 4.8 native **`Trail3D`** for metallic *Talwar*/*Dandpatta*/*Firangi*/*Khanda* slash arcs, plus lightweight `GPUParticles3D` and custom `.gdshader` materials (monsoon wet stone, banner wind, torch flames).
* **Offline VFX Authoring (`kanaworksai-hue/effekseer-vfx-skill`, MIT):** Two decoupled agent skills (`effekseer-vfx` for Python recipe generation + `vfx-review` for blind filmstrip quality grading). Runs strictly offline in `tools/vfx_lab/`. Its ~250 MB full toolchain targets **macOS ARM64 and Windows x64**; the cloud Linux container is authoring-only, so render review must run on the Windows GTX 1650 machine.
* **Conditional Runtime (`EffekseerForGodot4`):** Approved for shipping fire, smoke, cannon blast, and impact effects *only* after passing a Wave 5 Windows desktop smoke test on Godot 4.8 .NET 10. Must be driven by a **thin Pure C# wrapper** (never copy the GDScript `Vfx` autoload into `res://`) and excluded from headless Linux CI.
* **Recommended Agent Skill:** `godot-shaders` (`gamedev-skills/awesome-gamedev-agent-skills` — includes headless `godot --headless` shader-compile validation for CI).

### 3.6 Crowd Rendering (100+ Soldiers) — **ADOPT BLENDER 4.5 LTS VAT + PURE C#**
* **Pipeline:** Pin **Blender 4.5 LTS + `Godot_VAT_Blender_Tool`** (< 8,192 vertex tool ceiling; target 1.5k–3k triangles per archetype). Bake idle, march, charge, and melee-clash VAT clips.
* **Runtime:** Extract only the `.gdshader` and baked VAT textures/JSON (commit offset `.exr` maps under `assets/baked/`, import Lossless, no mipmaps). Drive `MultiMeshInstance3D` `custom_data` and `instance_color` from Pure C# (`VatCrowdMultiMesh3D`) with `PhysicsInterpolationMode = Off`.

---

## 4. 3D Asset, Material, Animation, Camera, Cinematics & Audio Tooling Audit

### 4.1 Tier 1: Autonomous CC0 Fetching (Public-Repo Safe, Low Disk Footprint)
* **Primary Sources:** **Poly Haven Public API** (`https://api.polyhaven.com/assets`, requires unique `User-Agent: BladesOfTheDeccanAssetTool/1.0` header), **ambientCG API v3** (`https://ambientCG.com/api/v3/assets`), and **Quaternius** (CC0 low-poly props).
* **MCP Option:** `sozai-search-mcp` configured strictly with `redistributable_only` / CC0 filters and **1K–2K max resolution**.
* **Automation:** `tools/fetch_cc0_assets.py` downloads lean maps, verifies hashes, and auto-appends provenance to `docs/assets/ASSET_MANIFEST.md` and `docs/assets/LICENSES.md`.

### 4.2 Tier 2: Headless Procedural 3D, Terrain & Materials
* **Headless Blender 4.5 LTS (`blender --background --python`):** Primary generator for the 2 m-grid Sahyadri basalt fort kit (*Gomukhi Mahadarwaja*, *Tatbandi* walls, *Charya* battlements, *Buruj* towers, *Toffkhaana* vaults, cave kits), historical weapons (*Talwar*, *Dhaal*, *Firangi*, *Dandpatta*, *Khanda*, *Wagh Nakh*, *Bichuwa*, *Bhaala*), War Hub stations, LOD chains, and convex colliders.
* **Recommended Blender Skills & MCPs (Verify & Pin SHA; Fall Back to Plain `bpy` if Needed):**
  * `trishul-developers/blender-agent-kit` (headless-first asset pipeline with QA assertions)
  * `EL4CTEO/blender-skills` & `majidmanzarpour/blender-game-skills` (modular fort/weapon workflows)
  * Official Blender Lab MCP or community `blender-mcp` (when interactive; use headless `bpy` scripts in cloud CLI containers)
* **Procedural Sahyadri Terrain Erosion:** `liminalfield/ymir` or `topotopo-dev/topotopo` for generating 16-bit PNG/R16 heightmaps and flow/wetness masks imported into `Terrain3D`. Delete intermediate `.exr` files after verified import (and external backup if hand-edited).
* **Bespoke 17th-Century PBR Materials:** **Material Maker** (`RodZill4/material-maker`, MIT, headless CLI `.ptex` JSON baking) paired with `SS-360/materialpilot` (Apache 2.0 MCP bridge) or `graysonchalmers/Tool-MaterialMaker-MCP` for carved Deccan basalt, *Chilkhata* mail, and weathered saffron cloth.

### 4.3 Tier 3: Hero Rigs, Animations & Regional Audio (Public-Repo Firewall)
* **Public-Repo Committed Assets Only:** All humanoid base rigs, open-license animation sets (`Mesh2Motion`, `ActionForge`, or `mehulcode12/vid2anim` extracted *Mardani Khel* reference clips), and Maharashtrian war-instrument stems (*Tutari*/*Ranashinga*, *Nagada*, *Dhol-Tasha*, *Shankha*) committed to Git must be **CC0 / MIT / Apache 2.0 / self-authored** (audio compressed to `.ogg`, `.glb` ≤ 10 MB).
* **Strictly Git-Ignored (`incoming/`):** Non-redistributable third-party assets (such as Adobe Mixamo raw FBX or future commercial rigged horse + rider packs for Ch. 6 Surat / Ch. 8 Salher expansions) must stay strictly outside Git.
* **Foley Prototyping Warning (`audio-studio-mcp`):** `kanaworksai-hue/audio-studio-mcp` (MIT) + `sonicproof` QA **must NOT be installed in the cloud container**—it requires Apple Silicon or Windows with an NVIDIA GPU and downloads multi-GB model weights. If used on the Windows GTX 1650 PC, check model licensing before committing any output.

### 4.4 Camera, Cinematics, Sky, Audio & Devanagari Localization

| Subsystem | Approved Pure C# / Native Approach | Explicitly Skipped |
| :--- | :--- | :--- |
| **3rd-Person Combat & Lock-On Camera** | Hand-rolled Pure C# controller (`GodotPrompter/camera-system` patterns: lock-on framing, spring-arm occlusion, directional combat sway, hitstop shake, Mouse+KB + remappable Gamepad). | `ramokz/phantom-camera` (GDScript runtime nodes). |
| **In-Engine Cinematics & Subtitles** | Pure C# `CinematicDirector` driving `AnimationPlayer`, `Camera3D` rails/cranes, dynamic DOF, 2.39:1 letterbox, subtitle & squad-bark UI, and seamless cut-to-gameplay handoffs. | Pre-rendered `.mp4`/`.ogv` video files (bloat plain Git). |
| **Sky, Fog & Monsoon Lighting** | Poly Haven CC0 HDRIs + Godot 4.8 `WorldEnvironment`, Screen-Space Contact Shadows, Multi-Bounce AO, sky-reflected fog. | `TokisanGames/Sky3D` (GDScript runtime, night/wind bugs). |
| **Dynamic Audio** | Native `AudioStreamPlayer3D`, `AudioStreamInteractive` (stealth → combat → boss stems), 4.8 UI Theme sound events. | FMOD/Wwise (unnecessary native/CI overhead). |
| **Marathi / Hindi / English UI** | Built-in `TextServerAdvanced` (ICU + HarfBuzz) for Devanagari conjunct shaping, `.po` gettext files, editor pseudolocalization, 4.8 `Label` `resize_font_to_fit`. | Custom bitmap fonts or fixed-width boxes that clip Devanagari ligatures. |

---

## 5. Cloud Workspace Storage, Public-Repo & Per-Wave Release CI Guardrails

Because the development agent operates in a cloud Linux container with **15–17 GB total storage**, a **public plain-Git repository**, and **automated per-Wave Windows Release builds**, every workflow must obey these four rules:

1. **Lean Dev Container Footprint (No Export Templates Locally):** Install headless Linux binaries only (`.NET 10 SDK`, `Godot 4.8 .NET` headless/editor binary **without export templates**, `Blender 4.5 LTS` CLI, Python 3.11+). Prune caches (`dotnet nuget locals temp --clear`, `pip cache purge`) between Waves and fail/warn if free disk drops below **4 GB**.
2. **Public Plain-Git Asset & License Cap:** Every committed `.glb`, `.png`/`.webp`, `.ogg`, and runtime bake (`assets/baked/*.lmbake` / `*.exr`) must be **≤ 10 MB** (within a **2 GB total repo cap**) and have a verified **CC0 / MIT / Apache 2.0 / self-authored** entry in `docs/assets/ASSET_MANIFEST.md` and `LICENSES.md`—enforced by `tools/validate_docs_and_manifest.py` in CI. Never commit `.blend`, `.fbx`, `.psd`, uncompressed `.wav`, or non-redistributable packs. Back up excluded sources externally.
3. **CI & Per-Wave Windows Release Workflow (Zero LFS):**
   * `.github/workflows/ci.yml`: Uses `actions/checkout@v4` (**no** `lfs: true`), `chickensoft-games/setup-godot@v2` (`version: global.json`, `use-dotnet: true`, `include-templates: false`), runs `dotnet format --verify-no-changes`, `dotnet build -c Release` (zero warnings, `Meziantou.Analyzer`), `xUnit` `Core.Tests`, headless SceneTree + orphan-node tests, and `tools/validate_docs_and_manifest.py`.
   * `.github/workflows/release-windows.yml`: Triggered at the end of **every Wave (Waves 1–7)** with `include-templates: true` on the GitHub-hosted runner, exporting a ready-to-play **Windows x64 Release `.zip`** (`BladesOfTheDeccan-WaveX-win64.zip`) for immediate human playtesting on the reference Windows + GTX 1650 (4 GB VRAM) PC.
4. **Third-Party Skill & MCP Safety:** Review every skill/MCP before installing, pin it to a specific commit SHA, grant zero unnecessary secrets or write scopes, and never block a Wave waiting on a broken community MCP when plain `bpy` or Godot 4.8 C# solves the task directly.

---

## 6. Wave-by-Wave Stack Activation Schedule (Waves 1–7)

Do not install all skills and MCPs on Day 1. Activate each tool only when its Wave begins to keep agent context sharp and cloud disk usage minimal:

| Wave | Focus & Deliverable | Active Skills, MCPs & Engine Tools | Exit Gate & Per-Wave Windows Release |
| :--- | :--- | :--- | :--- |
| **Wave 1** | Repo bootstrap, 3-project `.sln`, `global.json`, practical Roslyn firewall (`Meziantou.Analyzer`), `.tres` contracts, `F3` telemetry overlay, plain-Git CI + per-Wave Windows Release workflow, Tier 1 CC0 fetch. | `dotnet` 10 CLI, Godot 4.8 headless, `Chickensoft.GoDotTest` v2.0.49+ (or 4.8 `gdUnit4Net` rc7+), `tools/fetch_cc0_assets.py` / `sozai-search-mcp`, headless Blender 4.5 LTS smoke test. | Green zero-warning CI (no LFS), verified 4.8 C# physics signatures, passing `xUnit` + SceneTree smoke test, ≥ 4.5 GB free disk, **Wave 1 Windows Release `.zip`**. |
| **Wave 2** | 4-directional combat + Streamlined Guard toggle, Mouse+KB & remappable Gamepad, *Talwar+Dhaal*, *Dandpatta*, *Firangi*, *Khanda*, `IMountController` interfaces, Sparring Courtyard greybox. | `godot-physics`, `physics-system`, `godot-terrain3d`, `Terrain3D` v1.1.0 C# bindings, native `Trail3D`, `IKModifier3D`, `camera-system` patterns. | 0 B/frame `_PhysicsProcess` GC allocs; high `Core.Tests` coverage; 60 FPS dueling on GTX 1650; **Wave 2 Windows Release `.zip`**. |
| **Wave 3** | Analytical `LightRegistry`, 3-stage guard perception, `AcousticBus`, cliff climb, *mashal* extinguishing, *Wagh Nakh* takedowns, modular 2 m-grid Sahyadri fort + Terrain3D hole → cave kit, wet-stone shaders. | `blender-agent-kit`, `EL4CTEO/blender-skills`, `godot-shaders`, `Material Maker` CLI / `MaterialPilot`, `vid2anim` (open *Mardani Khel* reference clips). | All modular `.glb` ≤ 10 MB; headless shader compile passes CI; ≥ 2 stealth + 1 assault routes verified; **Wave 3 Windows Release `.zip`**. |
| **Wave 4** | 4 instant *Mavla* squad commands, concentric Tier A (cap 20) / Tier B (`WorkerThreadPool` + `VatCrowdMultiMesh3D`) / Tier C pooling, 120+ fighter siege stress arena. | Blender 4.5 LTS `Godot_VAT_Blender_Tool`, Pure C# `VatCrowdMultiMesh3D`, `WorkerThreadPool`, `NavigationServer3D` (optional `DotRecast`). | **Locked ≥ 60 FPS & ≤ 3.0 GB VRAM** on GTX 1650 in Release export with 120+ fighters; zero orphan nodes; **Wave 4 Windows Release `.zip`**. |
| **Wave 5** | Playable **Rajgad 3D War Camp Hub** (4 stations), `CinematicDirector` (camera rails, DOF, letterbox, subtitles, squad barks, Codex), `AudioStreamInteractive`, versioned JSON saves, 3 difficulty presets. | `AudioStreamInteractive`, Pure C# `CinematicDirector`, optional `effekseer-vfx-skill` (`tools/vfx_lab/` authoring; Windows GPU smoke test for `EffekseerForGodot4`). | Full Menu → Hub → Mission → Debrief/Medals → Hub loop; zero GDScript in `res://`; all audio `.ogg` & license-verified; **Wave 5 Windows Release `.zip`**. |
| **Wave 6** | **Two Complete Launch Chapters:** **Ch. 1 (Torna & Rajgad)** + **Ch. 7 (Night of Sinhagad)** (full cutscenes, stealth/assault paths, courtyard siege, Udaybhan Rathod boss duel, Codex & medals). | `Ymir` / `TopoTopo` eroded Sahyadri heightmaps → `Terrain3D`, landmark Blender kits (Torna, Rajgad, Sinhagad), GPU-baked `LightmapGI` committed under `assets/baked/`. | Both chapters complete & playable end-to-end; `HISTORICAL_LEDGER.md` signed off; intermediate `.exr`/`.blend` pruned; **Wave 6 Windows Release `.zip`**. |
| **Wave 7** | GTX 1650 (4 GB VRAM) Low–Ultra preset tuning, Mip-level Texture Streaming sign-off, Marathi/Hindi Devanagari localization, accessibility & sensitivity review, Expansion Authoring Guide. | `TextServerAdvanced` (ICU + HarfBuzz), `.po` gettext, `resize_font_to_fit`, GitHub Actions Windows Release export. | Zero P0/P1 bugs, Devanagari verified without clipping, 2-hour soak test stable, tagged **v1.0 Windows Release `.zip`**. |

> **GPU Sign-Off Rule:** FPS targets, GTX 1650 VRAM ceilings, `LightmapGI` bakes, Effekseer render review, and combat/cinematic playtests cannot be signed off in the cloud Linux container. Run them on the Windows GTX 1650 playtest machine using the per-Wave Release `.zip` builds.