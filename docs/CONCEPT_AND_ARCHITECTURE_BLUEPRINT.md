# Blades of the Deccan — Concept & Architecture Blueprint (v1.0)

> **Public Title:** *Blades of the Deccan*  
> **Internal Campaign Tagline:** *Shadows to Sovereignty*  
> **Target Engine & Runtime:** Godot 4.8-stable (.NET 10) — Pure C# Runtime, Zero GDScript  
> **Reference Playtest Hardware:** Windows PC — NVIDIA GeForce GTX 1650 (4 GB GDDR6 VRAM), 1080p @ 60 FPS Release Target  
> **Repository Visibility & Storage:** Public GitHub Repository — Plain Git (Zero GitHub LFS), Strict Redistributable-Only Asset Policy  
> **Document Status:** Authoritative Single Source of Truth (Architecture, Narrative, Combat, Cinematics, Pipeline & Guardrails)

---

## 1. Executive Summary & Architectural Invariants

*Blades of the Deccan* is a cinematic third-person historical action-stealth, *Mardani Khel* martial-arts dueling, and tactical warfare game set across 17th-century Maharashtra and South India (1646–1678). The player begins as a young highland *Mavla* scout (~18 in 1646) and rises through the ranks—**Scout → *Havaldar* → veteran *Subedar***—serving under Chhatrapati Shivaji Maharaj as Swarajya transforms from covert Sahyadri mountain raids into organized sieges and sovereign warfare.

**Foundation-First, Two-Complete-Chapters Launch Strategy:**
Development prioritizes building an **exceptionally solid, modular, data-driven engine core** (Waves 1–5) so new chapters, eras, weapons, enemies, and cavalry systems plug in cleanly via `.tres` resources without rewriting core code. On top of that foundation, the initial release ships **two complete, unforgettable, full-featured chapters**—**Chapter 1: Torna & Rajgad** and **Chapter 7: Night of Sinhagad**—plus the interactive **Evolving 3D War Camp Hub**. All remaining chapters across the 10-chapter / 3-Era saga are architected as plug-and-play expansion slots.

### 1.1 Non-Negotiable Technical Invariants

1. **Pure C# Runtime, Zero GDScript:** Every runtime gameplay script, UI controller, AI system, cinematic director, and project-authored editor tool is written in C# (.NET 10). Third-party editor-only GDScript (e.g., the `Terrain3D` editor dock) is permitted *only* when listed in an `addons/` allow-list and stripped from exported builds. Zero `.gd` files exist in shipping runtimes.
2. **Hexagonal (Ports & Adapters) Clean Architecture:** All deterministic gameplay rules, combat math, stealth suspicion models, spatial grids, squad tactics, mounted state interfaces, and save serialization live in `BladesOfTheDeccan.Core` with **zero dependency on `GodotSharp`**. Godot 4.8 serves strictly as the presentation, physics-query, animation, cinematic, and audio host (`BladesOfTheDeccan.Game`).
3. **Practical Zero-Warning Compiler Firewall:** `Nullable` enabled, `TreatWarningsAsErrors=true`, `.NET` built-in analyzers + `Meziantou.Analyzer`, and mandatory XML documentation (`CS1591`) on `BladesOfTheDeccan.Core` public APIs. Never weaken compiler rules or add `#pragma warning disable` to force a green build.
4. **Zero Runtime AI Dependencies:** All enemy duelists, stealth guards, *Mavla* squad formations, and battlefield crowds run 100% deterministic, offline C# algorithms.
5. **Public-Repo Plain-Git Asset Policy (Zero GitHub LFS):** The repository uses standard Git with **zero GitHub LFS**. Lean runtime assets default to ≤ 10 MB per file within a 2 GB total repo ceiling; `assets/baked/**/*.exr` is allowed up to **32 MB per file** (20 MB target). Tier 1 autonomous fetches are CC0/permissive only. Human-approved Mixamo merged `.glb` animation libraries and commercial-license runtime assets are permitted under `assets/` by the Wave 1A override, with source/license/approval logged. Raw Mixamo/commercial inputs and heavy authoring sources (`.blend`, raw `.fbx`, `.psd`, uncompressed `.wav`) stay strictly git-ignored under `incoming/` or external backup storage.
6. **Cloud Workspace Roles & Per-Wave Release Builds:** The authoring container is used for source editing, Python validation, and CI submission; its observed Wave 1A disk probe was 21 GB total with about 20 GB free. Godot export templates, compilation, tests, Windows exports, Tier 1 fetches, and Tier 2 Blender bakes run on **GitHub Actions**. A downloadable **Windows Release `.zip`** is produced at the end of *every completed* Wave for human playtesting on the reference GTX 1650 PC.

### 1.2 Authorized Language Boundaries

| Domain / Layer | Authorized Language | Architectural Boundary |
| :--- | :--- | :--- |
| **Core Simulation, Combat, Stealth, Squads, Saves** | **Pure C# (.NET 10)** — Zero `GodotSharp` | Multi-core safe, zero engine marshaling, sub-second `xUnit` tests. |
| **Godot Nodes, UI, Animation, Cinematics, Audio, Tools** | **C# (.NET 10 + `GodotSharp` 4.8.0)** | Single runtime language; full Roslyn analysis; zero GDScript bridges. |
| **Custom GPU VFX & Instanced Skinning** | **GDShader (`.gdshader`)** | Required by Godot's GPU pipeline for VAT crowd instancing, monsoon wetness, banner wind, and `Trail3D` ribbons. |
| **Offline Procedural Asset & Fetch Automation** | **Python 3 (`bpy` / REST CLI)** | Strictly offline tooling for headless Blender 4.5 LTS `.glb` synthesis, VAT baking, and CC0 API ingestion. |
| **Runtime Gameplay / Plugins** | **GDScript — Prohibited** | If a third-party addon ships GDScript helpers (e.g., VAT controller), extract only shaders/assets and rewrite the runtime controller in Pure C#. |

---

## 2. Game Concept, Narrative Design & Historical Campaign

### 2.1 Protagonist Arc & Narrative Model ("Historical Spine, Fictional Lens")

* **Protagonist Progression (1646–1678):** An **original highland *Mavla* from the Maval valleys** who begins as a **young scout (~18 years old)** during the 1646 capture of Torna, earns promotion to ***Havaldar*** during Era 2, and commands as a **seasoned *Subedar*** by Era 3 (Sinhagad 1670 onward)—reflecting the 32-year maturation of Swarajya through evolving armor, voice tone, and squad command authority.
* **Why an Original Protagonist:** Serving as a trusted field officer avoids subjecting Chhatrapati Shivaji Maharaj to repetitive trial-and-error stealth failures, ragdoll deaths, or game-over loops, while preserving deep historical reverence. It lets the player fight *alongside* Maharaj and legendary commanders (Baji Prabhu Deshpande, Tanaji Malusare, Suryaji Malusare, Netaji Palkar, Moropant Pingle).
* **Historical Spine, Fictional Lens:**
  * **Macro-History (Strict Fidelity):** Fort layouts, dates, political stakes, military tactics, and campaign outcomes follow verified historical records.
  * **Micro-Drama (Player Agency):** Reconnaissance, infiltration routes, squad brotherhood, tactical flanking, and personal stakes are experienced through the protagonist's eyes.
* **Chronicle vs. Folklore Separation:** Where 17th-century Marathi *bakhar* chronicles, Persian records, and English letters diverge (e.g., Torna/Rajgad 1645–1647 dates, or the revered Marathi *powada* ballad of the monitor lizard *Yashwanti* alongside rope-ladder scaling at Sinhagad), the in-game Codex and `docs/history/HISTORICAL_LEDGER.md` explicitly distinguish verified primary history from oral folklore.

### 2.2 Complete Immersive Cinematic Experience (In-Engine, Zero Video Bloat)

*Blades of the Deccan* targets an **unforgettable, film-grade historical presentation** delivered **100% in-engine** (zero multi-hundred-MB `.mp4` video files in Git):
* **Real-Time Choreographed Cutscenes:** Dedicated Pure C# `CinematicDirector` driving `AnimationPlayer` / `Camera3D` rail & crane tracks, dynamic depth-of-field, subtle 2.39:1 letterbox transitions, atmospheric fog/torch lighting shifts, and seamless cut-to-gameplay camera handoffs (zero jarring black-screen cuts).
* **Expressive Animations & Acting:** Blended combat, traversal, stealth takedown, and story-beat animations with `IKModifier3D` foot/hand grounding, weapon-draw choreography, and posture-driven idle states.
* **Dialogue, Subtitles & Diegetic Squad Barks:** Crisp, readable, customizable subtitles (English, Marathi Devanagari, Hindi Devanagari) with speaker tags, paired with reactive spatialized *Mavla* squad callouts (warning of archers, reacting to extinguished *mashals*, rallying with *"Har Har Mahadev!"*).
* **Rich Historical Codex:** Unlockable, cleanly formatted entries covering forts, weapons, *Mardani Khel* stances, commanders, and primary-source vs. folklore notes—accessible from the pause menu and War Table.

### 2.3 Launch Chapters (2 Complete Chapters) & 10-Chapter Expansion Roadmap

**Initial Release Scope:** **Chapter 1 (Torna & Rajgad)** and **Chapter 7 (Night of Sinhagad)** are built as **complete, end-to-end, fully polished chapters** (full cutscenes, multi-route stealth/assault paths, squad tactics, boss/climax encounters, replay medals, and Codex entries), connected through the **Evolving 3D War Camp Hub**. All other chapters remain pre-wired as plug-and-play `.tres` expansion slots:

| Status | Production Era | Chapter / Historical Milestone | Key Setting & Landmarks | Primary Gameplay Pillars & Experience |
| :--- | :--- | :--- | :--- | :--- |
| **LAUNCH (Complete)** | **Era 1: Foundations** (1646–1647) | **Ch. 1: Torna & Rajgad** | Torna (*Zunjar Machi*, *Budhla Machi*, *Bini Darwaja*, *Toranjai Temple*); Rajgad Foothills Hub | Young *Mavla* scout origin, vertical cliff traversal, stealth scouting, *Mardani Khel* combat & 4-command squad mastery, capturing Torna, and unlocking the **Rajgad Evolving 3D War Camp Hub**. |
| **LAUNCH (Complete)** | **Era 3: Sovereignty** (4 Feb 1670) | **Ch. 7: Night of Sinhagad** | Kondhana (Sinhagad) sheer cliff face, *Kalyan Darwaja*, *Pune Darwaja*, inner citadel | Veteran *Subedar* chapter: atmospheric nocturnal cliff scaling (rope ladders), stealth gate-breach, **full Tier A/B/C courtyard siege battle**, and a climactic shield-shatter boss duel vs. **Udaybhan Rathod** (*"Gad aala, pan Sinha gela"*). |
| *Expansion Slot* | Era 1 (Apr–May 1656) | **Ch. 2: Javali Forest Fort** | Javali *Vana Durg* jungle passes | Dense jungle stealth, ambush patrols, multi-route capture of Chandra Rao More's stronghold. |
| *Expansion Slot* | Era 1 (10 Nov 1659) | **Ch. 3: Battle of Pratapgad** | Pratapgad pavilion & forested ravines | **Phase 1:** Escort encounter—Maharaj confronts Afzal Khan and Jiva Mahala cuts down Sayyad Banda as tradition records while the player holds off retainers. **Phase 2:** Signal cannon + ravine ambush. |
| *Expansion Slot* | Era 2 (Jul 1660) | **Ch. 4: Panhala & Pavan Khind** | Panhala (*Andhar Bavadi*, *Ambarkhana*) → Ghod Khind | Monsoon stealth breakout (honoring Shiva Kashid), then narrow-pass horde defense with the *Dandpatta* alongside Baji Prabhu Deshpande. |
| *Expansion Slot* | Era 2 (5 Apr 1663) | **Ch. 5: Midnight at Lal Mahal** | Shaista Khan's Pune encampment & Lal Mahal | High-stakes urban stealth: imperial guard disguise, shadow-light evasion, silent takedowns, dark extraction. |
| *Expansion Slot* | Era 2 (5–13 Jan 1664) | **Ch. 6: Lightning on Surat** | Surat port, Tapti River, Surat Castle | Timed rapid-raid objectives, **playable *Bargir* cavalry** (via pre-architected `IMountController`), civilian target discipline. *(Footnote: main sacking spans 5–6 days within the 5–13 Jan window.)* |
| *Expansion Slot* | Era 3 (1672) | **Ch. 8: Plains of Salher** | Open plains below Salher Fort | Massive open-field battle (100+ combatants), **playable horseback combat**, cavalry flanking, breaking Mughal *Banduqchi* lines. |
| *Expansion Slot* | Era 3 (6 Jun 1674) | **Ch. 9: Raigad — Throne of Swarajya** | Raigad (*Gomukhi Maha Darwaja*, *Rajsadar*, *Meghdambari*) | Grand capital hub, royal dueling trials, war-council planning for the southern campaign. |
| *Expansion Slot* | Era 3 (1677–21 Aug 1678) | **Ch. 10: Siege of Vellore** | Vellore Fort & moat + Maratha **Sajra** & **Gojra** hill forts | Multi-stage siege warfare: hilltop batteries, repelling Bijapuri sorties, protracted blockade. |

### 2.4 The Evolving 3D War Camp Hub

Between missions, the player operates from a **playable 3D War Camp Hub** that evolves visually across eras (Era 1: Rajgad Foothills Outpost → Era 2: Mobile Ghat Camp → Era 3: Raigad Royal War Council) while preserving four consistent interactive stations:
1. **War Table:** Chapter/Era selector, reconnaissance intel, entry-route selection (cliff stealth, disguised gate, direct assault), difficulty selector, replay medals (*Shadow of the Ghats*, *Iron Wall*, *Lightning Raid*), and Codex archive.
2. **Armory:** Equip and inspect weapons (*Talwar+Dhaal*, *Dandpatta*, *Firangi*, *Khanda*, *Wagh Nakh*, *Bhaala*) and armor tiers (*Mavla* cloth → *Char-Aina* / *Chilkhata* mail).
3. **Barracks:** Inspect *Mavla* squad roster, formation doctrines, and era gear unlocks.
4. **Sparring Courtyard:** Always-open 1v1 and 1v3 live combat practice arena to master parries, 4-directional swings, and squad commands anytime.

### 2.5 Sahyadri Hill Fort Architecture as Level Design Grammar

Maratha *Giri Durg* engineering—inscribed on the UNESCO World Heritage List as the *Maratha Military Landscapes of India*—drives natural 3D stealth and siege level design:
* **Gomukhi Mahadarwaja (Cow-Mouth Gate):** Curved, blind-turn outer bastions creating authentic kill-zones and stealth-bypass puzzles.
* **Tiered *Machis* & *Balekilla*:** Stepped basalt plateaus enabling vertical cliff-scaling, rope-ladder insertions, and elevation sightlines.
* **Dindi / Chor Darwaja & *Andhar Bavadi*:** Concealed sally ports and subterranean cisterns built via Terrain3D hole-punching + modular Blender basalt cave/tunnel kits.

### 2.6 Mardani Khel Hybrid Combat, Squad Tactics & Arsenal

Combat fuses **Ghost of Tsushima** (lethal flow, crisp gold = parryable / red = unblockable telegraphs, hitstop impact frames, posture breaks, visceral finishers) with **Mount & Blade** (**4-directional attacks & blocks**—Left, Right, Overhead, Thrust—with footwork-momentum scaling and tactical squad orders). An optional **Streamlined Guard** accessibility toggle lets players switch from manual 4-way blocking to pure timing-based parries at any time.

* **4 Instant *Mavla* Squad Commands (`F1–F4` / Radial Wheel):**
  1. **Hold Chokepoint:** Tight shield-wall anchor on a gate, ridge, or corridor.
  2. **Flank / Ambush:** Split wedge to envelop engaged enemies from the side or rear.
  3. **Volley:** Ranged suppressive fire (bows / *Hetkari* matchlocks) on marked targets.
  4. **Shadow Stealth:** Low-profile crouch-follow, holding fire until the player initiates combat.
* **Data-Driven Difficulty Presets:** Three tunable `.tres` presets—**Story** (forgiving parry windows, lower enemy aggression), **Mavla** (balanced default), and **Swarajya** (lethal damage, tight directional parries, heightened guard perception).
* **Full Input Parity:** First-class **Mouse + Keyboard** and **remappable Gamepad** support from Wave 2 onward.

| Weapon Class | Historical Profile & Specs | Core Combat Role & Mechanical Identity |
| :--- | :--- | :--- |
| **Maratha Talwar + Dhaal** | Curved single-edged Wootz steel sabre (~85 cm) + buckler shield. | **Balanced Duelist:** Fast draw-cut chains, crisp directional shield deflections, high mobility. |
| **Firangi / Dhoop** | Long straight European steel blade (~90–100 cm) on Khanda basket hilt. | **Reach & Thrust Master:** Extended lunges and two-handed pommel-grip heavy thrusts punishing armored gaps. |
| **Dandpatta (Pata)** | Long straight double-edged blade fused into a steel forearm gauntlet. | **Crowd Control & Circular Parry:** Wide elliptical sweeps keep surrounding enemies at bay while the gauntlet deflects slashes. |
| **Khanda** | Wide double-edged straight sword (~95 cm) with basket guard. | **Posture Breaker:** Heavy hacking blows that cleave shields and stagger elite commanders (essential vs. Udaybhan Rathod). |
| **Wagh Nakh & Bichuwa** | Concealed palm-mounted steel tiger claws + S-shaped dagger. | **Stealth & Visceral Finishers:** Silent takedowns and posture-broken finishers. |
| **Bhaala (Spear) & Hetkari Support** | Throwing/thrusting spear; *Hetkari* matchlock (*Toradar*) & bow support. | **Ranged & Anti-Formation:** Interrupts rampart *Banduqchi* or charging elites; timed squad volleys. |

* **Horseback Combat Architecture (Plug-and-Play Future Expansion):** `BladesOfTheDeccan.Core` defines clean `IMountController` and mounted combat state-machine interfaces in Wave 2/4 so playable *Bargir* cavalry plugs cleanly into future expansion chapters (Ch. 6 Surat, Ch. 8 Salher) without blocking the 2 complete launch chapters on a commercial horse+rider rig.
* **Armor & Stealth Weight Coupling:** Light *Mavla* cotton minimizes footstep noise and maximizes climb speed; commander armor (**Char-Aina**, **Top** helmet, **Dastana**, **Chilkhata** mail) boosts slash resistance at the cost of louder footsteps and higher stamina drain.

### 2.7 Authentic Diegetic War Soundscape

Authentic Maharashtrian war instruments act as **diegetic tactical telegraphs**, minimizing HUD clutter:
* **Tutari / Ranashinga:** Ambush triggers, squad flank orders, battle phase shifts, commander arrivals.
* **Shankha (Conch):** Dawn fort assaults and sacred rallies.
* **Nagada, Dhol-Tasha & Halgi:** Adaptive percussion stems driving stealth → combat → boss intensity via `AudioStreamInteractive`.
* **Spatialized War Cries (*"Har Har Mahadev!"*):** Allied squad morale surges and charges.

---

## 3. Software & Engine Architecture

### 3.1 Multi-Project Solution Topology (3-Project `.sln`)

Splitting pure simulation away from Godot Node scripts enables sub-second `dotnet test` execution, safe multi-threaded worker jobs over plain C# structs, and complete avoidance of Godot 4.8's cross-assembly inheritance trap (`godot#124939`: deriving a script class from an assembly built against 4.7 bindings raises `CS0117`).

| Project / Assembly | SDK & Target | Allowed Dependencies | Responsibilities |
| :--- | :--- | :--- | :--- |
| **`src/BladesOfTheDeccan.Core`** | `Microsoft.NET.Sdk` (`net10.0`) | **Zero `GodotSharp`**. Pure BCL + `System.Numerics`. | 4-directional combat & posture math, weapon frame-data state machine, `IMountController` contracts, stealth suspicion & acoustic propagation, 3D spatial hash grid, 4-command squad AI, campaign/hub progression, versioned JSON save models. |
| **`src/BladesOfTheDeccan.Game`** | `Godot.NET.Sdk` (4.8.0 via `global.json`, `net10.0`) | `BladesOfTheDeccan.Core`, `GodotSharp` 4.8.0 | All Godot Node/Resource scripts: `CharacterBody3D` controllers, `AnimationTree` + `IKModifier3D`, `Trail3D`, non-allocating physics bridges, `VatCrowdMultiMesh3D`, `Terrain3D` C# bridge, `CinematicDirector`, War Hub UI, `F3` telemetry overlay, audio manager. |
| **`tests/BladesOfTheDeccan.Core.Tests`** | `Microsoft.NET.Sdk` (`net10.0`) | `Core`, `xUnit` | Sub-second unit and property tests covering directional combat, parry/posture windows, difficulty presets, stealth suspicion, squad orders, spatial queries, and save migration. |
| **`src/BladesOfTheDeccan.Game/test/`** *(folder inside Game, not a 4th project)* | Compiled into `Game` in Debug/Test builds; excluded from Release | `Chickensoft.GoDotTest` 2.0.54 | Headless SceneTree integration tests, simulated input, signal disconnect audits, and **orphan node leak detection**. *(Fallback only after a reported CI failure: `gdUnit4Net` 5.1.0-rc7+, which carries the `CS0117` fix.)* |

### 3.2 Core Engine Stack Decisions

| Subsystem | Approved Technology | Architectural Notes & Pitfalls |
| :--- | :--- | :--- |
| **3D Physics** | **Godot 4.8 Bundled Jolt Physics 5.6.0** | Default 3D physics engine; zero plugins needed. **Pitfalls:** (1) Enable `physics/jolt_physics_3d/simulation/areas_detect_static_bodies` if `Area3D` detects `StaticBody3D`; (2) `HeightMapShape3D` collides only from the top—caves require solid interior collision meshes; (3) account for Jolt convex radius margin on tight fort doorframes; (4) use vertex `.gdshader` instead of `SoftBody3D` for banners/cloaks. |
| **Terrain & Foliage** | **Terrain3D v1.1.0 (C# Bindings)** | Compiled C++ GDExtension with C# bindings; supports 32 PBR textures, paintable monsoon wetness, `Terrain3DInstancer` foliage, and Jolt `FLT_MAX` hole punching. |
| **Caves, Tunnels & Breaches** | **Terrain3D Holes + Modular Blender Basalt Kits + Jolt Pre-Fractured Breaches** | **`Zylann/godot_voxel` is rejected** (no native C# API; unnecessary for fort/cave geometry). |
| **Navigation & Avoidance** | **Built-in `NavigationServer3D` (Recast + RVO2)** | Async navmesh baking + `NavigationLink3D` for ladders, stairs, and ramparts. **`DotRecast` (NuGet)** is an optional Pure C# upgrade if dynamic TileCache streaming is needed later. |
| **Weapon Trails & VFX** | **Native `Trail3D` + Lightweight `GPUParticles3D`** | `Trail3D` renders world-space sword arcs with zero custom mesh builders. `EffekseerForGodot4` is conditional only after passing a Windows desktop smoke test with a thin Pure C# wrapper. |
| **Crowd Rendering (100+ Troops)** | **Pure C# `VatCrowdMultiMesh3D` + Blender 4.5 LTS `Godot_VAT_Blender_Tool`** | **Replaces `OpenVAT` (broken on Blender 5.x).** Bake VATs in Blender 4.5 LTS (< 8,192 verts ceiling; target 1.5k–3k tris). Extract `.gdshader` + VAT textures/JSON (`assets/baked/*.exr`); drive `MultiMeshInstance3D` from Pure C# with `PhysicsInterpolationMode = Off`. |
| **Localization (Marathi / Hindi)** | **`TextServerAdvanced` (HarfBuzz + ICU) + Gettext (`.po`)** | Enables accurate Devanagari conjunct shaping without clipping; use `resize_font_to_fit` and editor pseudolocalization. |

### 3.3 Subsystem 1: Mardani Khel Combat, Cinematics & Animation

* **100% Data-Driven Contracts (`.tres`):** `WeaponData`, `AttackMoveData`, `EnemyArchetype`, `SquadUnitData`, `DifficultyPreset`, and `MissionManifest` are authored as `[GlobalClass] public partial class : Resource`. At load time, `Game` converts them into immutable `readonly record struct` descriptors passed into `Core`. Adding a new weapon, enemy, or chapter requires **zero edits to Core C#**.
* **Zero-Allocation Hit Sweeps:** Active attack frames sweep segments between previous and current blade socket positions using Godot 4.8's non-allocating `PhysicsDirectSpaceState3D` query APIs with pre-allocated reusable parameter/result objects disposed in `_ExitTree()`. *(Verify exact generated `GodotSharp 4.8.0` C# method signatures—e.g. `IntersectRayInto` / `IntersectShapeInto`—at M0 before locking ADR-0002.)*
* **Animation & Retargeting Contract:** Standardized humanoid `SkeletonProfileHumanoid` / `GeneralSkeleton` retargeting via `BoneMap`, standardized sockets (`socket_hand_r`, `socket_hand_l`, `socket_back`, `socket_hip`), `AnimationTree` state machines, `IKModifier3D` (`TwoBoneIK3D` / `FABRIK`), and `Trail3D` ribbons.

### 3.4 Subsystem 2: Stealth, Analytical Lighting & Acoustics

* **Zero GPU Viewport Readback:** Stealth light exposure is computed analytically via a Pure C# `LightRegistry` (directional sun/moon vectors, torch `OmniLight3D` radii/falloffs, and non-allocating shadow-occluding raycasts), avoiding GPU readback stalls.
* **3-Stage Guard Perception:** Unaware → Suspicious (investigates last known sight/sound) → Alerted (combat + local alarm propagation).
* **Acoustic Bus:** Footsteps, armor weight class, sword clashes, *Toradar* gunshots, and *Tutari* horn calls emit typed `AcousticEvent` structs into `Core`'s spatial hash grid, attenuated by distance and monsoon rain ambient noise.

### 3.5 Subsystem 3: Concentric Tiered 100+ Soldier Battles

To sustain 100–250+ simultaneous combatants at 60 FPS on the reference GTX 1650 (4 GB VRAM), battles use concentric distance tiering with pooled swaps:

| Battlefield Tier | Distance Band & Target Count | CPU Simulation Execution | GPU Rendering & Navigation |
| :--- | :--- | :--- | :--- |
| **Tier A: Hero Duelists** | **0–18 m** (Hard cap: **20** active) | Full *Mardani Khel* state machine, directional parry/posture AI, combat token coordinator limiting unfair off-screen strikes. | Pooled `CharacterBody3D` + `Skeleton3D` + `AnimationTree` + `NavigationAgent3D` (`NavigationLink3D` for ladders/ramparts). |
| **Tier B: Active Mid-Field Ranks** | **18–55 m** (~40–80 active) | Pure C# `SoldierSimRecord` struct arrays stepped in parallel via `WorkerThreadPool.AddGroupTask()` (spatial-grid avoidance, formation steering, melee/volley exchange math). | Pure C# `VatCrowdMultiMesh3D` driving `MultiMeshInstance3D` + Blender 4.5 LTS VAT `.gdshader` (1.5k–3k tris target, 1–4 draw calls per archetype). |
| **Tier C: Distant Battalions** | **55–150 m** (~50–150+ active) | Low-frequency (2 Hz) squad-level tactical block updates in `Core`. | Low-poly VAT proxies or `Sprite3D` impostors managed by `visibility_range_begin/end` with hysteresis margins, culled behind fort walls via `OccluderInstance3D`. |

* **Hysteresis Pooling & Overflow Rule:** When a Tier B soldier crosses inside 18 m (with a 2 m exit hysteresis band at 20 m), `CrowdBridge` claims a pre-warmed Tier A `CharacterBody3D` from the pool and hides its `MultiMesh` slot via a zero-scale transform. If >20 soldiers are inside 18 m, Tier A promotes by priority (**engaged with player → on-screen → nearest**); overflow soldiers remain in Tier B and cannot strike the player.

### 3.6 Rendering Configuration, `F3` Telemetry & GTX 1650 (4 GB VRAM) Budgets

* **Renderer:** **Forward+** (D3D12 / Vulkan on Windows) with **AgX** or **Filmic** tonemapping configured before light/glow tuning, plus scalable **Low / Medium / High / Ultra** presets.
* **Godot 4.8 Features:** Enable **Multi-bounce Ambient Occlusion**, **Screen-Space Contact Shadows**, and baked **LightmapGI** for fort interiors/courtyards (baked on a physical GPU machine and committed under `assets/baked/`). Test **Mip-level Texture Streaming** (`rendering/textures/streaming/enabled`) specifically for 4 GB VRAM safety on GTX 1650.
* **Built-In `F3` Live Telemetry Overlay:** Toggleable in Debug and Release builds, displaying FPS, frame time (ms), CPU/GPU time, draw calls, rendered triangles, VRAM usage (MB), active Tier A/B/C counts, and managed GC allocations.
* **Reference Hardware Engineering Targets (Windows, NVIDIA GTX 1650 4 GB GDDR6, 1080p @ 60 FPS — Medium/High Preset, Release Build):**

| Resource / Subsystem | Target Budget (GTX 1650 4 GB, 1080p @ 60 FPS) | Enforcement Mechanism |
| :--- | :--- | :--- |
| **Total Frame Time** | **≤ 16.6 ms** (CPU ≤ 8 ms, GPU ≤ 12 ms) | Validated strictly in **Windows Release exports** on the GTX 1650 playtest PC. |
| **VRAM Footprint** | **≤ 3.0 GB** (strict 1 GB headroom under 4 GB cap) | 1K props / 2K hero & fort surfaces (VRAM-compressed), Mip-level Texture Streaming, `F3` VRAM monitor. |
| **Draw Calls (incl. Shadows)** | **≤ 700** (Fort) / **≤ 1,000** (100+ Battle) | `MultiMeshInstance3D` for foliage, props, and Tier B/C VAT troops; merged static fort kits. |
| **Visible Triangles** | **≤ 1.2M–2.0M** rendered triangles | Import-time Mesh LODs + `visibility_range` HLOD proxies + baked `OccluderInstance3D` wall occluders. |
| **Dynamic Shadow Lights** | **1 Directional + ≤ 2–4 Local** active | Non-shadow-casting Forward+ clustered `OmniLight3D`s for ambient torches. |
| **Steady-State GC Allocs** | **0 B/frame** in `_PhysicsProcess` hot paths | Pooled objects, Godot 4.8 non-allocating physics queries, cached `static readonly` `NodePath`/`StringName`. |

---

## 4. Three-Tier Hybrid Asset Pipeline (Public-Repo Compliant)

* **Tier 1 — Autonomous Permissive Fetching (manual GitHub Actions workflow):**
  * Basalt rock, mud, foliage, wood, and skybox HDRIs are fetched via Poly Haven, ambientCG, or `sozai-search-mcp` with strict **CC0 / `redistributable_only`** filters, capped at 1K–2K. The OFL **Noto Sans Devanagari Regular** font is also Tier 1 and is fetched from the versioned `notofonts/devanagari` release. Outputs are auto-logged in `docs/assets/ASSET_MANIFEST.md` and `docs/assets/LICENSES.md`.
* **Tier 2 — Headless Procedural Authoring (manual GitHub Actions Blender 4.5 LTS job):**
  * The runner downloads and verifies Blender 4.5 LTS before executing `bpy` recipes for modular 2 m-grid Sahyadri basalt fort kits (*Gomukhi Mahadarwaja*, bastions, crenellations, cave/tunnel kits), historical weapons, eroded Sahyadri heightmaps (16-bit PNG/R16 + wetness masks), and VAT crowd bakes. Headless QA verifies triangle budgets, texel density (512 px/m), and lean output sizes. Weapon sockets are agent-owned Tier 2 work.
* **Tier 3 — Curated Hero, Animation & Regional Audio Assets (Override Applied):**
  * **Permitted committed runtime exports:** CC0/MIT/Apache-2.0/self-authored assets, plus **human-approved Mixamo merged `.glb` animation libraries and commercial-license runtime assets** under `assets/`. Every entry requires source, license, and explicit human-approval metadata in the manifest/license registers. Raw Mixamo/commercial inputs remain strictly git-ignored under `incoming/`.
  * **Wave timing:** Mavla base rigs/combat clips and boss/commander rigs use clean procedural/blockout placeholders through Waves 2–4 and become hard blockers before Wave 5B/6A. A headless Blender merge helper (`tools/merge_mixamo_to_glb.py`) will be added when raw Mixamo clips are supplied. Maharashtrian war-instrument stems (*Tutari*, *Nagada*, *Dhol-Tasha*, *Shankha*) remain human-curated or self-authored `.ogg` assets.
  * `tools/validate_docs_and_manifest.py` enforces provenance, the 10 MB default, the 32 MB baked-EXR exception, and disk/repo caps. It does **not** hard-fail CI solely for human-approved Mixamo/commercial runtime tags.

---

## 5. Build Configuration, Static Analysis & Code Quality Guardrails

### 5.1 SDK Pinning (`global.json`)

```json
{
  "sdk": {
    "version": "10.0.100",
    "rollForward": "latestFeature"
  },
  "msbuild-sdks": {
    "Godot.NET.Sdk": "4.8.0"
  }
}
```
*(Keep `<Project Sdk="Godot.NET.Sdk">` unversioned in `.csproj` so `global.json` remains the single version authority.)*

### 5.2 Practical Zero-Warning Compiler Firewall (`Directory.Build.props`)

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>

    <!-- Zero-Warning Compiler Firewall -->
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisMode>Recommended</AnalysisMode>
    <AnalysisLevel>latest-Recommended</AnalysisLevel>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <Deterministic>true</Deterministic>
  </PropertyGroup>

  <ItemGroup>
    <!-- Single curated analyzer pack to prevent colliding Godot [Export] false positives -->
    <PackageReference Include="Meziantou.Analyzer" Version="3.0.362" PrivateAssets="all" IncludeAssets="runtime; build; native; contentfiles; analyzers" />
  </ItemGroup>
</Project>
```
*(Enable `<GenerateDocumentationFile>true</GenerateDocumentationFile>` specifically inside `src/BladesOfTheDeccan.Core/BladesOfTheDeccan.Core.csproj` so `CS1591` enforces mandatory XML docs on all Core public APIs without cluttering Godot Node boilerplate.)*

### 5.3 Strict Style & Source-Generator Exclusions (`.editorconfig`)

Place `.editorconfig` at the repository root with `root = true`, UTF-8, LF line endings, 4-space indentation for C#/XML (2-space for JSON/YAML), file-scoped namespaces, `I`-prefixed interfaces, `_camelCase` private fields, and explicit exclusions for Godot's generated files:

```ini
[**/Godot.SourceGenerators/**]
generated_code = true

[**/obj/**]
generated_code = true
```

### 5.4 The 10 Commandments of Godot 4.8 C# Code Quality

1. **Zero Godot Dependencies in Core:** `BladesOfTheDeccan.Core` never references `GodotSharp`; all math uses `System.Numerics`.
2. **Symmetric Signal Lifecycle:** Every `+=` subscription pairs with `-=` in `_ExitTree()`, uses named handler methods (never capturing lambdas), and guards callbacks with `IsInstanceValid()`.
3. **Zero-Allocation Hot Paths:** Ban per-frame reference allocations, allocating LINQ, string concatenation, boxing, and allocating space-state calls inside `_Process`/`_PhysicsProcess`; use non-allocating physics queries, pooled arrays/spans, and `static readonly` `StringName`/`NodePath`.
4. **Deterministic Native Disposal:** Prefer BCL collections (`List<T>`, `Dictionary<TKey, TValue>`, spans); dispose any `Godot.Collections` or reusable native query wrappers in `_ExitTree()` or `using`.
5. **Strict SceneTree Thread Isolation:** Worker jobs (`WorkerThreadPool`, `Parallel.For`) mutate *only* pure C# structs in `Core`; all Node, `Transform3D`, `MultiMesh`, and audio updates run on the main thread (or via `CallDeferred`).
6. **Zero Fragile Relative Node Paths:** Prohibit `GetNode("../../UI/HealthBar")`. Bind intra-scene children via `[Export]` references (validated in `_Ready()`) and cross-system communication via typed C# interfaces or event buses.
7. **`[Tool]` & `[GlobalClass]` Reload Safety:** Custom data classes inherit `Resource`, declare `[GlobalClass]` in a matching-name `partial` class, store persistent settings in `[Export]` properties, and rebuild transient caches in `_Ready()`.
8. **Low Complexity & Single Responsibility:** Enforce compact, single-purpose state and controller classes instead of monolithic god-scripts.
9. **Test-First Core & Zero Orphan Nodes:** Every combat rule, stealth equation, and squad transition ships with `xUnit` tests in `Core.Tests`; every scene controller ships with a SceneTree test proving zero orphan nodes on teardown.
10. **Release-Only Performance Sign-Off:** Validate all GTX 1650 frame-time and VRAM targets strictly in exported Windows Release builds.

---

## 6. Repository Strategy, Cloud Disk Hygiene & Per-Wave Release CI

### 6.1 Plain-Git Asset Policy (Zero GitHub LFS, Public Repo)

* **Tracked in Standard Git (≤ 10 MB default per file, 2 GB total repo cap):** All code (`.cs`, `.csproj`, `.gdshader`, `.py`), Godot text scenes/resources (`.tscn`, `.tres`, `.import`, `.uid`), documentation (`docs/**/*.md`), lean runtime binary assets (`.glb`, 1K–2K `.png`/`.webp`, `.ogg`, and human-approved runtime exports under the override), and **runtime bake outputs** under `assets/baked/` (`.lmbake`, lightmap `.exr`, VAT offset `.exr`). Baked `assets/baked/**/*.exr` files may be up to **32 MB each** (20 MB target); all other tracked files retain the 10 MB cap.
* **Excluded via `.gitignore` (Never Committed):** `.godot/`, `.hotswap/`, `bin/`, `obj/`, `TestResults/`, `*.user`, `incoming/`, `assets/raw_mixamo/`, `assets/source_blend/` (`*.blend`, `*.blend1`, `*.psd`, `*.tif`, uncompressed `*.wav`), and `*.exr` **except** under `assets/baked/` (`*.exr` followed by `!assets/baked/**/*.exr`).
* **External Source Backup (Mandatory):** Back up `.blend`, `.psd`, and raw mocap sources externally before deleting local copies.

### 6.2 Cloud Workspace Disk Budget and Role Split

The Wave 1A probe observed **21 GB total / about 20 GB free** in the authoring container, so the earlier 15–17 GB estimate is not a current hard limit. The container remains authoring + Python validation + CI submission only; it does not install .NET/Godot/Blender or export templates. GitHub Actions runners perform restore, builds, tests, Windows exports, Tier 1 fetches, and Tier 2 Blender bakes. The Windows GTX 1650 PC is used only for per-Wave playtesting and Wave 6 GPU LightmapGI bakes.

| Storage Consumer | Target Footprint | Hygiene Rule |
| :--- | :--- | :--- |
| **CI toolchains and export templates** | Runner-local; not committed | Keep templates off the authoring container and prune runner caches between Waves. |
| **Git Repo + Working Tree + `.godot/` Import Cache** | ≤ 2 GB tracked repo; 1K–2K runtime textures | Enforce plain-Git caps and clean stale `bin/`/`obj/` between Waves. |
| **NuGet, Python/pip & Build Artifacts** | Runner-local | Prune caches and clean stale build outputs between Waves. |
| **Free Headroom (Builds, Temp Bakes)** | **≥ 4.5–6.0 GB** | Validator warns below 6 GB and fails below the configured 4 GB minimum. |

### 6.3 Automated Per-Wave Windows Release Builds (GitHub Actions)

At the completion of **every Wave (Waves 1–7)**, the manually dispatched Release workflow (`.github/workflows/release-windows.yml`, wave input) runs on GitHub Actions so Wave 1A cannot emit a premature playtest build. It:
1. Checks out the repo without LFS (`actions/checkout@v4`).
2. Installs Godot 4.8 .NET **with export templates** on the GitHub-hosted runner (zero disk cost to the cloud dev container).
3. Runs `dotnet format --verify-no-changes`, `dotnet build -c Release`, `xUnit`, SceneTree/orphan-node tests, and `tools/validate_docs_and_manifest.py` (enforcing size caps, provenance, and disk headroom; baked EXR exception per ADR-0003).
4. Exports a ready-to-play **Windows x64 Release `.zip`** (`BladesOfTheDeccan-WaveX-win64.zip`), asserts zero `.gd` files in the archive, and uploads it as a GitHub Actions Artifact for immediate human playtesting on the Windows + GTX 1650 PC.

---

## 7. Phased Implementation Roadmap (7 Waves: Rock-Solid Core → 2 Complete Chapters → Release)

Waves 1–5 lock down the **entire reusable engine, combat, stealth, squad, battlefield, cinematic, and War Hub foundation**. Wave 6 delivers **both complete launch chapters**, and Wave 7 hardens performance, Marathi/Hindi localization, and Release polish. **Every Wave ends with an automated Windows Release `.zip` build and human playtest sign-off.**

| Wave | Focus & Deliverable | Asset Tier Focus | Hard Exit Gate & Per-Wave Windows Release |
| :--- | :--- | :--- | :--- |
| **Wave 1: Foundation & Guardrails** | Repo bootstrap, `docs/` hierarchy + ADRs `0001–0005`, `AGENTS.md`, 3-project `.sln`, `global.json`, `Directory.Build.props`, `.editorconfig`, `.tres` data contracts, `F3` telemetry overlay, plain-Git CI + per-Wave Windows Release workflow. | **Tier 1:** First CC0 basalt/sky/terrain pull (1K–2K). | Green zero-warning CI (no LFS), passing `xUnit` + SceneTree smoke test, verified Godot 4.8 C# physics signatures, verified headless Blender 4.5 LTS `.glb` export, **Wave 1 Windows Release `.zip`**. |
| **Wave 2: Hybrid Combat, Input & Camera Core** | Responsive 3rd-person camera (Mouse+KB + remappable Gamepad), 4-directional attacks/blocks + Streamlined Guard toggle, gold/red telegraphs, posture break, hitstop, *Talwar+Dhaal*, *Dandpatta*, *Firangi*, *Khanda*, `IMountController` interfaces, `AnimationTree` + `IKModifier3D`, `Trail3D`, Sparring Courtyard greybox (1v1 & 1v3). | **Tier 2:** Headless Blender weapons & courtyard blockout; procedural/blockout humanoid rig and combat clips through Wave 4. **Tier 3 human inputs are not Wave 2 blockers.** | High `xUnit` coverage on `Core` combat state machine; 0 B/frame `_PhysicsProcess` GC allocs; responsive 60 FPS dueling on GTX 1650; **Wave 2 Windows Release `.zip`**. |
| **Wave 3: Vertical Stealth, Fort Grammar & Caves** | Analytical `LightRegistry` (zero GPU readback), 3-stage guard perception, `AcousticBus`, rope/cliff climbing, *mashal* extinguishing, *Wagh Nakh* takedowns, modular 2 m-grid Sahyadri fort + Terrain3D hole → basalt cave kit, wet-stone shaders. | **Tier 1:** Night/monsoon HDRIs & stone PBR. **Tier 2:** Modular Sahyadri fort/cave kit (*Gomukhi*, *Chor Darwaja*, *Toffkhaana*). | Stealth tests pass in CI; headless shader compile passes; ≥ 2 stealth + 1 assault routes verified; **Wave 3 Windows Release `.zip`**. |
| **Wave 4: Squad Tactics & 100+ Soldier Battlefield** | 4 instant *Mavla* squad commands (*Hold Chokepoint*, *Flank/Ambush*, *Volley*, *Shadow Stealth*), concentric Tier A (cap 20) / Tier B (`WorkerThreadPool` + Pure C# `VatCrowdMultiMesh3D`) / Tier C pooling, 120+ fighter siege stress arena. | **Tier 2:** Blender 4.5 LTS VAT bakes (1.5k–3k tris, 4 archetypes) + saffron banner vertex shader. | **Locked ≥ 60 FPS & ≤ 3.0 GB VRAM** on GTX 1650 in Windows Release export with 120+ fighters; zero orphan nodes on teardown; **Wave 4 Windows Release `.zip`**. |
| **Wave 5: Evolving War Hub, Cinematics & Soundscape** | Playable **Rajgad 3D War Camp Hub** (War Table, Armory, Barracks, Sparring Courtyard), `CinematicDirector` (camera rails, DOF, letterbox, subtitles, diegetic squad barks, Codex), `AudioStreamInteractive` (*Tutari*, *Nagada*, *Shankha*), versioned JSON save/load, 3 difficulty presets. | **Tier 2:** War Hub stations & props. **Tier 3:** Open/self-authored *Tutari*, *Nagada*, *Shankha* `.ogg` stems. | Complete Menu → Hub → Mission → Debrief/Medals → Hub loop; zero GDScript in `res://`; **Wave 5 Windows Release `.zip`**. |
| **Wave 6: Two Complete Launch Chapters** | **Complete Ch. 1 (Torna & Rajgad):** origin cutscenes, vertical cliff ascent, stealth scouting, squad tutorial, Torna capture, Rajgad Hub unlock. **Complete Ch. 7 (Night of Sinhagad):** nocturnal cliff climb, stealth gate-breach, full Tier A/B/C courtyard siege, climactic **Udaybhan Rathod** boss duel, full Codex & replay medals. | **Tier 2:** Torna, Rajgad & Sinhagad landmark kits, eroded Terrain3D Sahyadri heightmaps. **Tier 3:** Commander armor & boss rigs (public-repo compliant). | Both chapters playable end-to-end as complete, cinematic, high-replay experiences; `HISTORICAL_LEDGER.md` signed off; **Wave 6 Windows Release `.zip`**. |
| **Wave 7: Polish, Marathi/Hindi Localization & Release** | GTX 1650 (4 GB VRAM) profiling across Low–Ultra presets, Mip-level Texture Streaming sign-off, Marathi/Hindi Devanagari localization (`TextServerAdvanced` + `.po`), accessibility & sensitivity review, Expansion Authoring Guide (so Ch. 2–6 & 8–10 drop right in). | Final LOD polish, audio mastering, store key art. | Zero P0/P1 defects, 100% green CI, Devanagari verified without clipping, 2-hour soak test stable, tagged **v1.0 Windows Release `.zip`**. |