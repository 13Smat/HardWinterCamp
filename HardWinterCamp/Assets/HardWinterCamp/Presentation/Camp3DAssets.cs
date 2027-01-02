using HardWinterCamp.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardWinterCamp.Presentation
{
    public sealed class Camp3DAssets : ScriptableObject
    {
        public Material SnowGround;
        public Material CabinPlanks;
        public Material DarkTimber;
        public Material PineBark;
        public Material Stone;
        public Material GraniteRock;
        public Material CanvasTent;
        public Material PineNeedles;
        public Material SpruceBoughs;
        public Material SnowRoof;
        public Material WarmWindow;
        public Material CharcoalEmbers;
        public Material FabricBase;
        public Material SkinBase;
        public Material DarkLeather;
        public Material MetalTool;
        public Material SkyboxWinter;
        public Material ParticleSoft;
        public VolumeProfile PostProcessProfile;
        public GameObject BoulderPrefab;

        // Semi-realistic 3D character prefabs (MPFB2 CC0) & shared Humanoid AnimatorController
        public RuntimeAnimatorController SurvivorAnimatorController;
        public GameObject DavidPrefab;
        public GameObject ClaraPrefab;
        public GameObject MiloPrefab;
        public GameObject EliasPrefab;
        public GameObject NoraPrefab;

        // Semi-realistic environment prop prefabs
        public GameObject SpruceTreeAPrefab;
        public GameObject SpruceTreeBPrefab;
        public GameObject MedicalTentPrefab;
        public GameObject WinterRockPrefab;

        // Built camp structures (original Blender models, Poly Haven CC0 textures).
        // BuildingMaterials[i] is the URP Lit material named BuildingMaterialNames[i].
        public Material[] BuildingMaterials;
        public string[] BuildingMaterialNames;
        public GameObject SmokehouseModel;
        public GameObject CabinInsulationModel;
        public GameObject WellAndBarrelModel;
        public GameObject WorkshopModel;
        public GameObject RootCellarModel;
        public GameObject GardenWinterModel;
        public GameObject GardenSummerModel;
        public GameObject TrapLineModel;
        public GameObject ShadeCanopyModel;
        public GameObject FishingWeirModel;

        public GameObject ResolveBuildingModel(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.Smokehouse: return SmokehouseModel;
                case BuildingId.WellAndBarrel: return WellAndBarrelModel;
                case BuildingId.Workshop: return WorkshopModel;
                case BuildingId.RootCellar: return RootCellarModel;
                case BuildingId.TrapLine: return TrapLineModel;
                case BuildingId.ShadeCanopy: return ShadeCanopyModel;
                case BuildingId.FishingWeir: return FishingWeirModel;
                default: return null;
            }
        }

        public Material FindBuildingMaterial(string name)
        {
            if (BuildingMaterials == null || BuildingMaterialNames == null || string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < BuildingMaterialNames.Length && i < BuildingMaterials.Length; i++)
            {
                if (BuildingMaterialNames[i] == name) return BuildingMaterials[i];
            }
            return null;
        }

        public GameObject ResolveCharacterPrefab(CharacterKind kind)
        {
            switch (kind)
            {
                case CharacterKind.David: return DavidPrefab;
                case CharacterKind.Clara: return ClaraPrefab;
                case CharacterKind.Milo:  return MiloPrefab;
                case CharacterKind.Elias: return EliasPrefab;
                case CharacterKind.Nora:  return NoraPrefab;
                default: return DavidPrefab;
            }
        }
    }
}
