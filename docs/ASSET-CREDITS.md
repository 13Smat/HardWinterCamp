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
