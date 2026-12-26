# Wave 5A Blender War Hub Bakes

Manual workflow: `.github/workflows/wave5a-blender-bakes.yml` (Blender 4.5.0 LTS).
All geometry is original self-authored low-poly blockout geometry. Verified Wave 2/4 GLBs are reused where present and recorded below.
Triangle counts are measured from exported glTF primitives; dimensions are embedded Blender X/Y/Z metres; byte sizes and SHA-256 hashes are measured from the final binaries.

| Asset | Role | Triangles | Dimensions (m) | Bytes | SHA-256 | Reuse / provenance |
| --- | --- | ---: | --- | ---: | --- | --- |
| `assets/blockout/wave5a_rajgad_war_camp.glb` | War Camp hub | 512 | 12.000000 × 10.025000 × 1.900000 | 51588 | `315ed31da98f2fafad6fd2ba5ab6e268594be9f57b15c209bb86ac03c6ce3676` | original procedural geometry; Headless Blender 4.5.0 recipe: tools/blender_wave5a.py |
| `assets/blockout/wave5a_war_table.glb` | War Table station | 216 | 3.400000 × 2.000000 × 2.120000 | 27476 | `56cc1d56976824ea55ddd33d1dfe704751586eeaf687af21307025c4cfbf9e9a` | original procedural geometry; Headless Blender 4.5.0 recipe: tools/blender_wave5a.py |
| `assets/blockout/wave5a_armory.glb` | Armory station | 846 | 6.660000 × 2.900000 × 3.965000 | 81524 | `969ce0fff5a4e947ea81caface180bc817924387a519685c4d1f111e4869a6e2` | assets/blockout/wave2_weapons.glb; Headless Blender 4.5.0 recipe: tools/blender_wave5a.py |
| `assets/blockout/wave5a_barracks.glb` | Barracks station | 496 | 7.180000 × 5.846987 × 3.000000 | 47084 | `446c9a9ae428c6ff57cbfd89cf19d2a858b48e7b96a2fb107622c4570b91a8d8` | assets/blockout/wave4a_bhagwa_banners.glb; Headless Blender 4.5.0 recipe: tools/blender_wave5a.py |
| `assets/blockout/wave5a_camp_environment.glb` | Camp Environment station | 494 | 9.800000 × 7.360000 × 1.500000 | 46204 | `6213cca03c0da4d578e6d628cc5a5fb99e72ff5199183ab41a477f38b4ae295e` | original procedural geometry; Headless Blender 4.5.0 recipe: tools/blender_wave5a.py |

Every binary is at most 10 MiB. The hub has four named interactive station markers; the War Table includes miniature Sahyadri terrain and fort markers; Armory and Barracks optionally reuse verified Wave 2/4 assets.
