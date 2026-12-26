# Wave 4A Blender VAT Bakes

Manual workflow: `.github/workflows/wave4a-blender-bakes.yml` (Blender 4.5.0 LTS).
All outputs are original self-authored procedural bakes; raw authoring inputs remain in gitignored `incoming/`.
Triangle counts are measured from the exported glTF primitives; texture dimensions and hashes are measured from the binaries.

| Asset | Role | Triangles | Texture | Bytes | SHA-256 | License / provenance |
| --- | --- | ---: | --- | ---: | --- | --- |
| `assets/blockout/wave4a_mavla_swordsman.glb` | VAT archetype | 1608 | assets/textures/vat/wave4a_mavla_swordsman_vat.png (512x768) | 160248 | `97922a7fc7e349b89c59b96e1152d773ef8061621f612bc3b264a381d797fe72` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |
| `assets/textures/vat/wave4a_mavla_swordsman_vat.png` | Crowd support asset | — | 512x768 RGBA | 19432 | `95abb9bec4038dee8aa991afa81870ae6f7fc7c8c5bfa824e3b4f57e4cd92a88` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |
| `assets/blockout/wave4a_mavla_ranged.glb` | VAT archetype | 1600 | assets/textures/vat/wave4a_mavla_ranged_vat.png (512x768) | 153304 | `2b31750223be265cbf7451c205d7f98395bf47ec44992b5fa8f8a4091b1afcc2` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |
| `assets/textures/vat/wave4a_mavla_ranged_vat.png` | Crowd support asset | — | 512x768 RGBA | 21784 | `9b2421a91870897ad57e480fe6542671c9cd19d436ead299adb297dd7d27ad35` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |
| `assets/blockout/wave4a_enemy_swordsman.glb` | VAT archetype | 1604 | assets/textures/vat/wave4a_enemy_swordsman_vat.png (512x768) | 157488 | `6cba51e1797809bc455208c5e716b0a2cedfdee0182d7d2994824f81a4d7bb22` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |
| `assets/textures/vat/wave4a_enemy_swordsman_vat.png` | Crowd support asset | — | 512x768 RGBA | 20696 | `ebdb07ef2de58970d4674b11fcc4d410a3d501d68e2e05fd741558ec1ef58959` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |
| `assets/blockout/wave4a_enemy_spearman.glb` | VAT archetype | 1608 | assets/textures/vat/wave4a_enemy_spearman_vat.png (512x768) | 160264 | `1ec91cd0e90d09b8c1d6a1128f5368cb6df05fd77e70e36ba83a6080c0a5174c` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |
| `assets/textures/vat/wave4a_enemy_spearman_vat.png` | Crowd support asset | — | 512x768 RGBA | 19971 | `1b9c54bb483395f7599e327a466c08b55b2c0302f4209eefa4cad0fde6249eea` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |
| `assets/blockout/wave4a_bhagwa_banners.glb` | Crowd support asset | — | procedural geometry | 12612 | `591cdfe6aff2f40efeaaa2a212826b187566b911c72928e69052629256eb7dd8` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |
| `assets/blockout/wave4a_siege_props.glb` | Crowd support asset | — | procedural geometry | 23184 | `06cac0df3ef5fc3eaa83cbeac645ec46f11ddd0ebf3f008955ac6bed0c62408a` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |
| `assets/textures/vat/wave4a_bhagwa_banner.png` | Crowd support asset | — | 256x256 RGBA | 3218 | `c8d83f6d2b660d2ff55d8130987eb9519fd50c6308686957d0fba852e4ffdbc2` | Self-authored; Headless Blender 4.5.0 recipe: tools/blender_wave4a.py |

Every binary is at most 10 MiB. The four archetypes each contain 1,500–3,000 triangles and a 24-frame, 512×768 VAT atlas (4×6 cells of 128 pixels).
