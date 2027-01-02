using System.IO;
using HardWinterCamp.Presentation;
using UnityEditor;
using UnityEditor.Animations;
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
            ConfigureCharactersAndAnimations();
            Camp3DAssets manifest = CreateOrUpdateMaterialsAndManifest(profile);
            WireCharactersAnimationsAndProps(manifest);

            EditorUtility.SetDirty(manifest);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            VerifyCharactersAndAnimations(manifest);
            // The controller above is built from the older CMU clips. Reapply Mixamo when those files are present.
            if (System.IO.File.Exists("Assets/ThirdParty/Mixamo/Y Bot@Walking.fbx"))
            {
                MixamoImport.ConfigureAndReport();
                MixamoWire.Run();
            }
            else
            {
                Debug.LogWarning("Mixamo FBX files are missing, so the survivor controller still uses the CMU clips. See docs/MIXAMO-SETUP.md.");
            }
            BuildingArtSetup.SetupBuildings();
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
                new Color(0.22f, 0.28f, 0.34f), 0.78f, 0.08f, Vector2.one, 1.0f);
            manifest.WarmWindow.EnableKeyword("_EMISSION");
            manifest.WarmWindow.SetColor("_EmissionColor", new Color(0.04f, 0.03f, 0.02f));

            manifest.CharcoalEmbers = MakeLitMat("CharcoalEmbers", lit, null, null,
                new Color(0.09f, 0.06f, 0.05f), 0.14f, 0.0f, Vector2.one, 1.0f);
            manifest.CharcoalEmbers.EnableKeyword("_EMISSION");
            manifest.CharcoalEmbers.SetColor("_EmissionColor", new Color(1.45f, 0.32f, 0.05f));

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

        static void ConfigureCharactersAndAnimations()
        {
            string charRoot = ArtRoot + "/Characters";
            string animRoot = ArtRoot + "/Animations";
            string charMatDir = charRoot + "/Materials";
            string charTexDir = charRoot + "/Textures";
            Directory.CreateDirectory(charMatDir);
            Directory.CreateDirectory(charTexDir);

            string[] names = { "David", "Clara", "Milo", "Elias", "Nora" };
            foreach (string cname in names)
            {
                string fbxPath = charRoot + "/" + cname + ".fbx";
                var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (imp == null) continue;

                // Clear any stale/null external material remaps (e.g. after regenerating a character FBX)
                foreach (var kv in imp.GetExternalObjectMap())
                {
                    if (kv.Value == null) imp.RemoveRemap(kv.Key);
                }

                // Extract embedded 1K PNG textures cleanly
                imp.ExtractTextures(charTexDir);

                imp.humanDescription = new HumanDescription();
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.autoGenerateAvatarMappingIfUnspecified = true;
                imp.importAnimation = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                imp.materialName = ModelImporterMaterialName.BasedOnMaterialName;
                imp.SaveAndReimport();

                // Extract embedded materials to Art3D/Characters/Materials so we can tune URP Lit smoothness & alpha-clip
                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
                foreach (Object sub in subAssets)
                {
                    if (sub is Material subMat && AssetDatabase.IsSubAsset(subMat))
                    {
                        string extMatPath = charMatDir + "/" + subMat.name + ".mat";
                        if (AssetDatabase.LoadAssetAtPath<Material>(extMatPath) == null)
                        {
                            AssetDatabase.ExtractAsset(subMat, extMatPath);
                        }
                        var extMat = AssetDatabase.LoadAssetAtPath<Material>(extMatPath);
                        if (extMat != null)
                        {
                            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), subMat.name), extMat);
                        }
                    }
                }
                imp.SaveAndReimport();
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Upgrade extracted character materials to URP Lit with matte roughness & alpha-clip on hair/eyebrows
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null)
            {
                string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { charRoot });
                foreach (string guid in matGuids)
                {
                    string mpath = AssetDatabase.GUIDToAssetPath(guid);
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(mpath);
                    if (mat == null) continue;

                    Texture baseTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                    if (baseTex == null && mat.HasProperty("_MainTex")) baseTex = mat.GetTexture("_MainTex");
                    Color baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor")
                        : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);

                    mat.shader = lit;
                    mat.SetColor("_BaseColor", baseCol);
                    if (baseTex != null) mat.SetTexture("_BaseMap", baseTex);
                    mat.SetFloat("_Metallic", 0f);

                    string lower = mat.name.ToLowerInvariant();
                    if (lower.Contains("hair") || lower.Contains("eyebrow"))
                    {
                        mat.SetFloat("_AlphaClip", 1f);
                        mat.SetFloat("_Cutoff", 0.42f);
                        mat.EnableKeyword("_ALPHATEST_ON");
                        mat.SetFloat("_Cull", 0f); // Double-sided hair cards
                        mat.SetFloat("_Smoothness", 0.18f);
                    }
                    else if (lower.Contains("skin") || lower.Contains("eye"))
                    {
                        mat.SetFloat("_Smoothness", lower.Contains("eye") ? 0.65f : 0.24f);
                    }
                    else
                    {
                        // Winter wool coats, scarves, beards, hats, boots -> grounded matte
                        mat.SetFloat("_Smoothness", lower.Contains("boot") ? 0.28f : 0.12f);
                    }
                    EditorUtility.SetDirty(mat);
                }
            }

            // Load David's Humanoid Avatar as shared source avatar for all 9 animation FBXs
            string[] animNames = { "Anim_Idle", "Anim_Walk", "Anim_WalkInjured", "Anim_Run", "Anim_Chop", "Anim_Forage", "Anim_TendFire", "Anim_Scout", "Anim_Rest", "Anim_SickRest" };
            foreach (string aname in animNames)
            {
                string apath = animRoot + "/" + aname + ".fbx";
                var aimp = AssetImporter.GetAtPath(apath) as ModelImporter;
                if (aimp == null) continue;

                aimp.humanDescription = new HumanDescription();
                aimp.animationType = ModelImporterAnimationType.Human;
                aimp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                aimp.autoGenerateAvatarMappingIfUnspecified = true;
                aimp.importAnimation = true;

                var clips = aimp.defaultClipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        clips[i].name = aname;
                        clips[i].loopTime = true;
                        clips[i].loopPose = true;
                        bool isLocomotion = aname == "Anim_Walk" || aname == "Anim_WalkInjured" || aname == "Anim_Run";
                        clips[i].lockRootRotation = true;
                        clips[i].keepOriginalOrientation = !isLocomotion; // Body Orientation for CMU mocap so +Z matches heading
                        clips[i].lockRootHeightY = true;
                        clips[i].keepOriginalPositionY = false;
                        clips[i].heightFromFeet = true; // Ground feet cleanly at Y=0 across all heights (incl. Milo)
                        clips[i].lockRootPositionXZ = !isLocomotion; // Keep real XZ root motion for locomotion clips
                        clips[i].keepOriginalPositionXZ = !isLocomotion;
                    }
                    aimp.clipAnimations = clips;
                }
                aimp.SaveAndReimport();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        static AnimatorController BuildSurvivorAnimatorController()
        {
            string animRoot = ArtRoot + "/Animations";
            string ctrlPath = animRoot + "/HWC_SurvivorAnimator.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            {
                AssetDatabase.DeleteAsset(ctrlPath);
            }

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Pose", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("Injured", AnimatorControllerParameterType.Bool);
            var walkRateParam = new AnimatorControllerParameter { name = "WalkRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1.0f };
            var workRateParam = new AnimatorControllerParameter { name = "WorkRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1.0f };
            ctrl.AddParameter(walkRateParam);
            ctrl.AddParameter(workRateParam);

            var sm = ctrl.layers[0].stateMachine;

            // Healthy Locomotion 1D BlendTree driven by Speed (0 = Idle, 1 = Walk, 2 = Run)
            var locTree = new BlendTree
            {
                name = "LocomotionBlend",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(locTree, ctrl);
            locTree.AddChild(LoadAnimationClip(animRoot + "/Anim_Idle.fbx"), 0.0f);
            locTree.AddChild(LoadAnimationClip(animRoot + "/Anim_Walk.fbx"), 1.0f);
            locTree.AddChild(LoadAnimationClip(animRoot + "/Anim_Run.fbx"), 2.0f);

            var locState = sm.AddState("Locomotion", new Vector3(320f, 0f, 0f));
            locState.motion = locTree;
            locState.iKOnFeet = true;
            locState.speedParameterActive = true;
            locState.speedParameter = "WalkRate";
            sm.defaultState = locState;

            var locTr = sm.AddAnyStateTransition(locState);
            locTr.hasExitTime = false;
            locTr.duration = 0.26f;
            locTr.canTransitionToSelf = false;
            locTr.AddCondition(AnimatorConditionMode.Less, 3, "Pose");
            locTr.AddCondition(AnimatorConditionMode.IfNot, 0f, "Injured");

            // Injured Locomotion 1D BlendTree (Idle -> Injured Walk -> Run)
            var injTree = new BlendTree
            {
                name = "LocomotionInjuredBlend",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(injTree, ctrl);
            injTree.AddChild(LoadAnimationClip(animRoot + "/Anim_Idle.fbx"), 0.0f);
            injTree.AddChild(LoadAnimationClip(animRoot + "/Anim_WalkInjured.fbx"), 1.0f);
            injTree.AddChild(LoadAnimationClip(animRoot + "/Anim_Run.fbx"), 2.0f);

            var injState = sm.AddState("LocomotionInjured", new Vector3(320f, -72f, 0f));
            injState.motion = injTree;
            injState.iKOnFeet = true;
            injState.speedParameterActive = true;
            injState.speedParameter = "WalkRate";

            var injTr = sm.AddAnyStateTransition(injState);
            injTr.hasExitTime = false;
            injTr.duration = 0.26f;
            injTr.canTransitionToSelf = false;
            injTr.AddCondition(AnimatorConditionMode.Less, 3, "Pose");
            injTr.AddCondition(AnimatorConditionMode.If, 0f, "Injured");

            var workDefs = new (int poseId, string stateName, string fbxName, string speedParam)[]
            {
                (3, "Chop",     "Anim_Chop",     "WorkRate"),
                (4, "Forage",   "Anim_Forage",   "WorkRate"),
                (5, "TendFire", "Anim_TendFire", null),
                (6, "Scout",    "Anim_Scout",    null),
                (7, "Rest",     "Anim_Rest",     null),
                (8, "SickRest", "Anim_SickRest", null),
            };

            for (int i = 0; i < workDefs.Length; i++)
            {
                var def = workDefs[i];
                var st = sm.AddState(def.stateName, new Vector3(320f, (i + 1) * 64f, 0f));
                st.motion = LoadAnimationClip(animRoot + "/" + def.fbxName + ".fbx");
                st.iKOnFeet = def.poseId <= 6;
                if (!string.IsNullOrEmpty(def.speedParam))
                {
                    st.speedParameterActive = true;
                    st.speedParameter = def.speedParam;
                }

                var tr = sm.AddAnyStateTransition(st);
                tr.hasExitTime = false;
                tr.duration = 0.26f;
                tr.canTransitionToSelf = false;
                tr.AddCondition(AnimatorConditionMode.Equals, def.poseId, "Pose");
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        static AnimationClip LoadAnimationClip(string fbxPath)
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            if (all == null) return null;
            foreach (Object o in all)
            {
                if (o is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }

        static void WireCharactersAnimationsAndProps(Camp3DAssets manifest)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            string charRoot = ArtRoot + "/Characters";
            string propRoot = ArtRoot + "/Props";

            manifest.SurvivorAnimatorController = BuildSurvivorAnimatorController();
            manifest.DavidPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(charRoot + "/David.fbx");
            manifest.ClaraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(charRoot + "/Clara.fbx");
            manifest.MiloPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(charRoot + "/Milo.fbx");
            manifest.EliasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(charRoot + "/Elias.fbx");
            manifest.NoraPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(charRoot + "/Nora.fbx");

            // Spruce boughs alpha-cutout URP Lit material
            var boughMat = MakeLitMat("SpruceBoughs", lit,
                propRoot + "/spruce_bough_albedo.png", null,
                Color.white, 0.10f, 0f, Vector2.one, 1.0f);
            boughMat.SetFloat("_AlphaClip", 1f);
            boughMat.SetFloat("_Cutoff", 0.40f);
            boughMat.EnableKeyword("_ALPHATEST_ON");
            boughMat.SetFloat("_Cull", 0f); // Double-sided fronds
            EditorUtility.SetDirty(boughMat);
            manifest.SpruceBoughs = boughMat;

            // Snow-dusted cool grey granite boulder material
            manifest.GraniteRock = MakeLitMat("GraniteRock", lit,
                propRoot + "/granite_snow_diff_1k.png",
                ArtRoot + "/Textures/cliff_side/cliff_side_nor_gl_1k.jpg",
                new Color(0.86f, 0.90f, 0.95f), 0.16f, 0f, Vector2.one, 1.0f);

            manifest.SpruceTreeAPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(propRoot + "/SpruceTree_A.fbx");
            manifest.SpruceTreeBPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(propRoot + "/SpruceTree_B.fbx");
            manifest.MedicalTentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(propRoot + "/MedicalTent.fbx");
            manifest.WinterRockPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(propRoot + "/WinterRock.fbx");

            // Ensure MedicalTent interior & cross materials use URP Lit
            string[] propMatGuids = AssetDatabase.FindAssets("t:Material", new[] { propRoot });
            foreach (string guid in propMatGuids)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat != null && lit != null && mat.shader != lit)
                {
                    Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                    mat.shader = lit;
                    mat.SetColor("_BaseColor", col);
                    mat.SetFloat("_Smoothness", 0.12f);
                    EditorUtility.SetDirty(mat);
                }
            }
        }

        static void VerifyCharactersAndAnimations(Camp3DAssets manifest)
        {
            string charRoot = ArtRoot + "/Characters";
            string animRoot = ArtRoot + "/Animations";
            string[] names = { "David", "Clara", "Milo", "Elias", "Nora" };
            int validAvatars = 0;
            foreach (string cname in names)
            {
                string path = charRoot + "/" + cname + ".fbx";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Avatar avatar = null;
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (o is Avatar av) { avatar = av; break; }
                }
                bool ok = prefab != null && avatar != null && avatar.isValid && avatar.isHuman;
                if (ok) validAvatars++;
                Debug.Log($"[HWC-VERIFY] Character {cname}: prefab={prefab != null}, avatarValid={avatar != null && avatar.isValid}, isHuman={avatar != null && avatar.isHuman}");
            }

            string[] animNames = { "Anim_Idle", "Anim_Walk", "Anim_WalkInjured", "Anim_Run", "Anim_Chop", "Anim_Forage", "Anim_TendFire", "Anim_Scout", "Anim_Rest", "Anim_SickRest" };
            int validClips = 0;
            foreach (string aname in animNames)
            {
                var clip = LoadAnimationClip(animRoot + "/" + aname + ".fbx");
                bool ok = clip != null && clip.isHumanMotion && clip.length > 0.05f && clip.isLooping;
                if (ok) validClips++;
                Debug.Log($"[HWC-VERIFY] Clip {aname}: ok={ok}, human={clip != null && clip.isHumanMotion}, len={(clip != null ? clip.length : 0f):F2}s, avgSpeed={(clip != null ? clip.averageSpeed.magnitude : 0f):F2}m/s, loop={clip != null && clip.isLooping}");
            }
            Debug.Log($"[HWC-VERIFY] Summary: {validAvatars}/5 valid Humanoid avatars, {validClips}/10 valid looping Humanoid clips, controller={manifest.SurvivorAnimatorController != null}");
        }
    }
}
