using System.Collections.Generic;
using System.IO;
using HardWinterCamp.Presentation;
using UnityEditor;
using UnityEngine;

namespace HardWinterCamp.Editor
{
    /// <summary>
    /// Creates the URP Lit materials for the built camp structures and wires the building
    /// models into the Camp3DAssets manifest. Materials follow the environment convention:
    /// URP Lit, base map + OpenGL normal, tiling 1 because the building UVs are authored in meters.
    /// </summary>
    public static class BuildingArtSetup
    {
        const string ArtRoot = "Assets/HardWinterCamp/Art3D";
        const string BuildingRoot = ArtRoot + "/Buildings";
        const string TexRoot = BuildingRoot + "/Textures";
        const string MatRoot = BuildingRoot + "/Materials";
        const string ManifestPath = "Assets/HardWinterCamp/Resources/Camp3DAssets.asset";

        struct MatDef
        {
            public string Name;
            public string Diff;
            public string Norm;
            public Color Tint;
            public float Smoothness;
            public float Metallic;
            public bool DoubleSided;
        }

        static MatDef Tex(string name, string diff, string norm, float smoothness, float metallic = 0f, bool doubleSided = false)
        {
            return new MatDef { Name = name, Diff = diff, Norm = norm, Tint = Color.white, Smoothness = smoothness, Metallic = metallic, DoubleSided = doubleSided };
        }

        static readonly MatDef[] Defs =
        {
            Tex("CabinPlanks", "brown_planks_03/brown_planks_03_diff_1k.jpg", "brown_planks_03/brown_planks_03_nor_gl_1k.jpg", 0.16f),
            Tex("DarkTimber", "dark_wooden_planks/dark_wooden_planks_diff_1k.jpg", "dark_wooden_planks/dark_wooden_planks_nor_gl_1k.jpg", 0.18f),
            Tex("WeatheredPlanks", "weathered_plank_siding/weathered_plank_siding_diff_1k.jpg", "weathered_plank_siding/weathered_plank_siding_nor_gl_1k.jpg", 0.14f),
            Tex("LogWall", "wood_trunk_wall/wood_trunk_wall_diff_1k.jpg", "wood_trunk_wall/wood_trunk_wall_nor_gl_1k.jpg", 0.12f),
            Tex("PineBark", "bark_brown_02/bark_brown_02_diff_1k.jpg", "bark_brown_02/bark_brown_02_nor_gl_1k.jpg", 0.12f),
            Tex("MossWood", "moss_wood/moss_wood_diff_1k.jpg", "moss_wood/moss_wood_nor_gl_1k.jpg", 0.12f),
            Tex("BarrelWood", "wooden_barrel/wooden_barrel_diff_1k.jpg", "wooden_barrel/wooden_barrel_nor_gl_1k.jpg", 0.18f),
            Tex("Stone", "cool_stone/cool_stone_diff_1k.jpg", "cool_stone/rock_face_04_nor_gl_1k.jpg", 0.20f),
            Tex("RiverPebbles", "dry_river_pebbles/dry_river_pebbles_diff_1k.jpg", "dry_river_pebbles/dry_river_pebbles_nor_gl_1k.jpg", 0.30f),
            Tex("CanvasTent", "tinted/rough_linen_tint86_78_62_diff_1k.png", "rough_linen/rough_linen_nor_gl_1k.jpg", 0.10f, 0f, true),
            Tex("Rope", "tinted/hessian_230_tint62_52_38_diff_1k.png", "hessian_230/hessian_230_nor_gl_1k.jpg", 0.08f),
            Tex("MetalTool", "tinted/rusty_metal_02_tint55_55_58_diff_1k.png", "rusty_metal_02/rusty_metal_02_nor_gl_1k.jpg", 0.45f, 0.7f),
            Tex("RustMetal", "rusty_metal_02/rusty_metal_02_diff_1k.jpg", "rusty_metal_02/rusty_metal_02_nor_gl_1k.jpg", 0.35f, 0.6f),
            Tex("SnowRoof", "snow_02/snow_02_diff_1k.jpg", "snow_02/snow_02_nor_gl_1k.jpg", 0.26f),
            Tex("Soil", "farm_soil/farm_soil_diff_1k.jpg", "farm_soil/farm_soil_nor_gl_1k.jpg", 0.10f),
            Tex("EarthBerm", "tinted/farm_soil_tint85_80_72_diff_1k.png", "farm_soil/farm_soil_nor_gl_1k.jpg", 0.10f),
            Tex("LeafyPlants", "tinted/leafy_grass_tint55_95_35_diff_1k.png", "leafy_grass/leafy_grass_nor_gl_1k.jpg", 0.18f, 0f, true),
            new MatDef { Name = "LeafyDark", Tint = new Color(0.20f, 0.36f, 0.12f), Smoothness = 0.15f, DoubleSided = true },
            new MatDef { Name = "LeafyLight", Tint = new Color(0.43f, 0.57f, 0.19f), Smoothness = 0.15f, DoubleSided = true },
            new MatDef { Name = "MarkerCloth", Tint = new Color(0.72f, 0.25f, 0.14f), Smoothness = 0.08f, DoubleSided = true },
            Tex("WeatheredCanopy", "tinted/canopy_weathered_diff.png", "", 0.08f, 0f, true),
            Tex("ReedThatch", "reed_roof_03/reed_roof_03_diff_1k.jpg", "reed_roof_03/reed_roof_03_nor_gl_1k.jpg", 0.10f),
            Tex("DarkLeather", "brown_leather/brown_leather_diff_1k.jpg", "brown_leather/brown_leather_nor_gl_1k.jpg", 0.15f),
            new MatDef { Name = "StreamRipple", Tint = new Color(0.43f, 0.48f, 0.43f), Smoothness = 0.35f, DoubleSided = true },
            new MatDef { Name = "StreamIce", Tint = new Color(0.72f, 0.79f, 0.78f), Smoothness = 0.40f, DoubleSided = true },
            new MatDef { Name = "DarkInside", Tint = new Color(0.03f, 0.03f, 0.025f), Smoothness = 0.05f },
            Tex("StreamWater", "tinted/stream_water_diff.png", "", 0.30f)
        };

        static readonly string[] Models =
        {
            "Bld_Smokehouse", "Bld_CabinInsulation", "Bld_WellAndBarrel", "Bld_Workshop", "Bld_RootCellar",
            "Bld_GardenPlot_Winter", "Bld_GardenPlot_Summer", "Bld_TrapLine", "Bld_ShadeCanopy", "Bld_FishingWeir"
        };

        [MenuItem("Hard Winter Camp/Setup Building Models")]
        public static void SetupBuildings()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                Debug.LogError("URP Lit shader not found; building materials not created.");
                return;
            }
            Directory.CreateDirectory(MatRoot);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var manifest = AssetDatabase.LoadAssetAtPath<Camp3DAssets>(ManifestPath);
            if (manifest == null)
            {
                Debug.LogError("Camp3DAssets manifest missing. Run 'Setup URP and 3D Art Assets' first.");
                return;
            }

            var mats = new List<Material>();
            var names = new List<string>();
            foreach (MatDef def in Defs)
            {
                mats.Add(MakeMaterial(def, lit));
                names.Add(def.Name);
            }
            manifest.BuildingMaterials = mats.ToArray();
            manifest.BuildingMaterialNames = names.ToArray();

            manifest.SmokehouseModel = LoadModel("Bld_Smokehouse");
            manifest.CabinInsulationModel = LoadModel("Bld_CabinInsulation");
            manifest.WellAndBarrelModel = LoadModel("Bld_WellAndBarrel");
            manifest.WorkshopModel = LoadModel("Bld_Workshop");
            manifest.RootCellarModel = LoadModel("Bld_RootCellar");
            manifest.GardenWinterModel = LoadModel("Bld_GardenPlot_Winter");
            manifest.GardenSummerModel = LoadModel("Bld_GardenPlot_Summer");
            manifest.TrapLineModel = LoadModel("Bld_TrapLine");
            manifest.ShadeCanopyModel = LoadModel("Bld_ShadeCanopy");
            manifest.FishingWeirModel = LoadModel("Bld_FishingWeir");

            foreach (string model in Models)
            {
                ConfigureModelImporter(BuildingRoot + "/" + model + ".fbx");
            }

            EditorUtility.SetDirty(manifest);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int missing = 0;
            foreach (var m in new[] { manifest.SmokehouseModel, manifest.CabinInsulationModel, manifest.WellAndBarrelModel, manifest.WorkshopModel, manifest.RootCellarModel, manifest.GardenWinterModel, manifest.GardenSummerModel, manifest.TrapLineModel, manifest.ShadeCanopyModel, manifest.FishingWeirModel })
            {
                if (m == null) missing++;
            }
            Debug.Log("Building model setup complete. Missing models: " + missing + ", materials: " + mats.Count);
        }

        static GameObject LoadModel(string name)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(BuildingRoot + "/" + name + ".fbx");
            if (go == null) Debug.LogError("Building model missing: " + name);
            return go;
        }

        static void ConfigureModelImporter(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return;
            bool changed = false;
            // Materials are assigned at runtime by renderer name, so skip importing embedded ones.
            if (imp.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                changed = true;
            }
            if (imp.importAnimation)
            {
                imp.importAnimation = false;
                changed = true;
            }
            if (changed) imp.SaveAndReimport();
        }

        static Material MakeMaterial(MatDef def, Shader lit)
        {
            string path = MatRoot + "/Bld_" + def.Name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = lit;
            }
            mat.SetColor("_BaseColor", def.Tint);
            mat.SetFloat("_Smoothness", def.Smoothness);
            mat.SetFloat("_Metallic", def.Metallic);
            mat.SetFloat("_Cull", def.DoubleSided ? 0f : 2f);
            if (!string.IsNullOrEmpty(def.Diff))
            {
                var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(TexRoot + "/" + def.Diff);
                if (diff == null) Debug.LogError("Building texture missing: " + def.Diff);
                mat.SetTexture("_BaseMap", diff);
                mat.SetTextureScale("_BaseMap", Vector2.one);
            }
            if (!string.IsNullOrEmpty(def.Norm))
            {
                var norm = AssetDatabase.LoadAssetAtPath<Texture2D>(TexRoot + "/" + def.Norm);
                if (norm == null) Debug.LogError("Building normal missing: " + def.Norm);
                mat.SetTexture("_BumpMap", norm);
                mat.SetFloat("_BumpScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
