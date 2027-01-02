# Third-Party Asset Credits & Licenses

All third-party 3D textures, HDRIs, character base meshes/assets, and environment models in `HardWinterCamp/Assets/HardWinterCamp/Art3D/` are free and commercially usable under **CC0 1.0 Universal (Public Domain)** or permissive academic motion-capture terms as documented below.

## Poly Haven Environment Textures, HDRI & Boulder (CC0 1.0)

Source: [Poly Haven](https://polyhaven.com/)

| Asset | Type | Author(s) | Source URL | License |
|---|---|---|---|---|
| Snow 02 (`snow_02`, 1k) | PBR Texture (Diffuse, Normal, Roughness) | Rob Tuytel | https://polyhaven.com/a/snow_02 | CC0 1.0 |
| Brown Planks 03 (`brown_planks_03`, 1k) | PBR Texture (Diffuse, Normal, Roughness) | Rob Tuytel | https://polyhaven.com/a/brown_planks_03 | CC0 1.0 |
| Dark Wooden Planks (`dark_wooden_planks`, 1k) | PBR Texture (Diffuse, Normal, Roughness) | Amal Kumar | https://polyhaven.com/a/dark_wooden_planks | CC0 1.0 |
| Bark Brown 02 (`bark_brown_02`, 1k) | PBR Texture (Diffuse, Normal, Roughness) | Rob Tuytel | https://polyhaven.com/a/bark_brown_02 | CC0 1.0 |
| Cliff Side (`cliff_side`, 1k) | PBR Texture (Diffuse, Normal, Roughness) | James Ray Cock, Jenelle van Heerden, Dario Barresi | https://polyhaven.com/a/cliff_side | CC0 1.0 |
| Rough Linen (`rough_linen`, 1k) | PBR Texture (Diffuse, Normal, Roughness) | colormass, Rico Cilliers | https://polyhaven.com/a/rough_linen | CC0 1.0 |
| Passendorf Snow (`passendorf_snow`, 1k) | HDRI Skybox & IBL | Grzegorz Wronkowski | https://polyhaven.com/a/passendorf_snow | CC0 1.0 |
| Boulder 01 (`boulder_01`, 1k FBX + derived snow-dusted granite diffuse `granite_snow_diff_1k.png`) | 3D Rock Model + PBR Textures | Rico Cilliers | https://polyhaven.com/a/boulder_01 | CC0 1.0 |

## MakeHuman / MPFB2 Character Models & Assets (CC0 1.0)

Generated with Blender 4.2 + [MPFB2 (MakeHuman Plugin for Blender)](https://github.com/makehumancommunity/mpfb2) using the official MakeHuman CC0 system asset library (reproducible scripts in `tools/blender/`). Output meshes, rigs, and textures from MakeHuman / MPFB2 system assets are released under **CC0 1.0 Universal**.

| Character | Base Mesh & Skin | Eyes & Eyebrows | Hair | Clothing & Footwear | Hats & Custom Winter Accessories |
|---|---|---|---|---|---|
| **David Mercer** | `middleage_caucasian_male.mhmat` | `eyes/low-poly/low-poly.mhclo` (`brown.mhmat`), `eyebrow002.mhclo` | `hair/short02/short02.mhclo` | `male_casualsuit05.mhclo`, `shoes03.mhclo` | `jujube_newsboy_cap.mhclo`, procedural beard & wool scarf |
| **Clara Mercer** | `middleage_caucasian_female.mhmat` | `eyes/low-poly/low-poly.mhclo` (`bluegreen.mhmat`), `eyebrow005.mhclo` | `hair/bob02/bob02.mhclo` | `male_casualsuit05.mhclo` (burgundy recolor), `shoes02.mhclo` | Procedural hair bun, cream knitted shoulder shawl & cream wool scarf |
| **Milo Mercer** | `young_caucasian_male.mhmat` | `eyes/low-poly/low-poly.mhclo` (`brownlight.mhmat`), `eyebrow001.mhclo` | `hair/short01/short01.mhclo` | `male_casualsuit05.mhclo`, `shoes01.mhclo` | Procedural pom-pom beanie & scarf |
| **Elias Vance** | `old_caucasian_male.mhmat` | `eyes/low-poly/low-poly.mhclo` (`grey.mhmat`), `eyebrow003.mhclo` | `hair/short04/short04.mhclo` | `male_casualsuit05.mhclo`, `shoes04.mhclo` | `fedora01.mhclo`, procedural silver beard & scarf |
| **Nora Hale** | `young_caucasian_female.mhmat` | `eyes/low-poly/low-poly.mhclo` (`green.mhmat`), `eyebrow006.mhclo` | `hair/braid01/braid01.mhclo` | `male_casualsuit05.mhclo`, `shoes05.mhclo` | Procedural winter hood & scarf |

## CMU Graphics Lab Motion Capture Database (Locomotion Clips)

- **Clips used:** `Anim_Walk.fbx` (CMU Mocap `07_02.bvh`, Subject 07 Trial 02, frames 50–181), `Anim_WalkInjured.fbx` (CMU Mocap `07_02.bvh`, frames 50–181 at 0.78× speed with hunched spine/guarded knee), and `Anim_Run.fbx` (CMU Mocap `09_01.bvh`, Subject 09 Trial 01, frames 57–147), exported on the CMU skeleton via `tools/blender/export_cmu_fbx.py` for Unity Mecanim Humanoid retargeting.
- **Required citation:** *"The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217."*
- **Character T-pose & keyframed work clips (original, CC0 / project-owned):** Character T-pose rest-pose exports via `tools/blender/fix_all_tpose_v2.py`; `Anim_Idle`, `Anim_Chop`, `Anim_Forage`, `Anim_TendFire`, `Anim_Scout`, `Anim_Rest`, `Anim_SickRest` via `tools/blender/generate_work_poses.py`.

## Original 3D Camp Props (Project-Owned)

- `SpruceTree_A.fbx`, `SpruceTree_B.fbx`, `spruce_bough_albedo.png`, `MedicalTent.fbx`, and `WinterRock.fbx` were generated in Blender via `tools/blender/generate_environment.py`.

## Mixamo animations

Walk, injured walk, run, breathing idle, turns (including Walking Turn 180), kneel, picking up, and the downward axe swing come from [Mixamo](https://www.mixamo.com) (Adobe), downloaded on the Y Bot skeleton, FBX for Unity, without skin.

Mixamo animations may be used in games and other projects. The raw animation files may not be redistributed, so the FBX files are not stored in this public repository. See [MIXAMO-SETUP.md](MIXAMO-SETUP.md) for the exact download names and import settings. The older CMU clips remain in the repo as the previous locomotion source.

## 3D Building Models

The building meshes themselves are original and were generated in Blender 4.2 by `tools/blender/buildings/`.

| Asset | Used for | Author(s) | Source | License |
|---|---|---|---|---|
| Brown Planks 03 (`brown_planks_03`) | CabinPlanks | Rob Tuytel | https://polyhaven.com/a/brown_planks_03 | CC0 1.0 |
| Dark Wooden Planks (`dark_wooden_planks`) | DarkTimber | Amal Kumar | https://polyhaven.com/a/dark_wooden_planks | CC0 1.0 |
| Weathered Plank Siding (`weathered_plank_siding`) | WeatheredPlanks | Dimitrios Savva | https://polyhaven.com/a/weathered_plank_siding | CC0 1.0 |
| Wood Trunk Wall (`wood_trunk_wall`) | LogWall (smokehouse) | Amal Kumar | https://polyhaven.com/a/wood_trunk_wall | CC0 1.0 |
| Bark Brown 02 (`bark_brown_02`) | PineBark (posts, poles, stakes) | Rob Tuytel | https://polyhaven.com/a/bark_brown_02 | CC0 1.0 |
| Moss Wood (`moss_wood`) | MossWood chinking | Rob Tuytel | https://polyhaven.com/a/moss_wood | CC0 1.0 |
| Wooden Barrel (`wooden_barrel`) | BarrelWood | Dimitrios Savva | https://polyhaven.com/a/wooden_barrel | CC0 1.0 |
| Rock Face 04 (`rock_face_04`) | RockFace; also the source of the derived `cool_stone` diffuse used by Stone | Dimitrios Savva | https://polyhaven.com/a/rock_face_04 | CC0 1.0 |
| Cliff Side (`cliff_side`) | Downloaded; no longer used by Stone (too warm/orange) | James Ray Cock, Jenelle van Heerden, Dario Barresi | https://polyhaven.com/a/cliff_side | CC0 1.0 |
| Dry River Pebbles (`dry_river_pebbles`) | RiverPebbles (weir bed, fence footing) | Amal Kumar | https://polyhaven.com/a/dry_river_pebbles | CC0 1.0 |
| Rough Linen (`rough_linen`) | CanvasTent (canopy), tinted warm | colormass, Rico Cilliers | https://polyhaven.com/a/rough_linen | CC0 1.0 |
| Hessian 230 (`hessian_230`) | Rope, tinted | colormass, Rico Cilliers | https://polyhaven.com/a/hessian_230 | CC0 1.0 |
| Brown Leather (`brown_leather`) | DarkLeather | Rob Tuytel | https://polyhaven.com/a/brown_leather | CC0 1.0 |
| Rusty Metal 02 (`rusty_metal_02`) | MetalTool, RustMetal | Rob Tuytel | https://polyhaven.com/a/rusty_metal_02 | CC0 1.0 |
| Snow 02 (`snow_02`) | SnowRoof (roofs, snow banks, berm snow) | Rob Tuytel | https://polyhaven.com/a/snow_02 | CC0 1.0 |
| Farm Soil (`farm_soil`) | Soil, EarthBerm | Amal Kumar | https://polyhaven.com/a/farm_soil | CC0 1.0 |
| Leafy Grass (`leafy_grass`) | LeafyPlants (summer garden), tinted green | Charlotte Baglioni | https://polyhaven.com/a/leafy_grass | CC0 1.0 |
| Reed Roof 03 (`reed_roof_03`) | ReedThatch | Rob Tuytel | https://polyhaven.com/a/reed_roof_03 | CC0 1.0 |
| Passendorf Snow (`passendorf_snow`, HDRI) | Preview render lighting only, not shipped in the FBX | Grzegorz Wronkowski | https://polyhaven.com/a/passendorf_snow | CC0 1.0 |

### Derived textures

These are recoloured copies of the CC0 sources above, stored in `Art3D/Buildings/Textures/tinted/` and `Art3D/Buildings/Textures/cool_stone/`:

- `cool_stone_diff_1k.jpg`: Rock Face 04, desaturated, lightened, and cooled so the fieldstone reads grey rather than brown.
- `rough_linen_tint86_78_62_diff_1k.png`: Rough Linen, warmed to canvas.
- `hessian_230_tint62_52_38_diff_1k.png`: Hessian 230, rope colour.
- `rusty_metal_02_tint55_55_58_diff_1k.png`: Rusty Metal 02, darkened for tools.
- `leafy_grass_tint55_95_35_diff_1k.png`: Leafy Grass, pushed green.
- `farm_soil_tint85_80_72_diff_1k.png`: Farm Soil, for the earth berm.
- `brown_leather` source file was saved as `brown_leather_diff_1k.jpg`.

- The shade canopy uses tinted/canopy_weathered_diff.png, generated by tools/blender/buildings/polish_textures.py from Rough Linen, with faded green strips, repair patches and stains.
- The fishing weir stream uses tinted/stream_water_diff.png, an original procedural texture generated by tools/blender/buildings/polish_textures.py.

DarkInside, LeafyDark, LeafyLight, MarkerCloth, StreamRipple and StreamIce are flat colours with no texture.
