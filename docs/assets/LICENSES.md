# Asset License Register

This register records the license terms associated with manifest entries. Add the exact license label used in `ASSET_MANIFEST.md` before committing an asset. Human-approved Mixamo/commercial entries do not bypass provenance logging or file-size checks.

| License | Reference | Notes |
| --- | --- | --- |
| CC0 | https://creativecommons.org/publicdomain/zero/1.0/ | Public-domain dedication; verify the source asset's terms. |
| MIT | https://opensource.org/license/mit | Include the upstream copyright and permission notice where required. |
| Apache-2.0 | https://www.apache.org/licenses/LICENSE-2.0 | Include the upstream license and attribution notices where required. |
| Self-authored | Project records | Original procedural or manually authored project asset. |
| OFL-1.1 | https://openfontlicense.org/ | Noto fonts; retain the upstream OFL.txt with the font. |
| Mixamo (human-approved) | Human approval record | Lean runtime export only; raw Mixamo inputs stay in `incoming/`. |
| Commercial (human-approved) | Human approval record | Lean runtime export only; user retains repository/licensing compliance. |

## Wave 1B verified assets

| License | Asset path | Verification |
| --- | --- | --- |
| CC0 | `assets/textures/basalt/volcanic_rock_tiles_diff_2k.jpg` | Poly Haven MD5 `6ff2a89f363b6e8b42a984dc01a04244` matched. |
| CC0 | `assets/sky/qwantani_noon_puresky_1k.hdr` | Poly Haven MD5 `ecd559633c4a70e069ab3bdd2e9a58f8` matched. |
| OFL-1.1 | `assets/fonts/NotoSansDevanagari-Regular.ttf` | Pinned v2.007 full/ttf member; valid SFNT signature. |
| OFL-1.1 | `assets/fonts/OFL.txt` | Upstream license text from the pinned v2.007 tag. |
| Self-authored | `assets/blockout/wave1a_blockout_smoke.glb` | Blender 4.5.0 headless smoke; valid glTF 2.0 output. |

## Wave 2B Blender 4.5.0 LTS assets

| License | Asset path | Verification |
| --- | --- | --- |
| Self-authored | `assets/blockout/wave2_weapons.glb` | Headless Blender 4.5.0 bake in run `51894851607`; valid glTF 2.0, 32,932 bytes, four weapon roots and named sockets. |
| Self-authored | `assets/blockout/wave2_courtyard_props.glb` | Headless Blender 4.5.0 bake in run `51894949038`; valid glTF 2.0, 23,888 bytes, courtyard props and spawn/socket markers. |

## Wave 3A Tier 1 and Tier 2 assets

| License | Asset path | Verification |
| --- | --- | --- |
| CC0 | `assets/sky/qwantani_night_puresky_1k.hdr` | Poly Haven CC0 night HDRI, 1K HDR, 1,389,258 bytes; Tier 1 run `51904606761`. |
| CC0 | `assets/sky/satara_night_1k.hdr` | Poly Haven CC0 night HDRI, 1K HDR, 1,873,456 bytes; Tier 1 run `51904782865`. |
| CC0 | `assets/textures/basalt/volcanic_rock_tiles_arm_1k.jpg` | Poly Haven CC0 ARM PBR map, 1K JPG, 788,302 bytes; Tier 1 run `51904849445`. |
| CC0 | `assets/textures/basalt/volcanic_rock_tiles_nor_gl_1k.jpg` | Poly Haven CC0 OpenGL normal PBR map, 1K JPG, 1,069,838 bytes; Tier 1 run `51904915015`. |
| CC0 | `assets/textures/basalt/rocky_terrain_diff_1k.jpg` | Poly Haven CC0 wet-stone diffuse PBR map, 1K JPG, 905,179 bytes; Tier 1 run `51904981558`. |
| CC0 | `assets/textures/basalt/volcanic_rock_tiles_rough_1k.jpg` | Poly Haven CC0 roughness PBR map, 1K JPG, 158,928 bytes; Tier 1 run `51905045118`. |
| Self-authored | `assets/blockout/wave3_fort_kit.glb` | Blender 4.5.0 bake in run `51904512746`; valid glTF 2.0, 119,480 bytes, seven modules with LODs and convex proxies. |
| Self-authored | `assets/blockout/wave3_stealth_props.glb` | Blender 4.5.0 bake in run `51904676995`; valid glTF 2.0, 13,392 bytes, Wagh Nakh/mashal sockets. |
