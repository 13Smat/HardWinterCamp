using System.IO;
using HardWinterCamp.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HardWinterCamp.Editor
{
    public static class UrpAndArt3DSetup
    {
        const string ArtRoot = "Assets/HardWinterCamp/Art3D";
        const string MatRoot = ArtRoot + "/Materials";
        const string ResourcesRoot = "Assets/HardWinterCamp/Resources";
        const string UrpAssetPath = ArtRoot + "/HWC_URPAsset.asset";
        const string RendererAssetPath = ArtRoot + "/HWC_URPRenderer.asset";
        const string VolumeProfilePath = ArtRoot + "/HWC_VolumeProfile.asset";
        const string ManifestPath = ResourcesRoot + "/Camp3DAssets.asset";

        [MenuItem("Hard Winter Camp/Setup URP and 3D Art Assets")]
        public static void SetupAll()
        {
            Directory.CreateDirectory(MatRoot);
            Directory.CreateDirectory(ResourcesRoot);

            PlayerSettings.colorSpace = ColorSpace.Linear;
            ConfigureTextureImporters();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureUrpPipeline();
            VolumeProfile profile = CreateOrUpdateVolumeProfile();
            Camp3DAssets manifest = CreateOrUpdateMaterialsAndManifest(profile);

            EditorUtility.SetDirty(manifest);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Hard Winter Camp URP + 3D Art setup complete.");
        }

        static void ConfigureTextureImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                bool changed = false;
                if (path.Contains("_nor_gl_") || path.Contains("_nor_dx_"))
                {
                    if (imp.textureType != TextureImporterType.NormalMap)
                    {
                        imp.textureType = TextureImporterType.NormalMap;
                        changed = true;
                    }
                }
                else if (path.EndsWith(".hdr") || path.EndsWith(".exr"))
                {
                    if (path.Contains("HDRI"))
                    {
                        if (imp.textureShape != TextureImporterShape.Texture2D)
                        {
                            imp.textureShape = TextureImporterShape.Texture2D;
                            changed = true;
                        }
                        if (imp.wrapMode != TextureWrapMode.Clamp)
                        {
                            imp.wrapMode = TextureWrapMode.Clamp;
                            changed = true;
                        }
                    }
                }
                else
                {
                    if (imp.wrapMode != TextureWrapMode.Repeat)
                    {
                        imp.wrapMode = TextureWrapMode.Repeat;
                        changed = true;
                    }
                }

                if (imp.maxTextureSize > 2048)
                {
                    imp.maxTextureSize = 2048;
                    changed = true;
                }

                if (changed)
                {
                    imp.SaveAndReimport();
                }
            }
        }

        static void ConfigureUrpPipeline()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererAssetPath);
            }

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, UrpAssetPath);
            }

            urp.supportsHDR = true;
            urp.msaaSampleCount = 4;
            urp.shadowDistance = 90f;
            urp.shadowCascadeCount = 4;
            urp.supportsCameraDepthTexture = true;
            urp.supportsCameraOpaqueTexture = false;

            // Enable main + additional light shadows cleanly via SerializedObject
            var so = new SerializedObject(urp);
            SetPropInt(so, "m_MainLightRenderingMode", 1); // PerPixel
            SetPropBool(so, "m_MainLightShadowsSupported", true);
            SetPropInt(so, "m_MainLightShadowmapResolution", 2048);
            SetPropInt(so, "m_AdditionalLightsRenderingMode", 1); // PerPixel
            SetPropInt(so, "m_AdditionalLightsPerObjectLimit", 8);
            SetPropBool(so, "m_AdditionalLightShadowsSupported", true);
            SetPropInt(so, "m_AdditionalLightShadowmapResolution", 1024);
            SetPropBool(so, "m_SoftShadowsSupported", true);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            int prevQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(prevQuality, false);
        }

        static void SetPropInt(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        static void SetPropBool(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tone))
            {
                tone = profile.Add<Tonemapping>(true);
            }
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.35f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            if (!profile.TryGet<Vignette>(out var vig))
            {
                vig = profile.Add<Vignette>(true);
            }
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.22f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.45f;

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
            {
                colorAdj = profile.Add<ColorAdjustments>(true);
            }
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.15f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 8f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -4f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        static Camp3DAssets CreateOrUpdateMaterialsAndManifest(VolumeProfile profile)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader skyShader = Shader.Find("Skybox/Panoramic");
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            var manifest = AssetDatabase.LoadAssetAtPath<Camp3DAssets>(ManifestPath);
            if (manifest == null)
            {
                manifest = ScriptableObject.CreateInstance<Camp3DAssets>();
                AssetDatabase.CreateAsset(manifest, ManifestPath);
            }

            manifest.SnowGround = MakeLitMat("SnowGround", lit,
                ArtRoot + "/Textures/snow_02/snow_02_diff_1k.jpg",
                ArtRoot + "/Textures/snow_02/snow_02_nor_gl_1k.jpg",
                new Color(0.92f, 0.95f, 1.0f), 0.22f, 0.0f, new Vector2(18f, 18f), 0.7f);

            manifest.SnowRoof = MakeLitMat("SnowRoof", lit,
                ArtRoot + "/Textures/snow_02/snow_02_diff_1k.jpg",
                ArtRoot + "/Textures/snow_02/snow_02_nor_gl_1k.jpg",
                new Color(0.95f, 0.97f, 1.0f), 0.26f, 0.0f, new Vector2(2.5f, 2.5f), 0.6f);

            manifest.CabinPlanks = MakeLitMat("CabinPlanks", lit,
                ArtRoot + "/Textures/brown_planks_03/brown_planks_03_diff_1k.jpg",
                ArtRoot + "/Textures/brown_planks_03/brown_planks_03_nor_gl_1k.jpg",
                new Color(0.88f, 0.82f, 0.76f), 0.16f, 0.0f, new Vector2(2.2f, 1.6f), 1.0f);

            manifest.DarkTimber = MakeLitMat("DarkTimber", lit,
                ArtRoot + "/Textures/dark_wooden_planks/dark_wooden_planks_diff_1k.jpg",
                ArtRoot + "/Textures/dark_wooden_planks/dark_wooden_planks_nor_gl_1k.jpg",
                new Color(0.82f, 0.78f, 0.74f), 0.18f, 0.0f, new Vector2(2.0f, 2.0f), 1.0f);

            manifest.PineBark = MakeLitMat("PineBark", lit,
                ArtRoot + "/Textures/bark_brown_02/bark_brown_02_diff_1k.jpg",
                ArtRoot + "/Textures/bark_brown_02/bark_brown_02_nor_gl_1k.jpg",
                new Color(0.85f, 0.80f, 0.75f), 0.12f, 0.0f, new Vector2(1.5f, 3.0f), 1.1f);

            manifest.Stone = MakeLitMat("Stone", lit,
                ArtRoot + "/Textures/cliff_side/cliff_side_diff_1k.jpg",
                ArtRoot + "/Textures/cliff_side/cliff_side_nor_gl_1k.jpg",
                new Color(0.84f, 0.86f, 0.90f), 0.20f, 0.0f, new Vector2(2.0f, 2.0f), 1.1f);

            manifest.CanvasTent = MakeLitMat("CanvasTent", lit,
                ArtRoot + "/Textures/rough_linen/rough_linen_diff_1k.jpg",
                ArtRoot + "/Textures/rough_linen/rough_linen_nor_gl_1k.jpg",
                new Color(0.86f, 0.84f, 0.78f), 0.10f, 0.0f, new Vector2(3.0f, 3.0f), 0.8f);

            manifest.PineNeedles = MakeLitMat("PineNeedles", lit, null, null,
                new Color(0.13f, 0.24f, 0.17f), 0.14f, 0.0f, Vector2.one, 1.0f);

            manifest.WarmWindow = MakeLitMat("WarmWindow", lit, null, null,
                new Color(1.0f, 0.76f, 0.36f), 0.4f, 0.0f, Vector2.one, 1.0f);
            manifest.WarmWindow.EnableKeyword("_EMISSION");
            manifest.WarmWindow.SetColor("_EmissionColor", new Color(1.8f, 1.12f, 0.42f));

            manifest.CharcoalEmbers = MakeLitMat("CharcoalEmbers", lit, null, null,
                new Color(0.16f, 0.10f, 0.08f), 0.1f, 0.0f, Vector2.one, 1.0f);
            manifest.CharcoalEmbers.EnableKeyword("_EMISSION");
            manifest.CharcoalEmbers.SetColor("_EmissionColor", new Color(2.4f, 0.75f, 0.18f));

            manifest.FabricBase = MakeLitMat("FabricBase", lit,
                ArtRoot + "/Textures/rough_linen/rough_linen_diff_1k.jpg",
                ArtRoot + "/Textures/rough_linen/rough_linen_nor_gl_1k.jpg",
                Color.white, 0.12f, 0.0f, new Vector2(4f, 4f), 0.6f);

            manifest.SkinBase = MakeLitMat("SkinBase", lit, null, null,
                new Color(0.88f, 0.72f, 0.60f), 0.25f, 0.0f, Vector2.one, 1.0f);

            manifest.DarkLeather = MakeLitMat("DarkLeather", lit, null, null,
                new Color(0.20f, 0.14f, 0.10f), 0.32f, 0.0f, Vector2.one, 1.0f);

            manifest.MetalTool = MakeLitMat("MetalTool", lit, null, null,
                new Color(0.55f, 0.58f, 0.62f), 0.62f, 0.85f, Vector2.one, 1.0f);

            // Skybox
            string skyPath = MatRoot + "/SkyboxWinter.mat";
            var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (skyMat == null)
            {
                skyMat = new Material(skyShader);
                AssetDatabase.CreateAsset(skyMat, skyPath);
            }
            else
            {
                skyMat.shader = skyShader;
            }
            var hdri = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtRoot + "/HDRI/passendorf_snow_1k.hdr");
            if (hdri != null)
            {
                skyMat.SetTexture("_MainTex", hdri);
            }
            skyMat.SetFloat("_Exposure", 0.92f);
            skyMat.SetFloat("_Rotation", 120f);
            EditorUtility.SetDirty(skyMat);
            manifest.SkyboxWinter = skyMat;

            // Soft particle material
            string partPath = MatRoot + "/ParticleSoft.mat";
            var partMat = AssetDatabase.LoadAssetAtPath<Material>(partPath);
            if (partMat == null)
            {
                partMat = new Material(particleShader);
                AssetDatabase.CreateAsset(partMat, partPath);
            }
            else
            {
                partMat.shader = particleShader;
            }
            partMat.SetFloat("_Surface", 1f); // Transparent
            partMat.SetFloat("_Blend", 0f);   // Alpha
            partMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            partMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            partMat.SetInt("_ZWrite", 0);
            partMat.renderQueue = 3000;
            partMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(partMat);
            manifest.ParticleSoft = partMat;

            manifest.PostProcessProfile = profile;
            manifest.BoulderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtRoot + "/Models/boulder_01/boulder_01_1k.fbx");

            return manifest;
        }

        static Material MakeLitMat(string name, Shader lit, string diffPath, string normPath, Color tint, float smoothness, float metallic, Vector2 tiling, float bumpScale)
        {
            string path = MatRoot + "/" + name + ".mat";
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

            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            if (!string.IsNullOrEmpty(diffPath))
            {
                var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
                if (diff != null)
                {
                    mat.SetTexture("_BaseMap", diff);
                    mat.SetTextureScale("_BaseMap", tiling);
                }
            }
            if (!string.IsNullOrEmpty(normPath))
            {
                var norm = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
                if (norm != null)
                {
                    mat.SetTexture("_BumpMap", norm);
                    mat.SetFloat("_BumpScale", bumpScale);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
