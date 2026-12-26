# Asset Manifest

Every committed file under `assets/` must have one row below, except Godot metadata (`.uid`, `.import`, and `.gdignore`). Paths are repository-relative and use forward slashes.

The validator enforces a 10 MB default per tracked file, a 32 MB maximum for `assets/baked/**/*.exr` (20 MB target), and the 2 GB total repository cap. Raw inputs belong in gitignored `incoming/`; do not commit `.blend`, `.fbx`, `.psd`, TIFF, or uncompressed WAV sources.

Human-approved Mixamo and commercial runtime exports are permitted by the Wave 1A Asset Commit Policy Override. They still require source, license, and explicit human-approval metadata; raw Mixamo/commercial inputs remain outside Git.

| Path | Source | License | Approval | Notes |
| --- | --- | --- | --- | --- |
| assets/textures/basalt/volcanic_rock_tiles_diff_2k.jpg | https://polyhaven.com/a/volcanic_rock_tiles | CC0 | autonomous Tier 1 CC0 fetch | volcanic_rock_tiles Diffuse 2k JPG; MD5 verified in Wave 1B |
| assets/sky/qwantani_noon_puresky_1k.hdr | https://polyhaven.com/a/qwantani_noon_puresky | CC0 | autonomous Tier 1 CC0 fetch | qwantani_noon_puresky HDRI 1k HDR; MD5 verified in Wave 1B |
| assets/fonts/NotoSansDevanagari-Regular.ttf | https://github.com/notofonts/devanagari/releases/download/NotoSansDevanagari-v2.007/NotoSansDevanagari-v2.007.zip | OFL-1.1 | autonomous Tier 1 font fetch | Noto Sans Devanagari regular, full/ttf member from NotoSansDevanagari-v2.007; SFNT verified |
| assets/fonts/OFL.txt | https://raw.githubusercontent.com/notofonts/devanagari/NotoSansDevanagari-v2.007/OFL.txt | OFL-1.1 | autonomous Tier 1 font fetch | Upstream SIL Open Font License text from the pinned v2.007 tag |
| assets/blockout/wave1a_blockout_smoke.glb | Headless Blender 4.5.0 recipe: tools/blender_smoke.py | Self-authored | autonomous Tier 2 procedural bake | Valid glTF 2.0 smoke output; node Wave1A_Blockout; raw authoring inputs remain gitignored |
| assets/blockout/wave2_weapons.glb | Headless Blender 4.5.0 recipe: tools/blender_wave2.py | Self-authored | autonomous Tier 2 procedural bake | Original low-poly Talwar + Dhaal, Dandpatta, Firangi, and Khanda; named weapon/grip sockets; 32,932 bytes |
| assets/blockout/wave2_courtyard_props.glb | Headless Blender 4.5.0 recipe: tools/blender_wave2.py | Self-authored | autonomous Tier 2 procedural bake | Original low-poly arena boundary, pillars, rack, banner, spawn markers, and weapon socket; 23,888 bytes |
| assets/blockout/wave3_fort_kit.glb | Headless Blender 4.5.0 recipe: tools/blender_wave3.py | Self-authored | autonomous Tier 2 procedural bake | Lean runtime output; raw authoring inputs remain gitignored |
| assets/sky/qwantani_night_puresky_1k.hdr | https://polyhaven.com/a/qwantani_night_puresky | CC0 | autonomous Tier 1 CC0 fetch | qwantani_night_puresky hdri 1k hdr |
| assets/blockout/wave3_stealth_props.glb | Headless Blender 4.5.0 recipe: tools/blender_wave3.py | Self-authored | autonomous Tier 2 procedural bake | Lean runtime output; raw authoring inputs remain gitignored |
| assets/sky/satara_night_1k.hdr | https://polyhaven.com/a/satara_night | CC0 | autonomous Tier 1 CC0 fetch | satara_night hdri 1k hdr |
| assets/textures/basalt/volcanic_rock_tiles_arm_1k.jpg | https://polyhaven.com/a/volcanic_rock_tiles | CC0 | autonomous Tier 1 CC0 fetch | volcanic_rock_tiles texture 1k jpg |
| assets/textures/basalt/volcanic_rock_tiles_nor_gl_1k.jpg | https://polyhaven.com/a/volcanic_rock_tiles | CC0 | autonomous Tier 1 CC0 fetch | volcanic_rock_tiles texture 1k jpg |
| assets/textures/basalt/rocky_terrain_diff_1k.jpg | https://polyhaven.com/a/rocky_terrain | CC0 | autonomous Tier 1 CC0 fetch | rocky_terrain texture 1k jpg |
| assets/textures/basalt/volcanic_rock_tiles_rough_1k.jpg | https://polyhaven.com/a/volcanic_rock_tiles | CC0 | autonomous Tier 1 CC0 fetch | volcanic_rock_tiles texture 1k jpg |
